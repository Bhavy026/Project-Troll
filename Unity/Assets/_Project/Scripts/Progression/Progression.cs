using ProjectTroll.Levels;
using ProjectTroll.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectTroll.Progression
{
    /// <summary>
    /// World progression: which levels exist (catalog), which are unlocked and completed (save),
    /// and moving between them. Levels unlock in order; finishing a level unlocks the next.
    /// </summary>
    public static class GameProgress
    {
        private static LevelCatalog catalog;
        private static SaveData data;

        public static LevelCatalog Catalog
        {
            get
            {
                if (catalog == null) catalog = Resources.Load<LevelCatalog>("LevelCatalog");
                return catalog;
            }
        }

        public static SaveData Data => data ??= SaveSystem.Load();

        /// <summary>Forget cached save data (tests, or after changing SaveSystem.FilePath).</summary>
        public static void Reload()
        {
            data = null;
            SaveError = null;
            Platform.PlatformServices.Reset(); // re-reads achievements from the new save
        }

        public static bool IsCompleted(LevelDefinition level) => level != null && Data.IsCompleted(level.levelId);

        public static bool IsUnlocked(LevelDefinition level)
        {
            int i = Catalog.IndexOf(level);
            if (i < 0) return false;
            return i == 0 || IsCompleted(Catalog.levels[i - 1]) || IsCompleted(level);
        }

        public static int CompletedCount
        {
            get
            {
                int n = 0;
                foreach (var l in Catalog.levels) if (IsCompleted(l)) n++;
                return n;
            }
        }

        /// <summary>The level to continue from: the first one not yet completed (or the first level).</summary>
        public static LevelDefinition ResumeLevel()
        {
            foreach (var l in Catalog.levels)
                if (!IsCompleted(l)) return l;
            return Catalog.Count > 0 ? Catalog.levels[0] : null;
        }

        public static LevelDefinition Next(LevelDefinition level)
        {
            int i = Catalog.IndexOf(level);
            return i >= 0 && i + 1 < Catalog.Count ? Catalog.levels[i + 1] : null;
        }

        public static LevelDefinition Previous(LevelDefinition level)
        {
            int i = Catalog.IndexOf(level);
            return i > 0 ? Catalog.levels[i - 1] : null;
        }

        public static void RecordDeath(LevelDefinition level)
        {
            if (level == null) return;
            Data.GetOrAdd(level.levelId).deaths++;
            Data.totalDeaths++;
            Platform.Achievements.OnDeath();
        }

        /// <summary>Marks a level complete, keeps best time / fewest deaths, and saves.</summary>
        public static void RecordCompletion(LevelDefinition level, float seconds, int deathsThisRun)
        {
            if (level == null) return;
            var r = Data.GetOrAdd(level.levelId);
            r.completed = true;
            r.completions++;
            if (seconds > 0f && (r.bestTime <= 0f || seconds < r.bestTime)) r.bestTime = seconds;
            if (r.fewestDeaths < 0 || deathsThisRun < r.fewestDeaths) r.fewestDeaths = deathsThisRun;
            Platform.Achievements.OnLevelCompleted(level, deathsThisRun);
            Save();
        }

        public static void MarkPlaying(LevelDefinition level)
        {
            if (level == null) return;
            Data.lastPlayedLevel = level.levelId;
        }

        /// <summary>Why the last save failed (null if it worked). Shown to the player by the UI.</summary>
        public static string SaveError { get; private set; }

        public static void Save()
        {
            try
            {
                SaveSystem.Save(Data);
                SaveError = null;
            }
            catch (System.Exception e)
            {
                SaveError = e.Message;
                Debug.LogError($"[GameProgress] Saving failed: {e.Message}");
            }
        }

        public static void Load(LevelDefinition level)
        {
            if (level == null) return;
            SceneManager.LoadScene(level.sceneName);
        }
    }
}
