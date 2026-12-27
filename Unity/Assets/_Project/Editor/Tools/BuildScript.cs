using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectTroll.Tools
{
    /// <summary>Command-line builds. Output goes to ProjectTroll/Builds/.</summary>
    public static class BuildScript
    {
        /// <summary>Enabled scenes; release builds leave out the developer test scenes.</summary>
        private static string[] EnabledScenes(bool includeDevScenes)
        {
            var paths = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                bool dev = s.path.Contains("/Scenes/Bootstrap/") || s.path.EndsWith("TrapTestRoom.unity");
                if (dev && !includeDevScenes) continue;
                paths.Add(s.path);
            }
            return paths.ToArray();
        }

        [MenuItem("Tools/Project Troll/Build Linux (Development)")]
        public static void BuildLinuxDev() => Build(BuildTarget.StandaloneLinux64, "../Builds/Linux/ProjectTroll.x86_64", true);

        [MenuItem("Tools/Project Troll/Build Linux (Release)")]
        public static void BuildLinuxRelease() => Build(BuildTarget.StandaloneLinux64, "../Builds/Linux/ProjectTroll.x86_64", false);

        [MenuItem("Tools/Project Troll/Build Windows (Release)")]
        public static void BuildWindowsRelease() => Build(BuildTarget.StandaloneWindows64, "../Builds/Windows/ProjectTroll.exe", false);

        private static void Build(BuildTarget target, string path, bool development)
        {
            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(development),
                locationPathName = path,
                target = target,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BuildScript] {target} dev={development}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, errors={report.summary.totalErrors}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
