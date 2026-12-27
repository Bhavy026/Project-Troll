using UnityEngine;

namespace ProjectTroll.Levels
{
    /// <summary>
    /// Static metadata for one level (never runtime state). Built from the level text files in
    /// Levels/ by the level builder; one asset per level in Data/Levels.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Troll/Level Definition", fileName = "LevelDefinition")]
    public class LevelDefinition : ScriptableObject
    {
        [Tooltip("Stable ID used by saves. Never change it after release, e.g. W1-L01.")]
        public string levelId;
        public string displayName;
        [Range(1, 3)] public int world = 1;
        [Range(1, 12)] public int index = 1;
        public string sceneName;
        public WorldTheme theme;
        [Range(1, 5)] public int difficulty = 1;
        [Tooltip("Target completion time in seconds for a player who knows the level.")]
        public float parTime = 20f;
        public string[] trapTags = new string[0];
        public int checkpointCount;
        [Tooltip("Known-good inputs that finish the level without dying. Checked by the level validation tests.")]
        [TextArea(2, 6)] public string solutionRoute;
        [TextArea(2, 6)] public string designNotes;

        /// <summary>Short display code such as "1-4".</summary>
        public string Code => $"{world}-{index}";
    }
}
