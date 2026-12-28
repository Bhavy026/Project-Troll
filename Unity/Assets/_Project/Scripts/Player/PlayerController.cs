using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTroll.Player
{
    /// <summary>
    /// Side-view platformer movement: acceleration-based running, fixed-height jump with
    /// variable height (release early to cut the jump), coyote time, jump buffering and
    /// a capped fall speed. Input is read in Update and applied in FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float groundAcceleration = 90f;
        [SerializeField] private float airAcceleration = 60f;

        [Header("Jump")]
        [Tooltip("Peak height of a full (held) jump, in world units.")]
        [SerializeField] private float jumpHeight = 3.2f;
        [SerializeField] private float gravityScale = 3f;
        [SerializeField] private float fallGravityMultiplier = 1.6f;
        [Tooltip("Extra gravity while rising with the jump button released (variable jump height).")]
        [SerializeField] private float lowJumpGravityMultiplier = 2.5f;
        [SerializeField] private float maxFallSpeed = 20f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Ground check")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundCheckDistance = 0.08f;

        private Rigidbody2D body;
        private BoxCollider2D box;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private ContactFilter2D groundFilter;

        private float moveInput;
        private bool jumpHeld;
        private float lastJumpPressedTime = float.NegativeInfinity;
        private float lastGroundedTime = float.NegativeInfinity;
        private bool controlsEnabled = true;

        private bool wasGrounded;
        private float airMinVelocityY;

        /// <summary>Raised when a jump launches.</summary>
        public event Action Jumped;
        /// <summary>Raised on touching down; argument is the downward impact speed.</summary>
        public event Action<float> Landed;

        public bool IsGrounded { get; private set; }
        /// <summary>Grounded now or within the last 0.08 s (smooths animation over tiny bumps).</summary>
        public bool IsGroundedRecently => IsGrounded || Time.time - lastGroundedTime <= 0.08f;
        /// <summary>Current horizontal input in [-1, 1].</summary>
        public float MoveInput => moveInput;
        public Vector2 Velocity => body.linearVelocity;
        public float JumpVelocity => Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * gravityScale * jumpHeight);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            body.freezeRotation = true;
            body.gravityScale = gravityScale;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(groundMask);
        }

        private void Update()
        {
            if (!controlsEnabled)
            {
                moveInput = 0f;
                jumpHeld = false;
                return;
            }
            ReadInput();
        }

        private void ReadInput()
        {
            float horizontal = 0f;
            bool pressed = false;
            bool held = false;

            if (UI.GameUI.BlocksGameplayInput)
            {
                moveInput = 0f;
                jumpHeld = false;
                return;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontal -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontal += 1f;
                pressed |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                held |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                float stick = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stick) > 0.3f) horizontal += Mathf.Sign(stick);
                if (pad.dpad.left.isPressed) horizontal -= 1f;
                if (pad.dpad.right.isPressed) horizontal += 1f;
                pressed |= pad.buttonSouth.wasPressedThisFrame;
                held |= pad.buttonSouth.isPressed;
            }

            moveInput = Mathf.Clamp(horizontal, -1f, 1f);
            jumpHeld = held;
            if (pressed) lastJumpPressedTime = Time.time;
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            if (!IsGrounded) airMinVelocityY = Mathf.Min(airMinVelocityY, body.linearVelocity.y);
            if (IsGrounded && !wasGrounded)
            {
                Landed?.Invoke(-airMinVelocityY);
                airMinVelocityY = 0f;
            }

            Vector2 v = body.linearVelocity;
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            v.x = Mathf.MoveTowards(v.x, moveInput * moveSpeed, accel * Time.fixedDeltaTime);

            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (controlsEnabled && jumpBuffered && canJump)
            {
                v.y = JumpVelocity;
                lastJumpPressedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity; // no second jump from coyote time
                IsGrounded = false;
                Jumped?.Invoke();
            }
            wasGrounded = IsGrounded;

            float g = gravityScale;
            if (v.y < 0f) g *= fallGravityMultiplier;
            else if (v.y > 0f && !jumpHeld) g *= lowJumpGravityMultiplier;
            body.gravityScale = g;

            if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
            body.linearVelocity = v;
        }

        private void UpdateGrounded()
        {
            IsGrounded = false;
            if (body.linearVelocity.y > 0.01f) return; // rising: not grounded

            Bounds b = box.bounds;
            var origin = new Vector2(b.center.x, b.min.y + 0.02f);
            var size = new Vector2(b.size.x * 0.9f, 0.02f);
            int count = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundFilter, hits, groundCheckDistance + 0.02f);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider != box && hits[i].normal.y > 0.5f)
                {
                    IsGrounded = true;
                    lastGroundedTime = Time.time;
                    break;
                }
            }
        }

        public void SetControlsEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            if (!enabled) lastJumpPressedTime = float.NegativeInfinity;
        }

        /// <summary>Clears velocity, jump timers and gravity shaping (used on respawn/teleport).</summary>
        public void ResetMotion()
        {
            if (body == null) return;
            body.linearVelocity = Vector2.zero;
            body.gravityScale = gravityScale;
            moveInput = 0f;
            jumpHeld = false;
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            IsGrounded = false;
            wasGrounded = false;
            airMinVelocityY = 0f;
        }
    }
}
