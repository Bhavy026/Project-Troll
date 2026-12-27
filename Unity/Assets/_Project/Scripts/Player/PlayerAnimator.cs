using UnityEngine;

namespace ProjectTroll.Player
{
    /// <summary>
    /// Picks the player's sprite each frame (idle / run / jump / fall / land), flips it to face
    /// the movement direction and applies squash-and-stretch on jump and landing.
    /// Lives on the player root; draws on the "Visual" child so scaling never touches physics.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] idle = new Sprite[0];
        [SerializeField] private Sprite[] run = new Sprite[0];
        [SerializeField] private Sprite jump;
        [SerializeField] private Sprite fall;
        [SerializeField] private Sprite land;
        [SerializeField] private float idleFps = 5f;
        [SerializeField] private float runFps = 14f;
        [SerializeField] private float landHold = 0.08f;
        [Tooltip("Half the collider height: keeps the feet planted while squashing.")]
        [SerializeField] private float halfHeight = 0.6875f;

        private PlayerController controller;
        private float frameTime;
        private float landTimer;
        private Vector2 squash = Vector2.one;

        public bool FacingLeft { get; private set; }
        public Sprite CurrentSprite => visual != null ? visual.sprite : null;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
        }

        private void OnDestroy()
        {
            if (controller == null) return;
            controller.Jumped -= OnJumped;
            controller.Landed -= OnLanded;
        }

        private void OnJumped() => squash = new Vector2(0.8f, 1.22f);

        private void OnLanded(float impactSpeed)
        {
            float k = Mathf.Clamp01(impactSpeed / 18f);
            squash = new Vector2(1f + 0.3f * k, 1f - 0.28f * k);
            if (impactSpeed > 6f) landTimer = landHold;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;
            Vector2 v = controller.Velocity;

            if (controller.MoveInput > 0.01f) FacingLeft = false;
            else if (controller.MoveInput < -0.01f) FacingLeft = true;
            visual.flipX = FacingLeft;

            Sprite next;
            if (landTimer > 0f)
            {
                landTimer -= dt;
                next = land;
            }
            else if (!controller.IsGroundedRecently)
            {
                next = v.y > 0.5f ? jump : fall;
                frameTime = 0f;
            }
            else if (Mathf.Abs(v.x) > 0.5f && run.Length > 0)
            {
                frameTime += dt * runFps * Mathf.Clamp(Mathf.Abs(v.x) / 7f, 0.5f, 1.2f);
                next = run[(int)frameTime % run.Length];
            }
            else
            {
                frameTime += dt * idleFps;
                next = idle.Length > 0 ? idle[(int)frameTime % idle.Length] : visual.sprite;
            }
            if (next != null) visual.sprite = next;

            squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-16f * dt));
            visual.transform.localScale = new Vector3(squash.x, squash.y, 1f);
            visual.transform.localPosition = new Vector3(0f, -(1f - squash.y) * halfHeight, 0f);
        }
    }
}
