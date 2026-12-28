using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.UI
{
    public enum TextAlign { Left, Center, Right }

    /// <summary>A line (or lines, split on \n) of pixel-font text drawn with sprites.</summary>
    public class PixelText : MonoBehaviour
    {
        [SerializeField] private string text = "";
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Color shadowColor = new Color(0.07f, 0.05f, 0.1f, 1f);
        [SerializeField] private bool shadow = true;
        [SerializeField] private int scale = 1;
        [SerializeField] private TextAlign align = TextAlign.Left;
        [SerializeField] private int sortingOrder = 1000;

        private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        private bool dirty = true;

        public string Text
        {
            get => text;
            set { if (text != value) { text = value ?? ""; dirty = true; } }
        }

        public Color Color
        {
            get => color;
            set { if (color != value) { color = value; dirty = true; } }
        }

        public float Width
        {
            get
            {
                int longest = 0, run = 0;
                foreach (char c in text)
                {
                    if (c == '\n') { longest = Mathf.Max(longest, run); run = 0; }
                    else run++;
                }
                longest = Mathf.Max(longest, run);
                return longest == 0 ? 0f : (longest * PixelFont.CellW - 1) * scale / PixelFont.PixelsPerUnit;
            }
        }

        public static PixelText Create(Transform parent, string name, Vector2 localPos, string text,
            Color color, TextAlign align = TextAlign.Left, int scale = 1, int order = 1000, bool shadow = true)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.AddComponent<PixelText>();
            t.text = text ?? "";
            t.color = color;
            t.align = align;
            t.scale = Mathf.Max(1, scale);
            t.sortingOrder = order;
            t.shadow = shadow;
            t.Rebuild();
            return t;
        }

        private void LateUpdate()
        {
            if (dirty) Rebuild();
        }

        public void Rebuild()
        {
            dirty = false;
            int used = 0;
            float unit = scale / PixelFont.PixelsPerUnit;
            // Line by line without splitting the string (no garbage when text changes every frame).
            int li = 0, start = 0;
            while (start <= text.Length)
            {
                int end = text.IndexOf('\n', start);
                if (end < 0) end = text.Length;
                int len = end - start;
                float w = len == 0 ? 0f : (len * PixelFont.CellW - 1) * scale / PixelFont.PixelsPerUnit;
                float x0 = align == TextAlign.Left ? 0f : align == TextAlign.Center ? -w * 0.5f : -w;
                x0 = Mathf.Round(x0 * PixelFont.PixelsPerUnit) / PixelFont.PixelsPerUnit; // stay on the pixel grid
                float y = -li * PixelFont.LineHeight(scale);
                for (int i = 0; i < len; i++)
                {
                    var g = PixelFont.Glyph(text[start + i]);
                    if (g == null) continue;
                    var p = new Vector3(x0 + i * PixelFont.CellW * unit, y - unit, 0f);
                    if (shadow) Place(used++, g, p + new Vector3(unit, -unit, 0f), new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * color.a), sortingOrder - 1);
                    Place(used++, g, p, color, sortingOrder);
                }
                li++;
                start = end + 1;
            }
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }

        private void Place(int index, Sprite glyph, Vector3 pos, Color c, int order)
        {
            if (index >= pool.Count)
            {
                var go = new GameObject("g") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                pool.Add(go.AddComponent<SpriteRenderer>());
            }
            var sr = pool[index];
            sr.enabled = true;
            sr.sprite = glyph;
            sr.color = c;
            sr.sortingOrder = order;
            sr.transform.localPosition = pos;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
