using UnityEngine;

namespace ProjectTroll.Levels
{
    /// <summary>Art set for one world: terrain, backgrounds, decorations and colours.</summary>
    [CreateAssetMenu(menuName = "Project Troll/World Theme", fileName = "WorldTheme")]
    public class WorldTheme : ScriptableObject
    {
        public string displayName;

        [Header("Terrain (9-slice, drawn tiled)")]
        public Sprite ground;
        public Sprite groundCracked;
        public Sprite platform;
        public Sprite wall;

        [Header("Background layers")]
        public Sprite sky;
        public Sprite clouds;
        public Sprite far;
        public Sprite mid;
        [Tooltip("Optional: drawn at the bottom of pits (e.g. lava).")]
        public Sprite pitFill;
        public Color cameraBackground = Color.black;
        [Range(0f, 1f)] public float cloudParallax = 0.9f;
        [Range(0f, 1f)] public float farParallax = 0.8f;
        [Range(0f, 1f)] public float midParallax = 0.55f;
        public float cloudDrift = 0.25f;

        [Header("Decorations (bottom-pivoted, no collision)")]
        public Sprite[] decorations;
    }
}
