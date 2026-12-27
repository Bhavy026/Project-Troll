using System;
using UnityEngine;

namespace ProjectTroll.Progression
{
    /// <summary>
    /// First scene in the build. Loads the save and continues from the first unfinished level.
    /// (M7 replaces this with the main menu.)
    /// </summary>
    public class GameBoot : MonoBehaviour
    {
        private void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplaytest") >= 0) return; // the test drives scenes itself
            var level = GameProgress.ResumeLevel();
            if (level == null) { Debug.LogError("[GameBoot] No levels in Resources/LevelCatalog."); return; }
            GameProgress.Load(level);
        }
    }
}
