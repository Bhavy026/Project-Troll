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

        /// <summary>
        /// Save file location. Defaults to persistentDataPath/save.json, or the path after the
        /// <c>-savefile</c> launch option (QA runs use it to keep away from the player's real save).
        /// Tests set it directly; setting null goes back to the default.
        /// </summary>
        public static string FilePath
        {
            get => path ??= DefaultPath();
            set => path = value;
        }

        private static string DefaultPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-savefile");
            if (i >= 0 && i + 1 < args.Length && !string.IsNullOrWhiteSpace(args[i + 1]))
                return Path.GetFullPath(args[i + 1]);
            return Path.Combine(Application.persistentDataPath, "save.json");
        }

        public static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";

        /// <summary>Where the last Load() got its data from.</summary>
        public static Source LastLoadSource { get; private set; }

        public static SaveData Load()
        {
            if (TryRead(FilePath, out var data)) { LastLoadSource = Source.Main; return data; }
            KeepDamagedCopy(FilePath); // before any later save overwrites it
            if (TryRead(BackupPath, out data))
            {
                Debug.LogWarning("[SaveSystem] Save file missing or damaged; restored from backup.");
                LastLoadSource = Source.Backup;
                return data;
            }
            KeepDamagedCopy(BackupPath);
            if (File.Exists(FilePath)) Debug.LogWarning("[SaveSystem] Save and backup unreadable; starting fresh (damaged copies kept).");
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

        /// <summary>
        /// Copies an existing but unreadable save to "&lt;name&gt;.damaged-&lt;time&gt;" so nothing the player had is
        /// ever destroyed by the next save (it may be recoverable by hand). Keeps the 3 newest copies.
        /// </summary>
        private static void KeepDamagedCopy(string file)
        {
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length == 0) return;
                string copy = $"{file}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
                if (!File.Exists(copy)) File.Copy(file, copy);
                var old = Directory.GetFiles(Path.GetDirectoryName(file), Path.GetFileName(file) + ".damaged-*")
                    .OrderByDescending(f => f).Skip(3);
                foreach (var f in old) File.Delete(f);
                Debug.LogWarning($"[SaveSystem] Kept a copy of the damaged file: {copy}");
            }
            catch (Exception e) { Debug.LogWarning($"[SaveSystem] Could not keep a copy of {file}: {e.Message}"); }
        }

        /// <summary>QA: can this file be read as a valid save?</summary>
        public static bool TryReadForQa(string file) => TryRead(file, out _);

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
