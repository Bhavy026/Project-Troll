using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Pooled square-pixel particles (dust, death burst, sparkles). Created on demand per scene.
    /// Purely visual: no colliders, no effect on gameplay.
    /// </summary>
    public class PixelFx : MonoBehaviour
    {
        private class Particle
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float life, maxLife, gravity;
            public Color color;
            public bool alive;
        }

        private static PixelFx instance;
        private static Sprite pixelSprite;
        private readonly List<Particle> particles = new List<Particle>();

        public static PixelFx Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("PixelFx").AddComponent<PixelFx>();
                return instance;
            }
        }

        public int AliveCount { get; private set; }

        private static Sprite PixelSprite
        {
            get
            {
                if (pixelSprite == null)
                {
                    var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                    tex.SetPixel(0, 0, Color.white);
                    tex.Apply();
                    pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
                }
                return pixelSprite;
            }
        }

        /// <summary>Emit particles. Angles in degrees (90 = up); size in pixels.</summary>
        public void Burst(Vector2 position, int count, Color[] colors, float speedMin, float speedMax,
            float lifetime, float gravity, float sizePixels = 1f, float baseAngle = 90f, float spread = 360f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                float angle = (baseAngle + Random.Range(-spread * 0.5f, spread * 0.5f)) * Mathf.Deg2Rad;
                float speed = Random.Range(speedMin, speedMax);
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.maxLife = p.life = lifetime * Random.Range(0.7f, 1.2f);
                p.gravity = gravity;
                p.color = colors[Random.Range(0, colors.Length)];
                p.transform.position = position;
                p.transform.localScale = Vector3.one * sizePixels;
                p.renderer.color = p.color;
                p.transform.gameObject.SetActive(true);
                p.alive = true;
            }
        }

        private Particle Get()
        {
            foreach (var p in particles)
                if (!p.alive) return p;
            var go = new GameObject("px");
            go.transform.SetParent(transform);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSprite;
            sr.sortingOrder = 20;
            var created = new Particle { transform = go.transform, renderer = sr };
            particles.Add(created);
            return created;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            int alive = 0;
            foreach (var p in particles)
            {
                if (!p.alive) continue;
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.alive = false;
                    p.transform.gameObject.SetActive(false);
                    continue;
                }
                alive++;
                p.velocity.y -= p.gravity * dt;
                p.transform.position += (Vector3)(p.velocity * dt);
                var c = p.color;
                c.a = Mathf.Clamp01(p.life / p.maxLife * 1.5f);
                p.renderer.color = c;
            }
            AliveCount = alive;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
