using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T03 Falling ceiling. A solid block that drops when fired. While falling it is a
    /// hazard; once it lands it becomes solid ground (you can stand on it or must jump it).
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
            SetDangerous(true);
            GameAudio.Play("trap");
        }

        protected override void OnFixedTick()
        {
            if (!IsFalling) return;
            speed = Mathf.Min(speed + fallAcceleration * Time.fixedDeltaTime, maxFallSpeed);
            float step = speed * Time.fixedDeltaTime;

            float allowed = step;
            bool hitGround = false;
            int count = box.Cast(Vector2.down, groundFilter, hits, step);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.GetComponentInParent<PlayerLife>() != null) continue; // the player gets squashed, not stood on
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

        private void SetDangerous(bool dangerous)
        {
            box.isTrigger = dangerous; // falling: passes through the player and kills via Hazard
            hazard.enabled = dangerous;
        }
    }
}
