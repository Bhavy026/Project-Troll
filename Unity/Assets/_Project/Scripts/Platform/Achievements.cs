using System.Linq;
using ProjectTroll.Levels;
using ProjectTroll.Progression;

namespace ProjectTroll.Platform
{
    /// <summary>Achievement rules, checked after progress changes. IDs are what a store would use.</summary>
    public static class Achievements
    {
        public const string FirstClear = "FIRST_CLEAR";
        public const string World1 = "WORLD_1_CLEAR";
        public const string World2 = "WORLD_2_CLEAR";
        public const string World3 = "WORLD_3_CLEAR";
        public const string NoDeathsWorld3 = "CASTLE_FLAWLESS";
        public const string Stubborn = "DEATHS_100";
        public const string AllLevels = "ALL_LEVELS";

        public static readonly (string id, string name, string description)[] All =
        {
            (FirstClear, "First Steps", "Finish a level."),
            (World1, "Meadow Survivor", "Finish World 1."),
            (World2, "Foundry Survivor", "Finish World 2."),
            (World3, "Castle Survivor", "Finish World 3."),
            (NoDeathsWorld3, "Saw It Coming", "Finish a World 3 level without dying."),
            (Stubborn, "Stubborn", "Die 100 times. Keep going."),
            (AllLevels, "Untrollable", "Finish all 36 levels."),
        };

        public static void OnLevelCompleted(LevelDefinition level, int deathsThisRun)
        {
            var catalog = GameProgress.Catalog;
            if (catalog == null || level == null) return;
            Unlock(FirstClear);
            for (int w = 1; w <= 3; w++)
                if (catalog.levels.Where(l => l.world == w).All(GameProgress.IsCompleted))
                    Unlock(w == 1 ? World1 : w == 2 ? World2 : World3);
            if (level.world == 3 && deathsThisRun == 0) Unlock(NoDeathsWorld3);
            if (catalog.levels.All(GameProgress.IsCompleted)) Unlock(AllLevels);
        }

        public static void OnDeath()
        {
            if (GameProgress.Data.totalDeaths >= 100) Unlock(Stubborn);
        }

        private static void Unlock(string id)
        {
            if (PlatformServices.Current.IsAchievementUnlocked(id)) return;
            PlatformServices.Safe(p => p.UnlockAchievement(id));
        }
    }
}
