using UnityEngine;

namespace ProjectTroll.Levels
{
    /// <summary>The ordered list of all levels. Lives at Resources/LevelCatalog.</summary>
    [CreateAssetMenu(menuName = "Project Troll/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        public LevelDefinition[] levels = new LevelDefinition[0];

        public int Count => levels.Length;

        public int IndexOf(LevelDefinition level) => System.Array.IndexOf(levels, level);

        public LevelDefinition Find(string levelId)
        {
            foreach (var l in levels) if (l != null && l.levelId == levelId) return l;
            return null;
        }

        public LevelDefinition FindByScene(string sceneName)
        {
            foreach (var l in levels) if (l != null && l.sceneName == sceneName) return l;
            return null;
        }
    }
}
