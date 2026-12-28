using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.UI
{
    /// <summary>
    /// The 5x7 pixel font (Art/UI/font.png): ASCII 32-127 in 6x8 cells, 16 per row.
    /// Glyph sprites are cut from the atlas on first use.
    /// </summary>
    public static class PixelFont
    {
        public const int CellW = 6, CellH = 8, Cols = 16;
        public const float PixelsPerUnit = 16f;

        private static readonly Dictionary<char, Sprite> glyphs = new Dictionary<char, Sprite>();
        private static Sprite atlas;

        public static Sprite Glyph(char c)
        {
            var skin = UiSkin.Get();
            if (skin == null || skin.font == null) return null;
            if (atlas != skin.font) { glyphs.Clear(); atlas = skin.font; }
            if (c < 32 || c > 127) c = '?';
            if (c == ' ') return null;
            if (glyphs.TryGetValue(c, out var s)) return s;
            int i = c - 32;
            Rect r = atlas.rect;
            float x = r.x + (i % Cols) * CellW;
            float y = r.y + r.height - (i / Cols + 1) * CellH;
            s = Sprite.Create(atlas.texture, new Rect(x, y, CellW, CellH), Vector2.zero, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = "glyph_" + (int)c;
            glyphs[c] = s;
            return s;
        }

        /// <summary>Width in world units of a line of text (no trailing gap).</summary>
        public static float Width(string text, int scale = 1)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return (text.Length * CellW - 1) * scale / PixelsPerUnit;
        }

        public static float LineHeight(int scale = 1) => (CellH + 2) * scale / PixelsPerUnit;
    }
}
