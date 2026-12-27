using ProjectTroll.Gameplay;
using UnityEngine;

namespace ProjectTroll.Player
{
    /// <summary>Visual feedback: jump/land dust, death burst with camera shake, respawn sparkle.</summary>
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerLife))]
    public class PlayerFx : MonoBehaviour
    {
        [SerializeField] private Color[] deathColors =
        {
            new Color(0.91f, 0.34f, 0.23f), new Color(0.16f, 0.62f, 0.56f),
            new Color(0.95f, 0.71f, 0.56f), new Color(0.29f, 0.16f, 0.11f), Color.white,
        };
        [SerializeField] private Color[] dustColors = { new Color(0.92f, 0.89f, 0.82f), new Color(0.78f, 0.74f, 0.68f) };
        [SerializeField] private Color[] sparkleColors = { Color.white, new Color(0.5f, 0.94f, 0.94f) };

        private PlayerController controller;
        private PlayerLife life;
        private BoxCollider2D box;

        private Vector2 Feet => new Vector2(box.bounds.center.x, box.bounds.min.y);

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            life = GetComponent<PlayerLife>();
            box = GetComponent<BoxCollider2D>();
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
            life.Died += OnDied;
            life.Respawned += OnRespawned;
        }

        private void OnDestroy()
        {
            if (controller != null) { controller.Jumped -= OnJumped; controller.Landed -= OnLanded; }
            if (life != null) { life.Died -= OnDied; life.Respawned -= OnRespawned; }
        }

        private void OnJumped() => PixelFx.Instance.Burst(Feet, 5, dustColors, 1f, 2.5f, 0.3f, 2f, 1f, 90f, 160f);

        private void OnLanded(float impact)
        {
            if (impact < 6f) return;
            PixelFx.Instance.Burst(Feet, 4, dustColors, 1.5f, 3f, 0.3f, 1f, 1f, 10f, 30f);
            PixelFx.Instance.Burst(Feet, 4, dustColors, 1.5f, 3f, 0.3f, 1f, 1f, 170f, 30f);
        }

        private void OnDied()
        {
            PixelFx.Instance.Burst(box.bounds.center, 28, deathColors, 3f, 9f, 0.65f, 22f, 1.5f);
            var cam = FindAnyObjectByType<CameraFollow>();
            if (cam != null) cam.Shake(0.22f, 0.25f);
        }

        private void OnRespawned() => PixelFx.Instance.Burst(box.bounds.center, 14, sparkleColors, 1f, 3f, 0.45f, -2f, 1f);
    }
}
