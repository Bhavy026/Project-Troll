using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T21 Arrow. When fired, an arrow shoots in from just past the right edge of the screen and
    /// flies left across it. Authored at head height it misses a player who stays on the ground and
    /// kills one who jumps; at foot height you must jump it. A blinking marker at the screen edge
    /// warns during triggerDelay. Kills on contact; gone once it leaves the screen.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Hazard))]
    public class Arrow : Trap
    {
        [SerializeField] private float speed = 14f;
        [SerializeField] private SpriteRenderer warning;

        private SpriteRenderer sprite;
        private Collider2D hitbox;
        private Hazard hazard;
        private Vector2 authored;
        private bool flying;

        public bool IsFlying => flying;
        public float Speed => speed;

        public void Configure(SpriteRenderer warningRenderer) => warning = warningRenderer;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            hitbox = GetComponent<Collider2D>();
            hitbox.isTrigger = true;
            hazard = GetComponent<Hazard>();
            authored = transform.position;
        }

        protected override void OnReset()
        {
            flying = false;
            transform.position = authored;
            Show(false);
            if (warning != null) warning.enabled = false;
        }

        protected override void OnTriggered() => PlaceAtEdge();

        protected override void OnActivated()
        {
            PlaceAtEdge();
            flying = true;
            Show(true);
            GameAudio.Play("arrow");
            if (warning != null) warning.enabled = false;
        }

        protected override void OnFixedTick()
        {
            if (State == TrapState.Triggered && warning != null)
            {
                PlaceAtEdge();
                warning.enabled = Mathf.FloorToInt(StateTime * 12f) % 2 == 0;
            }
            if (!flying) return;
            transform.position += Vector3.left * (speed * Time.fixedDeltaTime);
            var cam = Camera.main;
            float left = cam != null ? cam.transform.position.x - cam.orthographicSize * cam.aspect : authored.x - 30f;
            if (transform.position.x < left - 2f)
            {
                flying = false;
                Show(false);
            }
        }

        private void PlaceAtEdge()
        {
            var cam = Camera.main;
            float right = cam != null ? cam.transform.position.x + cam.orthographicSize * cam.aspect : authored.x + 12f;
            if (!flying) transform.position = new Vector3(right + 1f, authored.y, 0f);
            if (warning != null) warning.transform.position = new Vector3(right - 0.4f, authored.y, 0f);
        }

        private void Show(bool on)
        {
            sprite.enabled = on;
            hitbox.enabled = on;
            hazard.enabled = on;
        }
    }
}
