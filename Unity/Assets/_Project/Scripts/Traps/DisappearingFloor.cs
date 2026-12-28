using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T02 Disappearing floor. Looks like normal ground; when the player stands on it,
    /// it flickers for triggerDelay seconds (the warning) and then vanishes.
    /// With activeDuration ≥ 0 it comes back after that time. Its visuals can be its own
    /// SpriteRenderer or child renderers (a disguised trapdoor drawn with real ground tiles).
    /// </summary>
    public class DisappearingFloor : Trap
    {
        [SerializeField] private float flickerRate = 14f;

        private Collider2D[] colliders;
        private SpriteRenderer[] sprites;

        public bool IsSolid => colliders.Length > 0 && colliders[0].enabled;

        private void Awake()
        {
            colliders = GetComponents<Collider2D>();
            sprites = GetComponentsInChildren<SpriteRenderer>();
        }

        protected override void OnReset() => SetSolid(true);
        protected override void OnActivated()
        {
            SetSolid(false);
            GameAudio.PlayVaried("crumble", 0.8f);
            DeathCause.LastFloorDropTime = Time.time;
        }
        protected override void OnDeactivated() => SetSolid(true);

        protected override void OnFixedTick()
        {
            if (State != TrapState.Triggered) return;
            bool on = Mathf.FloorToInt(StateTime * flickerRate) % 2 == 0;
            foreach (var s in sprites) s.enabled = on;
        }

        private void SetSolid(bool solid)
        {
            foreach (var c in colliders) c.enabled = solid;
            foreach (var s in sprites) s.enabled = solid;
        }
    }
}
