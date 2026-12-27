using System.Collections.Generic;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// Invisible trigger volume that fires one or more traps when the player enters.
    /// Several traps on one trigger make a combined trap. Re-arms on level reset.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TrapTrigger : MonoBehaviour
    {
        [SerializeField] private List<Trap> traps = new List<Trap>();
        [Tooltip("Fire only once per attempt (re-arms when the level resets).")]
        [SerializeField] private bool once = true;
        [Tooltip("If > 0, fires only after the player has stayed inside this long (punishes hesitating).")]
        [SerializeField] private float dwellTime = 0f;

        private Collider2D volume;
        private Collider2D playerCollider;
        private PlayerLife playerLife;
        private float inside;

        public bool HasFired { get; private set; }
        public IReadOnlyList<Trap> Traps => traps;

        public void AddTrap(Trap trap)
        {
            if (trap != null && !traps.Contains(trap)) traps.Add(trap);
        }

        public float DwellTime => dwellTime;

        private void Awake()
        {
            volume = GetComponent<Collider2D>();
            volume.isTrigger = true;
        }

        private void OnEnable() => LevelReset.Reset += Rearm;
        private void OnDisable() => LevelReset.Reset -= Rearm;

        private void Rearm() { HasFired = false; inside = 0f; }

        private void FixedUpdate()
        {
            if (dwellTime <= 0f || (once && HasFired)) return;
            if (playerLife == null)
            {
                playerLife = FindAnyObjectByType<PlayerLife>();
                if (playerLife == null) return;
                playerCollider = playerLife.GetComponent<Collider2D>();
            }
            bool overlapping = !playerLife.IsDead && volume.bounds.Intersects(playerCollider.bounds);
            inside = overlapping ? inside + Time.fixedDeltaTime : 0f;
            if (inside < dwellTime) return;
            HasFired = true;
            foreach (var trap in traps)
                if (trap != null) trap.Fire(playerLife);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (dwellTime > 0f || (once && HasFired)) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;
            HasFired = true;
            foreach (var trap in traps)
                if (trap != null) trap.Fire(life);
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<Collider2D>();
            if (col == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            foreach (var trap in traps)
                if (trap != null) Gizmos.DrawLine(col.bounds.center, trap.transform.position);
        }
    }
}
