using System.IO;
using ProjectTroll.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Builds the Bootstrap test course (World 1 art) and the player prefab.
    /// Menu: Tools > Project Troll > Build Bootstrap Scene
    ///
    /// Course layout (x in world units, ground tops):
    ///   [-12 .. 4] ground (top -3.5)  | gap 4..7 |  [7 .. 20] ground (top -3.5)
    ///   floating platform 10.5..13 (top -1.25) | step up [20 .. 30] (top -1.5) | exit portal at x=28
    ///   kill zone below everything at y=-12, walls at both ends.
    /// </summary>
    public static class BootstrapSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Bootstrap/Bootstrap.unity";
        public const float LevelLeft = -12f;
        public const float LevelRight = 30f;
        public static readonly Vector2 SpawnPosition = new Vector2(-10f, -2.8f);

        [MenuItem("Tools/Project Troll/Build Bootstrap Scene")]
        public static void Build()
        {
            PlayerSettings.productName = "Project Troll";
            if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
                PlayerSettings.companyName = "ProjectTroll"; // placeholder: replace with your studio name before release

            PixelArtImporter.ReimportAll();
            var theme = LevelArt.Theme("w1_meadow");
            LevelArt.Theme("w2_foundry");
            LevelArt.Theme("w3_castle");
            var playerPrefab = LevelArt.BuildPlayerPrefab();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var level = new GameObject("Level").transform;
            LevelArt.Terrain(level, "Ground A", theme.ground, -12f, 4f, -7f, -3.5f);
            LevelArt.Terrain(level, "Ground B", theme.ground, 7f, 20f, -7f, -3.5f);
            LevelArt.Terrain(level, "Floating Platform", theme.platform, 10.5f, 13f, -1.75f, -1.25f);
            LevelArt.Terrain(level, "Step Up", theme.ground, 20f, 30f, -7f, -1.5f);
            LevelArt.Terrain(level, "Wall Left", theme.wall, LevelLeft - 1f, LevelLeft, -7f, 14f);
            LevelArt.Terrain(level, "Wall Right", theme.wall, LevelRight, LevelRight + 1f, -7f, 14f);

            var killZone = new GameObject("Kill Zone");
            killZone.transform.SetParent(level);
            killZone.transform.position = new Vector3(9f, -12f, 0f);
            var kz = killZone.AddComponent<BoxCollider2D>();
            kz.isTrigger = true;
            kz.size = new Vector2(80f, 2f);
            killZone.AddComponent<Hazard>();

            var exit = LevelArt.Portal("Level Exit");
            exit.transform.SetParent(level);
            exit.transform.position = new Vector3(28f, -0.5f, 0f);
            exit.AddComponent<LevelExit>();

            var decor = new GameObject("Decorations").transform;
            LevelArt.Decor(decor, LevelArt.Sprite("Environments/w1_meadow/deco_sign.png"), -8.3f, -3.5f);
            LevelArt.Decorate(theme, decor, -7.5f, 4f, -3.5f, 11);
            LevelArt.Decorate(theme, decor, 7f, 20f, -3.5f, 12);
            LevelArt.Decorate(theme, decor, 20f, 30f, -1.5f, 13, new Vector2(26.8f, 29.2f));

            var spawn = new GameObject("Spawn Point");
            spawn.transform.position = SpawnPosition;
            spawn.AddComponent<SpawnPoint>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = SpawnPosition;

            LevelArt.Background(theme, LevelLeft, LevelRight);
            LevelArt.Camera(player.transform, SpawnPosition, LevelLeft - 1f, LevelRight + 1f, theme.cameraBackground);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelArt.AddDevScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Project Troll: bootstrap course (World 1 art) and player prefab built.");
        }
    }
}
