using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T19 Sky drop. When fired, a boulder drops from above the top of the screen. If aimed, it
    /// lands where the player will be if they keep running (their speed times the drop time), so
    /// the dodge is to stop or turn back. A shadow on the ground shows the landing spot during
    /// the warning time (triggerDelay). Kills while falling; shatters when it lands.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Hazard))]
    public class SkyDrop : Trap
    {
        [SerializeField] private bool aimAtPlayer = true;
        [SerializeField] private float gravity = 70f;
        [SerializeField] private float maxSpeed = 32f;
        [SerializeField] private float aboveScreen = 1.5f;
        [SerializeField] private SpriteRenderer shadow;

        private SpriteRenderer sprite;
        private Collider2D hitbox;
        private Hazard hazard;
        private Vector2 authored;
        private float targetX, groundY, speed;
        private bool falling;
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private static readonly Color[] dust = { new Color(0.55f, 0.5f, 0.45f), new Color(0.78f, 0.74f, 0.66f) };

        public bool IsFalling => falling;
        public float TargetX => targetX;
        /// <summary>Seconds from firing to impact if the player keeps their speed (for level design).</summary>
        public float LastDropTime { get; private set; }

        public void Configure(SpriteRenderer shadowRenderer, bool aim)
        {
            shadow = shadowRenderer;
            aimAtPlayer = aim;
        }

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
            falling = false;
            speed = 0f;
            transform.position = authored;
            Show(false);
            if (shadow != null) shadow.enabled = false;
        }

        protected override void OnTriggered()
        {
            float top = ScreenTop() + aboveScreen;
            targetX = authored.x;
            groundY = FindGround(targetX, top);
            float fall = Mathf.Sqrt(2f * Mathf.Max(0.5f, top - groundY) / gravity);
            LastDropTime = triggerDelay + fall;
            if (aimAtPlayer && Instigator != null)
            {
                var body = Instigator.GetComponent<Rigidbody2D>();
                float vx = body != null ? body.linearVelocity.x : 0f;
                targetX = Instigator.transform.position.x + vx * LastDropTime;
                groundY = FindGround(targetX, top);
            }
            transform.position = new Vector3(targetX, top, 0f);
            GameAudio.Play("whistle", 0.7f);
            if (shadow != null)
            {
                shadow.transform.position = new Vector3(targetX, groundY + 0.06f, 0f);
                shadow.enabled = true;
            }
        }

        protected override void OnActivated()
        {
            falling = true;
            speed = 0f;
            Show(true);
        }

        protected override void OnFixedTick()
        {
            if (shadow != null && shadow.enabled)
            {
                // Shadow grows and darkens as the boulder gets closer.
                float k = falling ? Mathf.InverseLerp(ScreenTop() + aboveScreen, groundY, transform.position.y) : 0.25f;
                shadow.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, k);
                shadow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 0.9f, k));
            }
            if (!falling) return;
            speed = Mathf.Min(speed + gravity * Time.fixedDeltaTime, maxSpeed);
            float y = transform.position.y - speed * Time.fixedDeltaTime;
            float bottom = y - 0.5f;
            if (bottom <= groundY)
            {
                transform.position = new Vector3(targetX, groundY + 0.5f, 0f);
                Land();
                return;
            }
            transform.position = new Vector3(targetX, y, 0f);
        }

        private void Land()
        {
            falling = false;
            Show(false);
            GameAudio.PlayVaried("boulder");
            if (shadow != null) shadow.enabled = false;
            if (PixelFx.Instance != null)
                PixelFx.Instance.Burst(new Vector2(targetX, groundY + 0.3f), 18, dust, 2f, 6f, 0.5f, -18f, 2, 90f, 160f);
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Shake(0.12f, 0.15f);
        }

        private void Show(bool on)
        {
            sprite.enabled = on;
            hitbox.enabled = on;
            hazard.enabled = on;
        }

        private static float ScreenTop()
        {
            var cam = Camera.main;
            return cam != null ? cam.transform.position.y + cam.orthographicSize : 12f;
        }

        /// <summary>Top of the first solid, non-player surface below (x, fromY); -3 (the kill zone) if none.</summary>
        private static float FindGround(float x, float fromY)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.Raycast(new Vector2(x, fromY), Vector2.down, filter, hits, 40f);
            float best = -3f;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.GetComponentInParent<PlayerLife>() != null) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i].point.y; }
            }
            return best;
        }
    }
}
