using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Progression;
using UnityEngine;

namespace ProjectTroll.UI
{
    /// <summary>Applies the saved settings (volumes, fullscreen, screen shake).</summary>
    public static class GameSettings
    {
        /// <param name="display">Also apply fullscreen (not during automated runs).</param>
        public static void Apply(bool display = true)
        {
            var s = GameProgress.Data.settings;
            if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(s.masterVolume, s.musicVolume, s.sfxVolume);
            CameraFollow.ShakeEnabled = s.screenShake;
#if !UNITY_EDITOR
            if (display && Screen.fullScreen != s.fullscreen)
            {
                if (s.fullscreen) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
#endif
        }
    }
}
