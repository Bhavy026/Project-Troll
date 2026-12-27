using System.IO;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Traps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Builds the reusable trap prefabs (Prefabs/Traps) and the Trap Test Room (World 2 art).
    /// Menu: Tools > Project Troll > Build Trap Test Room
    ///
    /// Room layout (ground tops at -3.5 unless noted), left to right:
    ///   spawn x=-10 | T01 hidden spikes at x=-1..1 (trigger at -2.2..-1.6)
    ///   T02 disappearing floor over pit x=10..13
    ///   T03 falling ceiling block x=22..24 (trigger at 19..19.5)
    ///   T04 moving platform across pit x=32..42 (starts when stepped on)
    ///   T05 fake exit at x=50 that flees onto the ledge x=55..62 (top -1.5) when approached
    /// </summary>
    public static class TrapTestRoomBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Traps";
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay/TrapTestRoom.unity";
        private const string ThemeId = "w2_foundry";

        public const float LevelLeft = -12f;
        public const float LevelRight = 62f;
        public static readonly Vector2 SpawnPosition = new Vector2(-10f, -2.8f);

        [MenuItem("Tools/Project Troll/Build Trap Test Room")]
        public static void Build()
        {
            PixelArtImporter.ReimportAll();
            var theme = LevelArt.Theme(ThemeId);
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(LevelArt.PlayerPrefabPath) ?? LevelArt.BuildPlayerPrefab();

            Directory.CreateDirectory(PrefabDir);
            var spikesPrefab = BuildHiddenSpikesPrefab();
            var floorPrefab = BuildDisappearingFloorPrefab(theme);
            var ceilingPrefab = BuildFallingCeilingPrefab();
            var platformPrefab = BuildMovingPlatformPrefab();
            var fakeExitPrefab = BuildFakeExitPrefab();
            var triggerPrefab = BuildTrapTriggerPrefab();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("Level").transform;
            LevelArt.Terrain(level, "Ground 1", theme.ground, -12f, 10f, -7f, -3.5f);
            LevelArt.Terrain(level, "Ground 2", theme.ground, 13f, 32f, -7f, -3.5f);
            LevelArt.Terrain(level, "Ground 3", theme.ground, 42f, 55f, -7f, -3.5f);
            LevelArt.Terrain(level, "Ledge", theme.ground, 55f, 62f, -7f, -1.5f);
            LevelArt.Terrain(level, "Wall Left", theme.wall, LevelLeft - 1f, LevelLeft, -7f, 14f);
            LevelArt.Terrain(level, "Wall Right", theme.wall, LevelRight, LevelRight + 1f, -7f, 14f);
            LevelArt.PitFill(theme, level, 10f, 13f, -5f);
            LevelArt.PitFill(theme, level, 32f, 42f, -5f);

            var killZone = new GameObject("Kill Zone");
            killZone.transform.SetParent(level);
            killZone.transform.position = new Vector3(25f, -12f, 0f);
            var kz = killZone.AddComponent<BoxCollider2D>();
            kz.isTrigger = true;
            kz.size = new Vector2(100f, 2f);
            killZone.AddComponent<Hazard>();

            var traps = new GameObject("Traps").transform;

            // T01 hidden spikes + trigger just before them.
            var spikeTrap = Place(spikesPrefab, traps, "T01 Hidden Spikes", new Vector2(0f, -3.5f));
            var spikeTrigger = Place(triggerPrefab, traps, "T01 Trigger", new Vector2(-1.9f, -0.75f), scale: new Vector2(0.6f, 5.5f));
            Link(spikeTrigger, spikeTrap.GetComponent<Trap>());

            // T02 disappearing floor filling the pit (looks like this world's ground, faintly cracked).
            var floor = Place(floorPrefab, traps, "T02 Disappearing Floor", new Vector2(11.5f, -4f), size: new Vector2(3f, 1f));
            floor.GetComponent<SpriteRenderer>().sprite = theme.groundCracked;

            // T03 falling ceiling + trigger a few steps before it.
            var ceiling = Place(ceilingPrefab, traps, "T03 Falling Ceiling", new Vector2(23f, 2f));
            var ceilingTrigger = Place(triggerPrefab, traps, "T03 Trigger", new Vector2(19.25f, -1.25f), scale: new Vector2(0.5f, 4.5f));
            Link(ceilingTrigger, ceiling.GetComponent<Trap>());

            // T04 moving platform across the wide pit; starts when stepped on.
            Place(platformPrefab, traps, "T04 Moving Platform", new Vector2(33f, -3.75f), size: new Vector2(2f, 0.5f));

            // T05 fake exit that flees onto the ledge when approached.
            var door = Place(fakeExitPrefab, traps, "T05 Fake Exit (real exit)", new Vector2(50f, -2.5f));
            var doorTrigger = Place(triggerPrefab, traps, "T05 Trigger", new Vector2(46.75f, -0.75f), scale: new Vector2(0.5f, 5.5f));
            Link(doorTrigger, door.GetComponent<Trap>());

            // Decorations stay clear of every trap and trigger.
            var decor = new GameObject("Decorations").transform;
            LevelArt.Decorate(theme, decor, -12f, 10f, -3.5f, 21, new Vector2(-3f, 1.5f));
            LevelArt.Decorate(theme, decor, 13f, 32f, -3.5f, 22, new Vector2(18.5f, 25f), new Vector2(30.5f, 32f));
            LevelArt.Decorate(theme, decor, 42f, 55f, -3.5f, 23, new Vector2(42f, 43.5f), new Vector2(46f, 51f));

            var spawn = new GameObject("Spawn Point");
            spawn.transform.position = SpawnPosition;
            spawn.AddComponent<SpawnPoint>();

            var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(player);
            playerInstance.transform.position = SpawnPosition;

            LevelArt.Background(theme, LevelLeft, LevelRight);
            LevelArt.Camera(playerInstance.transform, SpawnPosition, LevelLeft - 1f, LevelRight + 1f, theme.cameraBackground);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            LevelArt.AddDevScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Project Troll: trap prefabs and Trap Test Room (World 2 art) built.");
        }

        // ---------- prefabs ----------

        private static GameObject BuildHiddenSpikesPrefab()
        {
            var root = new GameObject("HiddenSpikes");
            var child = new GameObject("Spikes");
            child.transform.SetParent(root.transform);
            child.transform.localPosition = new Vector3(0f, 0.3125f, 0f);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/spikes.png"); // 2 x 0.625 units
            sr.sortingOrder = LevelArt.SortTraps + 1;
            var col = child.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.7f, 0.45f); // smaller than the art: fair hitbox
            col.offset = new Vector2(0f, -0.06f);
            child.AddComponent<Hazard>();
            var trap = root.AddComponent<HiddenSpikes>();
            SetField(trap, "spikes", child.transform);
            SetField(trap, "hiddenDepth", 0.7f);
            return SavePrefab(root, "HiddenSpikes");
        }

        private static GameObject BuildDisappearingFloorPrefab(WorldTheme theme)
        {
            var go = new GameObject("DisappearingFloor");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = theme.groundCracked;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = Vector2.one;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var trap = go.AddComponent<DisappearingFloor>();
            SetField(trap, "fireOnPlayerContact", true);
            SetField(trap, "contactFromAboveOnly", true);
            SetField(trap, "triggerDelay", 0.25f);
            return SavePrefab(go, "DisappearingFloor");
        }

        private static GameObject BuildFallingCeilingPrefab()
        {
            var go = new GameObject("FallingCeiling");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/crusher.png"); // 2 x 1 units, teeth on the bottom
            sr.sortingOrder = LevelArt.SortTraps;
            go.AddComponent<BoxCollider2D>().size = new Vector2(2f, 1f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var hazard = go.AddComponent<Hazard>();
            hazard.enabled = false;
            go.AddComponent<FallingCeiling>();
            return SavePrefab(go, "FallingCeiling");
        }

        private static GameObject BuildMovingPlatformPrefab()
        {
            var go = new GameObject("MovingPlatform");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/lift.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(2f, 0.5f);
            sr.sortingOrder = LevelArt.SortTraps;
            go.AddComponent<BoxCollider2D>().size = new Vector2(2f, 0.5f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var trap = go.AddComponent<MovingPlatform>();
            SetField(trap, "fireOnPlayerContact", true);
            SetField(trap, "contactFromAboveOnly", true);
            return SavePrefab(go, "MovingPlatform");
        }

        private static GameObject BuildFakeExitPrefab()
        {
            var go = LevelArt.Portal("FakeExit"); // identical to a real exit
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<LevelExit>();
            go.AddComponent<FakeExit>();
            return SavePrefab(go, "FakeExit");
        }

        private static GameObject BuildTrapTriggerPrefab()
        {
            var go = new GameObject("TrapTrigger");
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<TrapTrigger>();
            return SavePrefab(go, "TrapTrigger");
        }

        // ---------- helpers ----------

        private static GameObject SavePrefab(GameObject go, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Instantiate a prefab. Triggers use scale; tiled art uses size (scale stays 1).</summary>
        private static GameObject Place(GameObject prefab, Transform parent, string name, Vector2 position,
            Vector2? scale = null, Vector2? size = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = position;
            var s = scale ?? Vector2.one;
            go.transform.localScale = new Vector3(s.x, s.y, 1f);
            if (size.HasValue) LevelArt.Resize(go, size.Value);
            return go;
        }

        private static void Link(GameObject triggerGo, Trap trap)
        {
            var so = new SerializedObject(triggerGo.GetComponent<TrapTrigger>());
            LevelArt.SetArray(so.FindProperty("traps"), new Object[] { trap });
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetField(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"No serialized field '{field}' on {target.GetType().Name}");
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case float f: p.floatValue = f; break;
                case Object o: p.objectReferenceValue = o; break;
                default: throw new System.ArgumentException($"Unsupported value type for '{field}'");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
