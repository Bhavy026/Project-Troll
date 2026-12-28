using System.IO;
using System.Linq;
using ProjectTroll.Audio;
using ProjectTroll.UI;
using UnityEditor;
using UnityEngine;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Writes Resources/UiSkin and Resources/AudioLibrary from the generated art and audio
    /// (Tools/ArtGen, Tools/AudioGen). Run as part of Build All Levels.
    /// </summary>
    public static class MenuAssetsBuilder
    {
        private const string UiSkinPath = "Assets/_Project/Resources/UiSkin.asset";
        private const string AudioLibraryPath = "Assets/_Project/Resources/AudioLibrary.asset";
        private const string AudioRoot = "Assets/_Project/Audio/";

        [MenuItem("Tools/Project Troll/Build Menu And Audio Assets")]
        public static void Build()
        {
            var skin = LoadOrCreate<UiSkin>(UiSkinPath);
            skin.font = LevelArt.Sprite("UI/font.png");
            skin.panel = LevelArt.Sprite("UI/panel.png");
            skin.cursor = LevelArt.Sprite("UI/cursor.png");
            skin.skull = LevelArt.Sprite("UI/icon_skull.png");
            skin.clock = LevelArt.Sprite("UI/icon_clock.png");
            skin.lockIcon = LevelArt.Sprite("UI/icon_lock.png");
            skin.check = LevelArt.Sprite("UI/icon_check.png");
            skin.star = LevelArt.Sprite("UI/icon_star.png");
            skin.pixel = LevelArt.Sprite("UI/pixel.png");
            skin.titleStatue = LevelArt.Sprite("Traps/statue_0.png");
            skin.titleBoulder = LevelArt.Sprite("Traps/boulder.png");
            skin.titlePlayer = LevelArt.Sprite("Characters/Player/player_idle_0.png");
            EditorUtility.SetDirty(skin);

            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                bool music = path.Contains("/Music/");
                var settings = importer.defaultSampleSettings;
                var load = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                var format = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                if (settings.loadType != load || settings.compressionFormat != format || importer.forceToMono != true)
                {
                    settings.loadType = load;
                    settings.compressionFormat = format;
                    settings.quality = 0.6f;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = true;
                    importer.SaveAndReimport();
                }
            }
            var lib = LoadOrCreate<AudioLibrary>(AudioLibraryPath);
            lib.sfx = Clips(AudioRoot + "SFX");
            lib.music = Clips(AudioRoot + "Music");
            if (lib.sfx.Count == 0 || lib.music.Count == 0)
                throw new System.Exception("No audio found. Run: python3 Tools/AudioGen/gen_audio.py");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"Project Troll: UI skin and audio library ({lib.sfx.Count} sfx, {lib.music.Count} music).");
        }

        private static System.Collections.Generic.List<AudioClip> Clips(string folder) =>
            AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).OrderBy(c => c.name).ToList();

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }
    }
}
