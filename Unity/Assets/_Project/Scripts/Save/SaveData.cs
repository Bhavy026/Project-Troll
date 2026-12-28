using System;
using System.Collections.Generic;

namespace ProjectTroll.Save
{
    /// <summary>Everything persisted between sessions. Plain data; see SaveSystem for I/O and validation.</summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Bump when the format changes and add a step to SaveSystem.Migrate.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public List<LevelRecord> levels = new List<LevelRecord>();
        public int totalDeaths;
        public string lastPlayedLevel = "";
        /// <summary>Achievement IDs unlocked (kept locally even when a store also records them).</summary>
        public List<string> achievements = new List<string>();
        public SettingsData settings = new SettingsData();

        public LevelRecord Find(string levelId) => levels.Find(r => r.levelId == levelId);

        public LevelRecord GetOrAdd(string levelId)
        {
            var r = Find(levelId);
            if (r == null)
            {
                r = new LevelRecord { levelId = levelId };
                levels.Add(r);
            }
            return r;
        }

        public bool IsCompleted(string levelId)
        {
            var r = Find(levelId);
            return r != null && r.completed;
        }
    }

    [Serializable]
    public class LevelRecord
    {
        public string levelId = "";
        public bool completed;
        public int completions;
        public int deaths;
        /// <summary>Best completion time in seconds; 0 = none yet.</summary>
        public float bestTime;
        public int fewestDeaths = -1;
    }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;
        public bool fullscreen = true;
        public bool screenShake = true;
    }
}
