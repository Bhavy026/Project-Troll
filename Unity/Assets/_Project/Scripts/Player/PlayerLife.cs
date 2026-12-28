using System;
using System.Collections;
using ProjectTroll.Gameplay;
using UnityEngine;

namespace ProjectTroll.Player
{
    /// <summary>
    /// Death and respawn. Hazards call <see cref="Die"/>; the player is hidden, frozen and
    /// moved back to the spawn point after a short delay for a fast retry loop.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerLife : MonoBehaviour
    {
        [SerializeField] private float respawnDelay = 0.35f;
        [Tooltip("Safety net: the player dies if they fall below this height even without a kill zone.")]
        [SerializeField] private float killBelowY = -25f;

        public event Action Died;
        public event Action Respawned;

        public bool IsDead { get; private set; }
        public int DeathCount { get; private set; }
        /// <summary>What killed the player last (see Gameplay.DeathCause).</summary>
        public string LastDeathCause { get; private set; } = "";
        public Vector2 SpawnPosition { get; private set; }
        /// <summary>The level's own spawn point (checkpoints change SpawnPosition, not this).</summary>
        public Vector2 LevelStartPosition { get; private set; }

        private PlayerController controller;
        private Rigidbody2D body;
        private Renderer[] renderers;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            renderers = GetComponentsInChildren<Renderer>();
            SpawnPosition = transform.position;
            LevelStartPosition = SpawnPosition;
        }

        private void Start()
        {
            var spawn = FindAnyObjectByType<SpawnPoint>();
            if (spawn != null)
            {
                SpawnPosition = spawn.transform.position;
                LevelStartPosition = SpawnPosition;
                MoveTo(SpawnPosition);
            }
        }

        private void Update()
        {
            if (!IsDead && transform.position.y < killBelowY) Die(Gameplay.DeathCause.FallOrFloor());
        }

        public void SetSpawn(Vector2 position) => SpawnPosition = position;

        public void Die(string cause = "other")
        {
            if (IsDead) return;
            LastDeathCause = cause ?? "other";
            IsDead = true;
            DeathCount++;
            controller.SetControlsEnabled(false);
            controller.ResetMotion();
            body.simulated = false;
            SetVisible(false);
            Died?.Invoke();
            StartCoroutine(RespawnAfterDelay());
        }

        /// <summary>Immediately restart from a position (no death counted); traps reset.</summary>
        public void RestartAt(Vector2 position)
        {
            StopAllCoroutines();
            SpawnPosition = position;
            Respawn();
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(respawnDelay);
            Respawn();
        }

        private void Respawn()
        {
            LevelReset.Raise(); // traps and triggers return to their authored state
            MoveTo(SpawnPosition);
            body.simulated = true;
            SetVisible(true);
            controller.SetControlsEnabled(true);
            IsDead = false;
            Respawned?.Invoke();
        }

        private void MoveTo(Vector2 position)
        {
            controller.ResetMotion();
            body.position = position;
            transform.position = position;
        }

        private void SetVisible(bool visible)
        {
            foreach (var r in renderers) r.enabled = visible;
        }
    }
}
