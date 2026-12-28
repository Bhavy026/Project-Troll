using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T03 Falling ceiling. A solid block that drops when fired. While falling it is a
    /// hazard; once it lands it becomes solid ground (you can stand on it or must jump it).
    /// With aimAtPlayer (T22 hanging crusher) it needs no tripwire: it watches the player and drops
    /// so that it arrives where the player will be, shaking for triggerDelay first. Run under it and
    /// it lands on you; stop short when it shakes, let it land, then jump the block it leaves.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Hazard))]
    public class FallingCeiling : Trap
    {
        [SerializeField] private float fallAcceleration = 40f;
        [SerializeField] private float maxFallSpeed = 25f;
        [SerializeField] private float maxFallDistance = 30f;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private bool aimAtPlayer;
        [SerializeField] private float aimRange = 9f;

        private PlayerController aimTarget;
        private PlayerLife aimLife;

        private Rigidbody2D body;
        private BoxCollider2D box;
        private Hazard hazard;
        private Vector2 startPosition;
        private float speed;
        private float fallen;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private ContactFilter2D groundFilter;

        public bool HasLanded { get; private set; }
        public bool IsFalling => State == TrapState.Active && !HasLanded;
        public Vector2 StartPosition => startPosition;
        public bool AimsAtPlayer => aimAtPlayer;

        public void ConfigureAim(bool aim, float warnTime)
        {
            aimAtPlayer = aim;
            triggerDelay = warnTime;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            box = GetComponent<BoxCollider2D>();
            hazard = GetComponent<Hazard>();
            startPosition = body.position;
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(groundMask);
        }

        protected override void OnReset()
        {
            speed = 0f;
            fallen = 0f;
            HasLanded = false;
            body.position = startPosition;
            transform.position = startPosition;
            SetDangerous(false);
        }

        protected override void OnActivated()
        {
            body.position = startPosition; // undo the warning shake
            transform.position = startPosition;
            SetDangerous(true);
            GameAudio.Play("trap");
        }

        protected override void OnTriggered()
        {
            if (aimAtPlayer) GameAudio.Play("trap");
        }

        protected override void OnFixedTick()
        {
            if (aimAtPlayer && State == TrapState.Dormant) Aim();
            if (aimAtPlayer && State == TrapState.Triggered)
            {
                // Rattle in place: the only warning you get.
                float shake = (Mathf.FloorToInt(StateTime * 40f) % 2 == 0 ? 1f : -1f) / 16f;
                body.MovePosition(startPosition + new Vector2(shake, 0f));
            }
            if (!IsFalling) return;
            speed = Mathf.Min(speed + fallAcceleration * Time.fixedDeltaTime, maxFallSpeed);
            float step = speed * Time.fixedDeltaTime;

            float allowed = step;
            bool hitGround = false;
            int count = box.Cast(Vector2.down, groundFilter, hits, step);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.GetComponentInParent<PlayerLife>() != null) continue; // the player gets squashed, not stood on
                if (hits[i].normal.y < 0.5f) continue; // the roof it hangs from or a wall beside it is not ground
                if (hits[i].distance < allowed)
                {
                    allowed = hits[i].distance;
                    hitGround = true;
                }
            }

            body.MovePosition(body.position + Vector2.down * allowed);
            fallen += allowed;
            if (hitGround || fallen >= maxFallDistance)
            {
                HasLanded = true;
                GameAudio.PlayVaried("crusher");
                speed = 0f;
                SetDangerous(false);
            }
        }

        /// <summary>Drop now if, falling from here, we would arrive where the player is heading.</summary>
        private void Aim()
        {
            if (aimTarget == null)
            {
                aimTarget = FindAnyObjectByType<PlayerController>();
                aimLife = aimTarget != null ? aimTarget.GetComponent<PlayerLife>() : null;
                if (aimTarget == null) return;
            }
            if (aimLife != null && aimLife.IsDead) return;
            Vector2 p = aimTarget.transform.position;
            var b = box.bounds;
            if (p.y > b.min.y || Mathf.Abs(p.x - b.center.x) > aimRange) return;
            float drop = Mathf.Max(0.1f, b.min.y - (p.y + 1.5f)); // down to head height
            float t = triggerDelay + Mathf.Sqrt(2f * drop / fallAcceleration);
            float x = p.x + aimTarget.Velocity.x * t;
            const float halfWidth = 0.35f;
            bool headingUnder = x + halfWidth > b.min.x && x - halfWidth < b.max.x;
            bool alreadyUnder = p.x + halfWidth > b.min.x && p.x - halfWidth < b.max.x;
            // Walking right up to it counts too, however slowly.
            float vx = aimTarget.Velocity.x;
            float gap = vx > 0.5f ? b.min.x - (p.x + halfWidth) : vx < -0.5f ? (p.x - halfWidth) - b.max.x : float.MaxValue;
            if (headingUnder || alreadyUnder || gap < 1.5f) Fire();
        }

        private void SetDangerous(bool dangerous)
        {
            box.isTrigger = dangerous; // falling: passes through the player and kills via Hazard
            hazard.enabled = dangerous;
        }
    }
}
