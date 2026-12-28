using System;
using ProjectTroll.Audio;
using ProjectTroll.UI;
using UnityEngine;

namespace ProjectTroll.Progression
{
    /// <summary>
    /// First scene in the build: starts audio and settings, then shows the main menu.
    /// </summary>
    public class GameBoot : MonoBehaviour
    {
        private void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplaytest") >= 0) return; // the test drives scenes itself
            if (GameProgress.Catalog == null || GameProgress.Catalog.Count == 0)
                Debug.LogError("[GameBoot] No levels in Resources/LevelCatalog.");
            AudioManager.Ensure();
            GameSettings.Apply();
            GameUI.Ensure().ShowMainMenu();
        }
    }
}
