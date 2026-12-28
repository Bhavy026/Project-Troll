using UnityEngine;

namespace ProjectTroll.UI
{
    /// <summary>Sprites the UI uses. One asset at Resources/UiSkin, written by Build All Levels.</summary>
    public class UiSkin : ScriptableObject
    {
        public Sprite font;
        public Sprite panel;
        public Sprite cursor;
        public Sprite skull;
        public Sprite clock;
        public Sprite lockIcon;
        public Sprite check;
        public Sprite star;
        public Sprite pixel;
        public Sprite titleStatue;
        public Sprite titleBoulder;
        public Sprite titlePlayer;

        private static UiSkin instance;
        public static UiSkin Get() => instance != null ? instance : instance = Resources.Load<UiSkin>("UiSkin");
    }
}
