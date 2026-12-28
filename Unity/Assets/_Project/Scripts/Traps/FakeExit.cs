using ProjectTroll.Audio;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T05 Fake exit. The exit door runs away when the player approaches (fired by a
    /// TrapTrigger in front of it) and settles somewhere harder to reach. No damage — pure
    /// deception. Put a LevelExit on the same object so the relocated door is the real exit.
    /// Returns to its authored position on level reset.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class FakeExit : Trap
    {
        [SerializeField] private Vector2 relocateOffset = new Vector2(8.5f, 2f);
        [SerializeField] private float moveTime = 0.35f;

        private Rigidbody2D body;
        private Vector2 authoredPosition;
        private float moveProgress;

        public bool HasRelocated => State == TrapState.Active && moveProgress >= 1f;
        public Vector2 AuthoredPosition => authoredPosition;
        public Vector2 RelocatedPosition => authoredPosition + relocateOffset;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            authoredPosition = body.position;
        }

        protected override void OnReset()
        {
            moveProgress = 0f;
            body.position = authoredPosition;
            transform.position = authoredPosition;
        }

        protected override void OnActivated()
        {
            moveProgress = 0f;
            GameAudio.Play("fake_exit");
        }

        protected override void OnFixedTick()
        {
            if (State != TrapState.Active || moveProgress >= 1f) return;
            moveProgress = moveTime <= 0f ? 1f : Mathf.Min(1f, moveProgress + Time.fixedDeltaTime / moveTime);
            float eased = moveProgress * moveProgress * (3f - 2f * moveProgress); // smoothstep
            body.MovePosition(Vector2.Lerp(authoredPosition, RelocatedPosition, eased));
        }
    }
}
