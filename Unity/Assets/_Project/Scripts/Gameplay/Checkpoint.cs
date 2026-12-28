using ProjectTroll.Audio;
using System;
using System.Collections.Generic;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Touch to make it the respawn point. Stays active through deaths (traps still reset);
    /// cleared by a full level restart. The flag raises and turns teal when reached.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer flag;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Sprite activeSprite;
        [Tooltip("Respawn position relative to this object (its origin sits on the ground).")]
        [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.72f);
        [Tooltip("Bait: raises its flag like a real checkpoint but saves nothing (traps fire via a TrapTrigger).")]
        [SerializeField] private bool fake;

        private static readonly List<Checkpoint> all = new List<Checkpoint>();
        private static readonly Color[] sparkle = { new Color(0.25f, 0.82f, 0.75f), Color.white };

        public static event Action<Checkpoint> Activated;

        public bool IsActive { get; private set; }
        public Vector2 RespawnPosition => (Vector2)transform.position + respawnOffset;

        public bool IsFake => fake;

        public void Configure(SpriteRenderer flagRenderer, Sprite inactive, Sprite active, bool isFake = false)
        {
            fake = isFake;
            flag = flagRenderer;
            inactiveSprite = inactive;
            activeSprite = active;
        }

        private void OnEnable() { all.Add(this); LevelReset.Reset += ResetFake; }
        private void OnDisable() { all.Remove(this); LevelReset.Reset -= ResetFake; }
        private void ResetFake() { if (fake) SetActive(false); }

        public static void ResetAll()
        {
            foreach (var c in all) c.SetActive(false);
        }

        private void Start() => SetActive(false);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActive) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;
            if (fake)
            {
                SetActive(true); // looks just like the real thing...
                GameAudio.Play("fake_checkpoint");
                return;
            }
            foreach (var c in all) if (c != this && !c.fake) c.SetActive(false);
            SetActive(true);
            life.SetSpawn(RespawnPosition);
            GameAudio.Play("checkpoint");
            if (PixelFx.Instance != null)
                PixelFx.Instance.Burst((Vector2)transform.position + new Vector2(0.4f, 1.6f), 14, sparkle, 1f, 3f, 0.5f, -2f, 1, 90f, 360f);
            Activated?.Invoke(this);
        }

        private void SetActive(bool active)
        {
            IsActive = active;
            if (flag != null) flag.sprite = active ? activeSprite : inactiveSprite;
        }
    }
}
