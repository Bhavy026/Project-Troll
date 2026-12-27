using System.Collections.Generic;
using System.IO;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace ProjectTroll.Tools
{
    /// <summary>Shared editor helpers for building art-dressed levels from generated sprites.</summary>
    public static class LevelArt
    {
        public const string ArtRoot = "Assets/_Project/Art/";
        public const string ThemeDir = "Assets/_Project/Data/Worlds";
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        public static readonly Vector2 PlayerColliderSize = new Vector2(0.6f, 1.375f);

        public const int SortSky = -100, SortClouds = -95, SortFar = -90, SortMid = -80;
        public const int SortPitFill = -20, SortDecor = -5, SortTerrain = 0, SortTraps = 4, SortPlayer = 10;

        public static Sprite Sprite(string relPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + relPath);
            if (s == null) throw new FileNotFoundException($"Missing sprite {ArtRoot + relPath}. Run Tools/ArtGen/generate_all.py.");
            return s;
        }

        // ---------------- themes ----------------

        public static WorldTheme Theme(string id)
        {
            Directory.CreateDirectory(ThemeDir);
            string path = $"{ThemeDir}/{id}.asset";
            var theme = AssetDatabase.LoadAssetAtPath<WorldTheme>(path);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<WorldTheme>();
                AssetDatabase.CreateAsset(theme, path);
            }
            theme.ground = Sprite($"Tilesets/{id}/ground.png");
            theme.groundCracked = Sprite($"Tilesets/{id}/ground_cracked.png");
            theme.platform = Sprite($"Tilesets/{id}/platform.png");
            theme.wall = Sprite($"Tilesets/{id}/wall.png");
            theme.sky = Sprite($"Environments/{id}/bg_sky.png");
            theme.clouds = Sprite($"Environments/{id}/bg_clouds.png");
            theme.far = Sprite($"Environments/{id}/bg_far.png");
            theme.mid = Sprite($"Environments/{id}/bg_mid.png");
            var decos = new List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("deco_ t:Sprite", new[] { ArtRoot + "Environments/" + id }))
                decos.Add(AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)));
            decos.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            theme.decorations = decos.ToArray();
            switch (id)
            {
                case "w1_meadow":
                    theme.displayName = "The Training Ground";
                    theme.cameraBackground = new Color32(0xb4, 0xdc, 0xf7, 0xff);
                    theme.pitFill = null;
                    break;
                case "w2_foundry":
                    theme.displayName = "The Betrayal";
                    theme.cameraBackground = new Color32(0x3a, 0x1c, 0x26, 0xff);
                    theme.pitFill = Sprite($"Environments/{id}/lava.png");
                    break;
                default:
                    theme.displayName = "The Final Nightmare";
                    theme.cameraBackground = new Color32(0x1c, 0x16, 0x34, 0xff);
                    theme.pitFill = null;
                    break;
            }
            EditorUtility.SetDirty(theme);
            return theme;
        }

        // ---------------- terrain ----------------

        /// <summary>Solid block drawn with a 9-slice tiled sprite, given by its edges in world units.</summary>
        public static GameObject Terrain(Transform parent, string name, Sprite sprite,
            float left, float right, float bottom, float top, int order = SortTerrain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f);
            var size = new Vector2(right - left, top - bottom);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.offset = Vector2.zero;
            return go;
        }

        /// <summary>Sets a tiled sprite's size (and its box collider) on an existing object.</summary>
        public static void Resize(GameObject go, Vector2 size)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.drawMode != SpriteDrawMode.Simple) sr.size = size;
            var col = go.GetComponent<BoxCollider2D>();
            if (col != null) { col.size = size; col.offset = Vector2.zero; }
        }

        public static void PitFill(WorldTheme theme, Transform parent, float left, float right, float topY)
        {
            if (theme.pitFill == null) return;
            var go = new GameObject("Pit Fill");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3((left + right) * 0.5f, topY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = theme.pitFill;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(right - left, theme.pitFill.rect.height / theme.pitFill.pixelsPerUnit);
            sr.sortingOrder = SortPitFill;
        }

        // ---------------- background ----------------

        public static Transform Background(WorldTheme theme, float levelLeft, float levelRight)
        {
            var root = new GameObject("Background").transform;
            float width = levelRight - levelLeft + 40f;
            float center = (levelLeft + levelRight) * 0.5f;
            Layer(root, "Sky", theme.sky, 1f, center, false, 0f, 0f, SortSky, 24f);
            Layer(root, "Clouds", theme.clouds, theme.cloudParallax, center, true, 6.2f, theme.cloudDrift, SortClouds, width);
            Layer(root, "Far", theme.far, theme.farParallax, center, true, 1.3f, 0f, SortFar, width);
            // Sits low so its hills show well below the ground line inside pits (pits must read as pits).
            Layer(root, "Mid", theme.mid, theme.midParallax, center, true, -1.1f, 0f, SortMid, width);
            return root;
        }

        private static void Layer(Transform root, string name, Sprite sprite, float factor, float center,
            bool bottom, float offsetY, float drift, int order, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, sprite.rect.height / sprite.pixelsPerUnit);
            sr.sortingOrder = order;
            go.AddComponent<ParallaxLayer>().Configure(factor, center, bottom, offsetY, drift);
        }

        // ---------------- decorations ----------------

        /// <summary>
        /// Scatter decorations along a surface (deterministic). Excluded x-ranges keep decor away
        /// from traps so art never hides or fakes a hazard.
        /// </summary>
        public static void Decorate(WorldTheme theme, Transform parent, float left, float right, float topY,
            int seed, params Vector2[] excluded)
        {
            if (theme.decorations == null || theme.decorations.Length == 0) return;
            var rng = new System.Random(seed);
            float x = left + 0.8f + (float)rng.NextDouble();
            while (x < right - 0.8f)
            {
                bool blocked = false;
                foreach (var ex in excluded)
                    if (x > ex.x - 0.6f && x < ex.y + 0.6f) blocked = true;
                if (!blocked)
                {
                    var sprite = theme.decorations[rng.Next(theme.decorations.Length)];
                    var go = new GameObject("Decor " + sprite.name);
                    go.transform.SetParent(parent);
                    go.transform.position = new Vector3(Mathf.Round(x * 16f) / 16f, topY, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = SortDecor;
                    sr.flipX = rng.Next(2) == 0;
                }
                x += 1.2f + (float)rng.NextDouble() * 2.4f;
            }
        }

        public static GameObject Decor(Transform parent, Sprite sprite, float x, float topY, bool flip = false)
        {
            var go = new GameObject("Decor " + sprite.name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(x, topY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortDecor;
            sr.flipX = flip;
            return go;
        }

        // ---------------- portal ----------------

        public static Sprite[] PortalFrames() => new[]
        {
            Sprite("Traps/portal_0.png"), Sprite("Traps/portal_1.png"),
            Sprite("Traps/portal_2.png"), Sprite("Traps/portal_3.png"),
        };

        /// <summary>Animated stone-arch portal (1 x 2 units) with a trigger collider.</summary>
        public static GameObject Portal(string name)
        {
            var go = new GameObject(name);
            var frames = PortalFrames();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = SortTraps - 1;
            var anim = go.AddComponent<SpriteFrameAnimator>();
            var so = new SerializedObject(anim);
            SetArray(so.FindProperty("frames"), frames);
            so.FindProperty("framesPerSecond").floatValue = 8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 2f);
            return go;
        }

        // ---------------- player ----------------

        public static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Player");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            var col = root.AddComponent<BoxCollider2D>();
            // Rounded corners (same outer size): tiny lips where platforms meet ground are walked over.
            const float cornerRadius = 0.05f;
            col.size = PlayerColliderSize - Vector2.one * (2f * cornerRadius);
            col.edgeRadius = cornerRadius;
            col.sharedMaterial = NoFrictionMaterial();
            root.AddComponent<PlayerController>();
            root.AddComponent<PlayerLife>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Characters/Player/player_idle_0.png");
            sr.sortingOrder = SortPlayer;

            var anim = root.AddComponent<PlayerAnimator>();
            var so = new SerializedObject(anim);
            so.FindProperty("visual").objectReferenceValue = sr;
            SetArray(so.FindProperty("idle"), Frames("idle", 4));
            SetArray(so.FindProperty("run"), Frames("run", 6));
            so.FindProperty("jump").objectReferenceValue = Sprite("Characters/Player/player_jump.png");
            so.FindProperty("fall").objectReferenceValue = Sprite("Characters/Player/player_fall.png");
            so.FindProperty("land").objectReferenceValue = Sprite("Characters/Player/player_land.png");
            so.FindProperty("halfHeight").floatValue = PlayerColliderSize.y * 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<PlayerFx>();

            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Zero friction for the player: movement code sets velocity directly, so friction only
        /// adds side effects (sticking to walls, being dragged faster than a moving platform).
        /// </summary>
        public static PhysicsMaterial2D NoFrictionMaterial()
        {
            const string path = "Assets/_Project/Data/Physics/PlayerNoFriction.physicsMaterial2D";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (m != null) return m;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            m = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Sprite[] Frames(string name, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) frames[i] = Sprite($"Characters/Player/player_{name}_{i}.png");
            return frames;
        }

        public static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // ---------------- camera ----------------

        public static Camera Camera(Transform target, Vector2 spawn, float left, float right, Color background)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.backgroundColor = background;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(spawn.x, 0f, -10f);
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            ppc.cropFrameX = false;
            ppc.cropFrameY = false;
            ppc.stretchFill = true;
            var follow = camGo.AddComponent<CameraFollow>();
            follow.SetBounds(left, right, -6f, 20f);
            var so = new SerializedObject(follow);
            so.FindProperty("target").objectReferenceValue = target;
            so.ApplyModifiedPropertiesWithoutUndo();
            return cam;
        }

        /// <summary>
        /// Registers a developer test scene at the end of the build list, keeping the order
        /// Bootstrap then TrapTestRoom (the Bootstrap exit loads the next scene).
        /// </summary>
        public static void AddDevScene(string scenePath)
        {
            string[] order = { "Assets/_Project/Scenes/Bootstrap/Bootstrap.unity", "Assets/_Project/Scenes/Gameplay/TrapTestRoom.unity" };
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => System.Array.IndexOf(order, s.path) >= 0);
            foreach (var p in order)
                if (p == scenePath || File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Adds a scene to the build list (keeping others), at the given index if new.</summary>
        public static void AddSceneToBuild(string scenePath, int index)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == scenePath);
            list.Insert(Mathf.Clamp(index, 0, list.Count), new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
