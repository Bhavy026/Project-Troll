using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ProjectTroll.Save
{
    /// <summary>
    /// Local save file I/O. Writes go to a temp file that then replaces the save, keeping the
    /// previous save as a .bak; loads validate the data and fall back to the backup, then to a
    /// fresh save, so a damaged file never crashes the game or blocks play.
    /// </summary>
    public static class SaveSystem
    {
        public enum Source { Main, Backup, Fresh }

        private static string path;

        /// <summary>Save file location. Defaults to persistentDataPath/save.json; tests override it.</summary>
        public static string FilePath
        {
            get => path ??= Path.Combine(Application.persistentDataPath, "save.json");
            set => path = value;
        }

        public static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";

        /// <summary>Where the last Load() got its data from.</summary>
        public static Source LastLoadSource { get; private set; }

        public static SaveData Load()
        {
            if (TryRead(FilePath, out var data)) { LastLoadSource = Source.Main; return data; }
            if (TryRead(BackupPath, out data))
            {
                Debug.LogWarning("[SaveSystem] Save file missing or damaged; restored from backup.");
                LastLoadSource = Source.Backup;
                return data;
            }
            if (File.Exists(FilePath)) Debug.LogWarning("[SaveSystem] Save and backup unreadable; starting fresh.");
            LastLoadSource = Source.Fresh;
            return new SaveData();
        }

        public static void Save(SaveData data)
        {
            Sanitize(data);
            string json = JsonUtility.ToJson(data, true);
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(TempPath, json);
            if (!File.Exists(FilePath))
            {
                File.Move(TempPath, FilePath);
                return;
            }
            try
            {
                File.Replace(TempPath, FilePath, BackupPath);
            }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
            {
                File.Copy(FilePath, BackupPath, true);
                File.Delete(FilePath);
                File.Move(TempPath, FilePath);
            }
        }

        public static void DeleteAll()
        {
            foreach (var p in new[] { FilePath, BackupPath, TempPath })
                if (File.Exists(p)) File.Delete(p);
        }

        private static bool TryRead(string file, out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(file)) return false;
                string json = File.ReadAllText(file);
                if (string.IsNullOrWhiteSpace(json)) return false;
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.version <= 0) return false;
                Migrate(data);
                Sanitize(data);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Could not read {file}: {e.Message}");
                data = null;
                return false;
            }
        }

        /// <summary>Upgrade older formats step by step. Add a case for each new version.</summary>
        private static void Migrate(SaveData data)
        {
            if (data.version > SaveData.CurrentVersion)
                Debug.LogWarning($"[SaveSystem] Save is from a newer version ({data.version}); unknown fields are ignored.");
            // e.g. if (data.version == 1) { ...convert...; data.version = 2; }
            if (data.version < SaveData.CurrentVersion) data.version = SaveData.CurrentVersion;
        }

        /// <summary>Repair values that can't be right (hand edits, bugs, partial writes).</summary>
        public static void Sanitize(SaveData data)
        {
            data.levels ??= new List<LevelRecord>();
            data.settings ??= new SettingsData();
            data.lastPlayedLevel ??= "";
            data.achievements ??= new List<string>();
            data.achievements = data.achievements.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct().ToList();
            var merged = new Dictionary<string, LevelRecord>();
            var order = new List<LevelRecord>();
            foreach (var r in data.levels)
            {
                if (r == null || string.IsNullOrWhiteSpace(r.levelId)) continue;
                r.completions = Math.Max(0, r.completions);
                r.deaths = Math.Max(0, r.deaths);
                if (float.IsNaN(r.bestTime) || float.IsInfinity(r.bestTime) || r.bestTime < 0f) r.bestTime = 0f;
                if (r.fewestDeaths < -1) r.fewestDeaths = -1;
                if (r.completed && r.completions == 0) r.completions = 1;
                if (merged.TryGetValue(r.levelId, out var existing))
                {
                    existing.completed |= r.completed;
                    existing.completions += r.completions;
                    existing.deaths += r.deaths;
                    if (r.bestTime > 0f && (existing.bestTime <= 0f || r.bestTime < existing.bestTime)) existing.bestTime = r.bestTime;
                    if (r.fewestDeaths >= 0 && (existing.fewestDeaths < 0 || r.fewestDeaths < existing.fewestDeaths)) existing.fewestDeaths = r.fewestDeaths;
                    continue;
                }
                merged[r.levelId] = r;
                order.Add(r);
            }
            data.levels = order;
            data.totalDeaths = Math.Max(0, data.totalDeaths);
            var s = data.settings;
            s.masterVolume = Clamp01(s.masterVolume, 1f);
            s.musicVolume = Clamp01(s.musicVolume, 0.8f);
            s.sfxVolume = Clamp01(s.sfxVolume, 1f);
        }

        private static float Clamp01(float v, float fallback) =>
            float.IsNaN(v) || float.IsInfinity(v) ? fallback : Mathf.Clamp01(v);
    }
}
