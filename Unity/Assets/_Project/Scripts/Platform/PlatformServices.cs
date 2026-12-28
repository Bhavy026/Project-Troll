using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectTroll.Platform
{
    /// <summary>
    /// Store/platform features behind one interface, so gameplay never calls Steam (or any store)
    /// directly. A Steam implementation can be added later; the game must run fully without it.
    /// </summary>
    public interface IPlatformServices
    {
        string Name { get; }
        /// <summary>Start the service. Return false if it is unavailable (the game then runs offline).</summary>
        bool Initialize();
        void UnlockAchievement(string id);
        bool IsAchievementUnlocked(string id);
        bool CloudAvailable { get; }
        /// <summary>Upload the save file's text. Offline: does nothing.</summary>
        void CloudUpload(string json);
        void Shutdown();
    }

    /// <summary>No store: achievements are kept in the local save so they still show up in game.</summary>
    public class OfflinePlatformServices : IPlatformServices
    {
        private readonly HashSet<string> unlocked = new HashSet<string>();

        public string Name => "Offline";
        public bool CloudAvailable => false;

        public bool Initialize()
        {
            unlocked.Clear();
            foreach (var id in Progression.GameProgress.Data.achievements) unlocked.Add(id);
            return true;
        }

        public void UnlockAchievement(string id)
        {
            if (string.IsNullOrEmpty(id) || !unlocked.Add(id)) return;
            var list = Progression.GameProgress.Data.achievements;
            if (!list.Contains(id)) list.Add(id);
            Debug.Log($"[Platform:Offline] Achievement unlocked: {id}");
        }

        public bool IsAchievementUnlocked(string id) => unlocked.Contains(id);
        public void CloudUpload(string json) { }
        public void Shutdown() { }
    }

    /// <summary>Access point. Falls back to offline if the configured service fails to start or throws.</summary>
    public static class PlatformServices
    {
        private static IPlatformServices current;

        public static IPlatformServices Current
        {
            get
            {
                if (current == null) Use(null);
                return current;
            }
        }

        /// <summary>Install a service (null = offline). Any failure falls back to offline.</summary>
        public static void Use(IPlatformServices service)
        {
            if (service != null)
            {
                try
                {
                    if (service.Initialize()) { current = service; Debug.Log($"[Platform] Using {service.Name}."); return; }
                    Debug.LogWarning($"[Platform] {service.Name} unavailable; running offline.");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Platform] {service.Name} failed to start ({e.Message}); running offline.");
                }
            }
            var offline = new OfflinePlatformServices();
            offline.Initialize();
            current = offline;
        }

        /// <summary>Calls the service, turning any exception into a warning so a store problem never breaks play.</summary>
        public static void Safe(Action<IPlatformServices> call)
        {
            try { call(Current); }
            catch (Exception e) { Debug.LogWarning($"[Platform] {Current.Name} call failed: {e.Message}"); }
        }

        /// <summary>Forget the service (tests; save reloads).</summary>
        public static void Reset() => current = null;
    }
}
