using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T20 Chaser. Looks like a harmless stone statue. When fired (the player walks past it) its
    /// eyes open and it flies straight at the player, through walls, a little slower than the
    /// player can run: keep moving and you escape, stop and it catches you. Kills on contact.
    /// Gives up after chaseTime seconds and crumbles. Back on its pedestal after a death.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Hazard))]
    public class Chaser : Trap
    {
        [SerializeField] private float maxSpeed = 6.2f;
        [SerializeField] private float acceleration = 7f;
        [SerializeField] private float chaseTime = 6f;
        [SerializeField] private float bobAmplitude = 0.15f;
        [SerializeField] private Sprite sleepingSprite;
        [SerializeField] private Sprite[] awakeSprites;

        private SpriteRenderer sprite;
        private Hazard hazard;
        private Vector2 home;
        private Vector2 position;
        private float speed;
        private Transform target;
        private static readonly Color[] rubble = { new Color(0.45f, 0.45f, 0.5f), new Color(0.7f, 0.7f, 0.75f) };

        public bool IsChasing => State == TrapState.Active || State == TrapState.Triggered;
        public float Speed => speed;
        public float MaxSpeed => maxSpeed;

        public void Configure(Sprite sleeping, Sprite[] awake, float chaseSeconds)
        {
            sleepingSprite = sleeping;
            awakeSprites = awake;
            chaseTime = chaseSeconds;
            ConfigureLifecycle(triggerDelay, chaseSeconds, 0f, false);
        }

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            hazard = GetComponent<Hazard>();
            GetComponent<Collider2D>().isTrigger = true;
            home = transform.position;
        }

        protected override void OnReset()
        {
            speed = 0f;
            position = home;
            transform.position = home;
            transform.localScale = Vector3.one;
            sprite.enabled = true;
            sprite.sprite = sleepingSprite;
            sprite.color = Color.white;
            hazard.enabled = false;
        }

        protected override void OnTriggered()
        {
            target = Instigator != null ? Instigator.transform : null;
            GameAudio.Play("chaser_wake");
            if (awakeSprites != null && awakeSprites.Length > 0) sprite.sprite = awakeSprites[0];
            // A little hop of surprise during the warning time.
            if (PixelFx.Instance != null)
                PixelFx.Instance.Burst(home + Vector2.up * 0.6f, 8, rubble, 1f, 3f, 0.4f, -10f, 1, 90f, 120f);
        }

        protected override void OnActivated() => hazard.enabled = true;

        protected override void OnFixedTick()
        {
            if (State == TrapState.Triggered)
            {
                float k = Mathf.Clamp01(StateTime / Mathf.Max(0.01f, triggerDelay));
                transform.position = home + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 0.4f);
                return;
            }
            if (State != TrapState.Active) return;
            if (target == null) return;
            Vector2 aim = (Vector2)target.position + Vector2.up * 0.1f;
            Vector2 to = aim - position;
            speed = Mathf.Min(maxSpeed, speed + acceleration * Time.fixedDeltaTime);
            float step = speed * Time.fixedDeltaTime;
            position = to.magnitude <= step ? aim : position + to.normalized * step;
            float bob = Mathf.Sin(StateTime * 9f) * bobAmplitude;
            transform.position = position + Vector2.up * bob;
            if (awakeSprites != null && awakeSprites.Length > 1)
                sprite.sprite = awakeSprites[Mathf.FloorToInt(StateTime * 8f) % awakeSprites.Length];
            sprite.flipX = to.x < 0f;
        }

        // activeDuration = chaseTime: the base class ends the chase, then this crumbles it.
        protected override void OnDeactivated()
        {
            hazard.enabled = false;
            sprite.enabled = false;
            if (PixelFx.Instance != null)
                PixelFx.Instance.Burst(transform.position, 20, rubble, 1.5f, 5f, 0.6f, -14f, 2);
        }
    }
}
