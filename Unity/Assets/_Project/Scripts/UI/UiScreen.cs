using System;
using System.Collections.Generic;
using ProjectTroll.Audio;
using UnityEngine;

namespace ProjectTroll.UI
{
    /// <summary>A full screen or overlay in the UI stack. Coordinates: (0,0) is the screen centre;
    /// the visible area is 20 x 11.25 units (320 x 180 pixels).</summary>
    public abstract class UiScreen
    {
        public const float HalfW = 10f, HalfH = 5.625f;
        /// <summary>Text is placed by its baseline; add this to get the middle of a scale-1 line.</summary>
        public const float TextMid = 3f / 16f;

        public GameObject Root { get; private set; }
        protected GameUI Ui { get; private set; }
        protected UiSkin Skin => UiSkin.Get();
        protected float OpenedAt { get; private set; }
        protected float Age => Time.unscaledTime - OpenedAt;
        private int openedFrame;
        /// <summary>False on the frame the screen opened, so the press that opened it doesn't also act in it.</summary>
        protected bool Ready => Time.frameCount > openedFrame + 1;

        /// <summary>Pause the game while this screen is open.</summary>
        public virtual bool PausesGame => false;
        /// <summary>Hide the HUD while this screen is open.</summary>
        public virtual bool HidesHud => true;

        public void Open(GameUI ui, Transform parent)
        {
            Ui = ui;
            OpenedAt = Time.unscaledTime;
            openedFrame = Time.frameCount;
            Root = new GameObject(GetType().Name) { layer = GameUI.Layer };
            Root.transform.SetParent(parent, false);
            Build();
        }

        protected abstract void Build();
        public abstract void Tick();
        public virtual void Close() { if (Root != null) UnityEngine.Object.Destroy(Root); }
        public void SetVisible(bool on) { if (Root != null) Root.SetActive(on); }

        // ---- helpers ----
        protected PixelText Text(string s, float x, float y, Color c, TextAlign a = TextAlign.Center, int scale = 1, int order = 1000) =>
            PixelText.Create(Root.transform, "Text", new Vector2(x, y), s, c, a, scale, order);

        protected SpriteRenderer Panel(float x, float y, float w, float h, int order = 900, Color? tint = null)
        {
            var go = new GameObject("Panel") { layer = GameUI.Layer };
            go.transform.SetParent(Root.transform, false);
            go.transform.localPosition = new Vector3(Snap(x), Snap(y), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Skin != null ? Skin.panel : null;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = order;
            if (tint.HasValue) sr.color = tint.Value;
            return sr;
        }

        protected SpriteRenderer Sprite(Sprite sprite, float x, float y, int order = 1001, float scale = 1f)
        {
            var go = new GameObject(sprite != null ? sprite.name : "Sprite") { layer = GameUI.Layer };
            go.transform.SetParent(Root.transform, false);
            go.transform.localPosition = new Vector3(Snap(x), Snap(y), 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Full-screen tint behind a screen.</summary>
        protected SpriteRenderer Dim(float alpha, int order = 800)
        {
            var sr = Sprite(Skin != null ? Skin.pixel : null, 0f, 0f, order);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(HalfW * 2 + 1, HalfH * 2 + 1);
            sr.color = new Color(0.06f, 0.04f, 0.09f, alpha);
            return sr;
        }

        protected static float Snap(float v) => Mathf.Round(v * 16f) / 16f;

        public static string FormatTime(float seconds)
        {
            if (seconds <= 0f) return "--:--.-";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60;
            return $"{m}:{s:00.0}";
        }
    }

    /// <summary>A vertical list of choices with a cursor. Left/right change values.</summary>
    public abstract class MenuScreen : UiScreen
    {
        protected class Item
        {
            public string Label;
            public Func<string> Value;
            public Action Confirm;
            public Action<int> Adjust;
            public Func<bool> Enabled;
            public PixelText Text;
        }

        protected readonly List<Item> Items = new List<Item>();
        public int Selected { get; protected set; }
        public IReadOnlyList<string> Labels { get { var l = new List<string>(); foreach (var i in Items) l.Add(i.Label); return l; } }
        protected float ListTop = 0.8f;
        protected float Spacing = 0.85f;
        private SpriteRenderer cursor;

        protected Item Add(string label, Action confirm, Func<string> value = null, Action<int> adjust = null, Func<bool> enabled = null)
        {
            var item = new Item { Label = label, Confirm = confirm, Value = value, Adjust = adjust, Enabled = enabled };
            Items.Add(item);
            return item;
        }

        /// <summary>Call after adding items.</summary>
        protected void BuildList(float panelWidth = 9f)
        {
            float h = Items.Count * Spacing + 0.7f;
            Panel(0f, ListTop - (Items.Count - 1) * Spacing * 0.5f, panelWidth, h);
            for (int i = 0; i < Items.Count; i++)
                Items[i].Text = Text("", 0f, ListTop - i * Spacing - TextMid, Color.white);
            cursor = Sprite(Skin != null ? Skin.cursor : null, 0f, 0f, 1002);
            Refresh();
        }

        public void Select(string label)
        {
            int i = Items.FindIndex(it => it.Label == label);
            if (i >= 0) { Selected = i; Refresh(); }
        }

        protected virtual void OnBack() { }

        public override void Tick()
        {
            if (Items.Count == 0) return;
            if (MenuInput.Up) Move(-1);
            if (MenuInput.Down) Move(1);
            var item = Items[Selected];
            bool enabled = item.Enabled == null || item.Enabled();
            if ((MenuInput.Left || MenuInput.Right) && item.Adjust != null && enabled)
            {
                item.Adjust(MenuInput.Right ? 1 : -1);
                GameAudio.Play("menu_move");
            }
            if (MenuInput.Confirm && Ready)
            {
                if (!enabled) GameAudio.Play("menu_locked");
                else if (item.Confirm != null) { GameAudio.Play("menu_select"); item.Confirm(); }
                else if (item.Adjust != null) { GameAudio.Play("menu_move"); item.Adjust(1); }
            }
            else if (MenuInput.Back && Ready)
            {
                OnBack();
            }
            Refresh();
        }

        private void Move(int d)
        {
            Selected = (Selected + d + Items.Count) % Items.Count;
            GameAudio.Play("menu_move");
        }

        protected void Refresh()
        {
            if (Root == null) return;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                if (it.Text == null) continue;
                string s = it.Value == null ? it.Label : it.Adjust != null ? $"{it.Label}  < {it.Value()} >" : $"{it.Label}  {it.Value()}";
                it.Text.Text = s;
                bool enabled = it.Enabled == null || it.Enabled();
                it.Text.Color = !enabled ? new Color(0.45f, 0.42f, 0.5f) : i == Selected ? new Color(1f, 0.85f, 0.35f) : Color.white;
            }
            if (cursor != null && Selected < Items.Count && Items[Selected].Text != null)
            {
                var t = Items[Selected].Text;
                float bob = Mathf.Floor(Mathf.PingPong(Time.unscaledTime * 6f, 2f)) / 16f;
                cursor.transform.localPosition = new Vector3(Snap(-t.Width * 0.5f - 0.6f) - bob, t.transform.localPosition.y + TextMid, 0f);
            }
        }
    }
}
