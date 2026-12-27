using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Import settings for everything under Assets/_Project/Art: pixel-perfect sprites at 16 PPU,
    /// point filtering, no compression, full-rect meshes (needed for tiled drawing), plus
    /// 9-slice borders and pivots from Art/art_manifest.json (written by Tools/ArtGen).
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/Art/";
        private const string ManifestPath = ArtRoot + "art_manifest.json";

        [Serializable] private class Entry { public string path; public float[] border; public float[] pivot; }
        [Serializable] private class Manifest { public int ppu = 16; public Entry[] sprites; }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot, StringComparison.Ordinal)) return;
            var manifest = LoadManifest();
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = manifest?.ppu ?? 16;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteBorder = Vector4.zero;

            var entry = Find(manifest, assetPath.Substring(ArtRoot.Length));
            if (entry != null)
            {
                if (entry.pivot != null && entry.pivot.Length == 2)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(entry.pivot[0], entry.pivot[1]);
                }
                if (entry.border != null && entry.border.Length == 4) // left, bottom, right, top
                    settings.spriteBorder = new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3]);
            }
            importer.SetTextureSettings(settings);
        }

        [MenuItem("Tools/Project Troll/Reimport Pixel Art")]
        public static void ReimportAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        private static Manifest LoadManifest()
        {
            return File.Exists(ManifestPath) ? JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)) : null;
        }

        private static Entry Find(Manifest m, string relPath)
        {
            if (m?.sprites == null) return null;
            foreach (var e in m.sprites)
                if (e.path == relPath) return e;
            return null;
        }
    }
}
