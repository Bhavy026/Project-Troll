using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T04 Moving platform. Travels from its authored position by <see cref="travel"/>.
    /// Either always moving (moveOnStart, timer-style) or started when fired/stepped on.
    /// pingPong returns it to the start and repeats; otherwise it stops at the end.
    /// Carries anything standing on top.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class MovingPlatform : Trap
    {
        [SerializeField] private Vector2 travel = new Vector2(8f, 0f);
        [SerializeField] private float speed = 3f;
        [SerializeField] private bool moveOnStart = false;
        [SerializeField] private bool pingPong = false;
        [SerializeField] private float endPause = 0.4f;

        private Rigidbody2D body;
        private Collider2D platformCollider;
        private Vector2 startPosition;
        private float progress;
        private int direction = 1;
        private float pauseTimer;
        private readonly HashSet<Rigidbody2D> passengers = new HashSet<Rigidbody2D>();

        /// <summary>0 at the authored position, 1 at the end of the travel.</summary>
        public float Progress => progress;
        public bool IsMoving { get; private set; }
        public Vector2 StartPosition => startPosition;

        public void ConfigureMotion(Vector2 travelBy, float moveSpeed, bool startMoving, bool returnAndRepeat)
        {
            travel = travelBy;
            speed = moveSpeed;
            moveOnStart = startMoving;
            pingPong = returnAndRepeat;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            platformCollider = GetComponent<Collider2D>();
            startPosition = body.position;
        }

        protected override void OnReset()
        {
            progress = 0f;
            direction = 1;
            pauseTimer = 0f;
            body.position = startPosition;
            transform.position = startPosition;
            passengers.Clear();
            IsMoving = moveOnStart;
        }

        protected override void OnActivated() => IsMoving = true;

        protected override void OnFixedTick()
        {
            if (!IsMoving) return;
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.fixedDeltaTime;
                return;
            }

            float length = travel.magnitude;
            if (length <= 0f) return;

            progress += direction * speed * Time.fixedDeltaTime / length;
            if (progress >= 1f)
            {
                progress = 1f;
                if (pingPong) { direction = -1; pauseTimer = endPause; }
                else IsMoving = false;
            }
            else if (progress <= 0f)
            {
                progress = 0f;
                direction = 1;
                pauseTimer = endPause;
            }

            Vector2 target = startPosition + travel * progress;
            Vector2 delta = target - body.position;
            FindRiders();
            body.MovePosition(target);
            foreach (var passenger in passengers)
                if (passenger != null) passenger.position += delta;
        }

        private static readonly Collider2D[] overlapHits = new Collider2D[8];

        /// <summary>
        /// Riders are whatever dynamic body stands in a thin strip on top of the platform, checked
        /// every physics step. (Collision events flicker for single frames, which made long rides
        /// drift the player off the back.)
        /// </summary>
        private void FindRiders()
        {
            passengers.Clear();
            var b = platformCollider.bounds;
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.OverlapBox(new Vector2(b.center.x, b.max.y + 0.06f), new Vector2(b.size.x - 0.02f, 0.12f), 0f, filter, overlapHits);
            for (int i = 0; i < n; i++)
            {
                var rb = overlapHits[i].attachedRigidbody;
                if (rb == null || rb == body || rb.bodyType != RigidbodyType2D.Dynamic) continue;
                if (rb.linearVelocity.y > 0.5f) continue;                             // jumping off
                if (overlapHits[i].bounds.min.y < b.max.y - 0.1f) continue;           // beside, not on top
                passengers.Add(rb);
            }
        }
    }
}
