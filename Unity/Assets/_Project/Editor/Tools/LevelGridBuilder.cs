using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Progression;
using ProjectTroll.Traps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.Tilemaps;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Builds every level from the text files in ProjectTroll/Levels (one file per level) into
    /// a dressed scene, a LevelDefinition asset and the LevelCatalog, and registers the scenes.
    /// Menu: Tools > Project Troll > Build All Levels.  File format: see Levels/README.md.
    /// </summary>
    public static class LevelGridBuilder
    {
        public static string SourceDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Levels"));
        private const string SceneDir = "Assets/_Project/Scenes/Levels";
        private const string BootScenePath = "Assets/_Project/Scenes/Boot/Boot.unity";
        private const string DefDir = "Assets/_Project/Data/Levels";
        private const string TileDir = "Assets/_Project/Data/Tiles";
        private const string CatalogPath = "Assets/_Project/Resources/LevelCatalog.asset";
        private const float KillY = -3f;

        private static readonly string[] ThemeIds = { "", "w1_meadow", "w2_foundry", "w3_castle" };
        private const string TriggeredTraps = "hcxDTGrRw";

        // ------------------------------------------------------------------ entry points

        [MenuItem("Tools/Project Troll/Build All Levels")]
        public static void BuildAll()
        {
            PixelArtImporter.ReimportAll();
            LevelArt.BuildPlayerPrefab(); // keep every level on the current player setup
            var files = Directory.GetFiles(SourceDir, "W*-L*.txt").OrderBy(f => f, StringComparer.Ordinal).ToArray();
            if (files.Length == 0) throw new Exception($"No level files in {SourceDir}");
            var defs = new List<LevelDefinition>();
            var errors = new List<string>();
            foreach (var f in files)
            {
                try { defs.Add(BuildLevel(LevelFile.Parse(f))); }
                catch (Exception e) { errors.Add($"{Path.GetFileName(f)}: {e.Message}"); }
            }
            if (errors.Count > 0) throw new Exception("Level build errors:\n" + string.Join("\n", errors));

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.levels = defs.ToArray();
            EditorUtility.SetDirty(catalog);

            MenuAssetsBuilder.Build();
            BuildBootScene();
            RegisterScenes(defs);
            AssetDatabase.SaveAssets();
            Debug.Log($"Project Troll: built {defs.Count} levels.");
        }

        /// <summary>Build order: Boot, the levels in catalog order, then the dev test scenes.</summary>
        private static void RegisterScenes(List<LevelDefinition> defs)
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(BootScenePath, true) };
            foreach (var d in defs) list.Add(new EditorBuildSettingsScene(ScenePathFor(d.levelId), true));
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path.Contains("/Scenes/Bootstrap/") || s.path.EndsWith("TrapTestRoom.unity"))
                    list.Add(new EditorBuildSettingsScene(s.path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Boot: the main menu over a quiet meadow (statue and boulder included, because of course).</summary>
        private static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var theme = LevelArt.Theme(ThemeIds[1]);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.cameraBackground;
            cam.transform.position = new Vector3(0f, 5.625f, -10f);
            var ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            ppc.stretchFill = true;

            LevelArt.Background(theme, -12f, 12f);
            var world = new GameObject("Scenery").transform;
            LevelArt.Terrain(world, "Ground", theme.ground, -12f, 12f, -2f, 1.5f);
            OnGround(world, "Characters/Player/player_idle_0.png", -6.2f, LevelArt.SortPlayer);
            OnGround(world, "Traps/statue_0.png", 6.8f, LevelArt.SortTraps);
            OnGround(world, "Traps/spikes.png", 3.6f, LevelArt.SortTraps);
            OnGround(world, "Traps/boulder.png", -8.6f, LevelArt.SortTraps);
            new GameObject("Game Boot").AddComponent<GameBoot>();
            Directory.CreateDirectory(Path.GetDirectoryName(BootScenePath));
            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        /// <summary>A sprite standing on the Boot scene's ground (top at y = 1.5), whatever its pivot.</summary>
        private static void OnGround(Transform parent, string sprite, float x, int order)
        {
            var go = LevelArt.Decor(parent, LevelArt.Sprite(sprite), x, 1.5f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            go.transform.position += Vector3.up * -sr.sprite.bounds.min.y;
        }

        private static string ScenePathFor(string id) => $"{SceneDir}/{id.Substring(0, 2)}/{id}.unity";

        // ------------------------------------------------------------------ one level

        public static LevelDefinition BuildLevel(LevelFile lf)
        {
            var theme = LevelArt.Theme(ThemeIds[lf.World]);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelArt.PlayerPrefabPath) ?? LevelArt.BuildPlayerPrefab();
            var g = lf.Grid;
            int W = g.Width, H = g.Height;

            var def = LoadOrCreate<LevelDefinition>($"{DefDir}/{lf.Id}.asset");
            def.levelId = lf.Id;
            def.displayName = lf.Name;
            def.world = lf.World;
            def.index = lf.Index;
            def.sceneName = lf.Id;
            def.theme = theme;
            def.difficulty = lf.Difficulty;
            def.parTime = lf.Par;
            def.trapTags = lf.Tags;
            def.solutionRoute = lf.Route;
            def.designNotes = lf.Notes;
            def.checkpointCount = g.Count('C');
            EditorUtility.SetDirty(def);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("Level").transform;
            var traps = new GameObject("Traps").transform;
            var decor = new GameObject("Decorations").transform;

            BuildTerrain(g, ThemeIds[lf.World], level);

            // Plank platforms.
            foreach (var run in g.Runs('='))
                LevelArt.Terrain(level, "Platform", theme.platform, run.x0, run.x1 + 1, run.y + 0.5f, run.y + 1f);

            // Invisible side walls and kill zone.
            Box(level, "Wall Left", new Vector2(-0.5f, H * 0.5f + 4f), new Vector2(1f, H + 16f), false);
            Box(level, "Wall Right", new Vector2(W + 0.5f, H * 0.5f + 4f), new Vector2(1f, H + 16f), false);
            Box(level, "Kill Zone", new Vector2(W * 0.5f, KillY), new Vector2(W + 20f, 2f), true).AddComponent<Hazard>();

            // Pit fill (lava) wherever the bottom row is open.
            if (theme.pitFill != null)
                foreach (var gap in g.BottomGaps())
                {
                    LevelArt.PitFill(theme, level, gap.x0, gap.x1 + 1, 0.55f);
                    var lava = Box(level, "Lava", new Vector2((gap.x0 + gap.x1 + 1) * 0.5f, 0.05f), new Vector2(gap.x1 + 1 - gap.x0, 0.6f), true);
                    lava.AddComponent<Hazard>();
                }

            // Static spikes.
            foreach (var run in g.Runs('^'))
                Spikes(traps, "Spikes", run, -1).AddComponent<Hazard>();

            // Traps that need a trigger, keyed by run for linking.
            var triggerable = new List<(Run run, Trap trap)>();
            foreach (var run in g.Runs('h')) triggerable.Add((run, HiddenSpikes(traps, run)));
            foreach (var run in g.Runs('c')) triggerable.Add((run, Ceiling(traps, run)));
            foreach (var rect in g.Rects('D')) triggerable.Add((rect, Floor(traps, theme, rect, false)));
            foreach (var rect in g.Rects('d')) Floor(traps, theme, rect, true);

            // Timed spikes.
            int timedIndex = 0;
            foreach (var run in g.Runs('t'))
                Timed(traps, run, lf.TimedDown, lf.TimedUp, lf.TimedStagger * timedIndex++);

            // ---- "Play with your senses": decoys that look dangerous, traps that look normal ----
            string themeId = ThemeIds[lf.World];
            foreach (var rect in g.Rects('k')) // cracked-looking floor that never breaks
                LevelArt.Terrain(level, "Decoy Cracked Floor (solid)", theme.groundCracked, rect.x0, rect.x1 + 1, rect.y, rect.y2 + 1, LevelArt.SortTerrain + 1);
            foreach (var run in g.Runs('f')) // spikes that sink as you walk up
            {
                int w = run.x1 + 1 - run.x0;
                var root = new GameObject("Decoy Spikes (sink when approached)");
                root.transform.SetParent(traps);
                root.transform.position = new Vector3(run.x0 + w * 0.5f, run.y, 0f);
                var child = Spikes(root.transform, "Spikes", run, -1);
                child.AddComponent<Hazard>();
                root.AddComponent<RetractingSpikes>().Configure(child.transform);
            }
            foreach (var run in g.Runs('u')) // crusher that never falls
            {
                int w = run.x1 + 1 - run.x0;
                var go = new GameObject("Decoy Crusher (never falls)");
                go.transform.SetParent(level);
                go.transform.position = new Vector3(run.x0 + w * 0.5f, run.y + 0.5f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LevelArt.Sprite("Traps/crusher.png");
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(w, 1f);
                sr.sortingOrder = LevelArt.SortTraps;
                go.AddComponent<BoxCollider2D>().size = new Vector2(w, 1f);
            }
            foreach (var rect in g.Rects('T')) // trapdoor drawn with real ground tiles: no tell at all
            {
                var go = new GameObject("T11 Disguised Trapdoor");
                go.transform.SetParent(traps);
                go.transform.position = new Vector3((rect.x0 + rect.x1 + 1) * 0.5f, (rect.y + rect.y2 + 1) * 0.5f, 0f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(rect.x1 + 1 - rect.x0, rect.y2 + 1 - rect.y);
                DisguiseAsGround(go, g, themeId, rect, LevelArt.SortTerrain);
                var trap = go.AddComponent<DisappearingFloor>();
                Set(trap, "fireOnPlayerContact", false);
                triggerable.Add((rect, trap));
            }
            foreach (var rect in g.Rects('G')) // crusher drawn as part of the ceiling
            {
                var go = new GameObject("T03 Disguised Crusher");
                go.transform.SetParent(traps);
                go.transform.position = new Vector3((rect.x0 + rect.x1 + 1) * 0.5f, (rect.y + rect.y2 + 1) * 0.5f, 0f);
                // A little smaller than its cells, so it does not start out touching the ceiling around it.
                go.AddComponent<BoxCollider2D>().size = new Vector2(rect.x1 + 1 - rect.x0 - 0.12f, rect.y2 + 1 - rect.y - 0.12f);
                go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<Hazard>().enabled = false;
                DisguiseAsGround(go, g, themeId, rect, LevelArt.SortTerrain);
                triggerable.Add((rect, go.AddComponent<FallingCeiling>()));
            }
            foreach (var run in g.Runs('P')) // ordinary-looking plank that drops
            {
                var go = LevelArt.Terrain(traps, "Plank That Drops", theme.platform, run.x0, run.x1 + 1, run.y + 0.5f, run.y + 1f);
                var trap = go.AddComponent<DisappearingFloor>();
                Set(trap, "fireOnPlayerContact", true);
                Set(trap, "contactFromAboveOnly", true);
                Set(trap, "triggerDelay", 0.3f);
            }
            var tileAll = TileFor(themeId, 15, 0).sprite;
            foreach (var run in g.Runs('i')) // invisible block, appears when bumped
            {
                int w = run.x1 + 1 - run.x0;
                var go = new GameObject("Hidden Block");
                go.transform.SetParent(traps);
                go.transform.position = new Vector3(run.x0 + w * 0.5f, run.y + 0.5f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = tileAll;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(w, 1f);
                sr.sortingOrder = LevelArt.SortTerrain + 1;
                go.AddComponent<BoxCollider2D>().size = new Vector2(w, 1f);
                go.AddComponent<HiddenBlock>();
            }

            // ---- Things that come for you ----
            var shadowSprite = LevelArt.Sprite("Traps/drop_shadow.png");
            foreach (char rc in "rR") // boulder from the sky: 'r' falls on its column, 'R' aims where the player will be
                foreach (var cell in g.Find(rc))
                {
                    var go = new GameObject(rc == 'R' ? "T19 Sky Drop (aimed)" : "T19 Sky Drop");
                    go.transform.SetParent(traps);
                    go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = LevelArt.Sprite("Traps/boulder.png");
                    sr.sortingOrder = LevelArt.SortTraps + 2;
                    var cc = go.AddComponent<CircleCollider2D>();
                    cc.radius = 0.42f;
                    go.AddComponent<Hazard>();
                    var sh = new GameObject("Shadow");
                    sh.transform.SetParent(traps);
                    var ssr = sh.AddComponent<SpriteRenderer>();
                    ssr.sprite = shadowSprite;
                    ssr.sortingOrder = LevelArt.SortTraps - 2;
                    ssr.enabled = false;
                    var drop = go.AddComponent<SkyDrop>();
                    drop.Configure(ssr, rc == 'R');
                    drop.ConfigureLifecycle(0.45f, -1f, 0f, false);
                    triggerable.Add((new Run(cell.x, cell.x, cell.y), drop));
                }
            foreach (var cell in g.Find('w')) // arrow from the right edge of the screen, at this row's height
            {
                var go = new GameObject("T21 Arrow");
                go.transform.SetParent(traps);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.72f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LevelArt.Sprite("Traps/arrow.png");
                sr.sortingOrder = LevelArt.SortTraps + 2;
                go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.16f);
                go.AddComponent<Hazard>();
                var wgo = new GameObject("Arrow Warning");
                wgo.transform.SetParent(traps);
                var wsr = wgo.AddComponent<SpriteRenderer>();
                wsr.sprite = LevelArt.Sprite("Traps/edge_warning.png");
                wsr.sortingOrder = LevelArt.SortTraps + 3;
                wsr.enabled = false;
                var arrowTrap = go.AddComponent<Arrow>();
                arrowTrap.Configure(wsr);
                arrowTrap.ConfigureLifecycle(0.3f, -1f, 0f, false);
                triggerable.Add((new Run(cell.x, cell.x, cell.y), arrowTrap));
            }
            var statueAwake = new[] { LevelArt.Sprite("Traps/statue_1.png"), LevelArt.Sprite("Traps/statue_2.png") };
            foreach (var cell in g.Find('a')) // stone statue that wakes when you walk past and chases you
            {
                var go = new GameObject("T20 Chaser (statue)");
                go.transform.SetParent(traps);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LevelArt.Sprite("Traps/statue_0.png");
                sr.sortingOrder = LevelArt.SortTraps + 1;
                go.AddComponent<CircleCollider2D>().radius = 0.36f;
                go.AddComponent<Hazard>().enabled = false;
                var chaser = go.AddComponent<Chaser>();
                chaser.Configure(sr.sprite, statueAwake, lf.ChaseTime);
                chaser.ConfigureLifecycle(0.5f, lf.ChaseTime, 0f, false);
                var wake = Box(traps, "Chaser Wake Trigger", new Vector2(cell.x + 2.5f, 6f), new Vector2(0.5f, 12f), true);
                var tt = wake.AddComponent<TrapTrigger>();
                var tso = new SerializedObject(tt);
                LevelArt.SetArray(tso.FindProperty("traps"), new UnityEngine.Object[] { chaser });
                tso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Moving platforms.
            foreach (var run in g.Runs('m')) Mover(traps, g, run, lf.Speed, false);
            foreach (var run in g.Runs('M')) Mover(traps, g, run, lf.Speed, true);

            // Exit (optionally a fake exit that flees to E).
            var exitCell = g.Single('E');
            var fakeCells = g.Find('x');
            if (fakeCells.Count > 1) throw new Exception("At most one fake exit 'x'.");
            if (fakeCells.Count == 1)
            {
                var fx = fakeCells[0];
                var fake = LevelArt.Portal("Fake Exit (real exit)");
                fake.transform.SetParent(traps);
                fake.transform.position = new Vector3(fx.x + 0.5f, fx.y + 1f, 0f);
                fake.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                fake.AddComponent<LevelExit>();
                var fe = fake.AddComponent<FakeExit>();
                Set(fe, "relocateOffset", new Vector2(exitCell.x - fx.x, exitCell.y - fx.y));
                triggerable.Add((new Run(fx.x, fx.x, fx.y), fe));
            }
            else
            {
                var exit = LevelArt.Portal("Level Exit");
                exit.transform.SetParent(level);
                exit.transform.position = new Vector3(exitCell.x + 0.5f, exitCell.y + 1f, 0f);
                exit.AddComponent<LevelExit>();
            }

            // Triggers: '!' fires the nearest triggered trap to its right, '?' every one within 10 units.
            var linked = new HashSet<Trap>();
            foreach (char tc in "!?")
                foreach (var col in g.Columns(tc))
                {
                    var targets = triggerable.Where(t => t.run.x0 + 0.5f >= col.x0).OrderBy(t => t.run.x0).ToList();
                    if (tc == '!') targets = targets.Take(1).ToList();
                    else targets = targets.Where(t => t.run.x0 - col.x0 <= 10).ToList();
                    if (targets.Count == 0) throw new Exception($"Trigger at x={col.x0} has no trap to its right.");
                    var trig = Box(traps, "Trigger", new Vector2(col.x0 + 0.5f, (col.y0 + col.y1 + 1) * 0.5f),
                        new Vector2(0.5f, col.y1 + 1 - col.y0), true);
                    var tt = trig.AddComponent<TrapTrigger>();
                    var so = new SerializedObject(tt);
                    LevelArt.SetArray(so.FindProperty("traps"), targets.Select(t => (UnityEngine.Object)t.trap).ToArray());
                    so.ApplyModifiedPropertiesWithoutUndo();
                    foreach (var t in targets) linked.Add(t.trap);
                }
            foreach (var col in g.Columns('%')) // hesitation trigger: fires traps above/around it if you stand still
            {
                var targets = triggerable.Where(t => t.run.x0 <= col.x0 + 2 && t.run.x1 >= col.x0 - 2).ToList();
                if (targets.Count == 0) throw new Exception($"Hesitation trigger '%' at x={col.x0} has no trap within 2 tiles.");
                var trig = Box(traps, "Hesitation Trigger", new Vector2(col.x0 + 0.5f, (col.y0 + col.y1 + 1) * 0.5f),
                    new Vector2(1f, col.y1 + 1 - col.y0), true);
                var tt = trig.AddComponent<TrapTrigger>();
                var so = new SerializedObject(tt);
                LevelArt.SetArray(so.FindProperty("traps"), targets.Select(t => (UnityEngine.Object)t.trap).ToArray());
                so.FindProperty("dwellTime").floatValue = 0.45f;
                so.ApplyModifiedPropertiesWithoutUndo();
                foreach (var t in targets) linked.Add(t.trap);
            }
            var cpOffF = LevelArt.Sprite("Traps/checkpoint_off.png");
            var cpOnF = LevelArt.Sprite("Traps/checkpoint_on.png");
            foreach (var k in g.Find('K')) // bait flag: looks real, saves nothing, springs nearby traps
            {
                var cp = new GameObject("Fake Checkpoint (bait)");
                cp.transform.SetParent(traps);
                cp.transform.position = new Vector3(k.x + 0.5f, k.y, 0f);
                var flagGo = new GameObject("Flag");
                flagGo.transform.SetParent(cp.transform, false);
                flagGo.transform.localPosition = new Vector3(0.1f, 1f, 0f);
                var fsr = flagGo.AddComponent<SpriteRenderer>();
                fsr.sprite = cpOffF;
                fsr.sortingOrder = LevelArt.SortTraps - 1;
                var col = cp.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1f, 2f);
                col.offset = new Vector2(0f, 1f);
                cp.AddComponent<Checkpoint>().Configure(fsr, cpOffF, cpOnF, true);
                var targets = triggerable.Where(t => t.run.x1 >= k.x - 4 && t.run.x0 <= k.x + 6).ToList();
                if (targets.Count == 0) throw new Exception($"Fake checkpoint at x={k.x} has no trap within 4 tiles behind / 6 ahead.");
                var tt = cp.AddComponent<TrapTrigger>();
                var tso = new SerializedObject(tt);
                LevelArt.SetArray(tso.FindProperty("traps"), targets.Select(t => (UnityEngine.Object)t.trap).ToArray());
                tso.ApplyModifiedPropertiesWithoutUndo();
                foreach (var t in targets) linked.Add(t.trap);
            }
            foreach (var t in triggerable)
                if (!linked.Contains(t.trap)) throw new Exception($"{t.trap.GetType().Name} at x={t.run.x0} y={t.run.y} has no trigger ('!' or '?').");

            // Checkpoints.
            var cpOff = LevelArt.Sprite("Traps/checkpoint_off.png");
            var cpOn = LevelArt.Sprite("Traps/checkpoint_on.png");
            foreach (var c in g.Find('C'))
            {
                var cp = new GameObject("Checkpoint");
                cp.transform.SetParent(level);
                cp.transform.position = new Vector3(c.x + 0.5f, c.y, 0f);
                var flagGo = new GameObject("Flag");
                flagGo.transform.SetParent(cp.transform, false);
                flagGo.transform.localPosition = new Vector3(0.1f, 1f, 0f);
                var sr = flagGo.AddComponent<SpriteRenderer>();
                sr.sprite = cpOff;
                sr.sortingOrder = LevelArt.SortTraps - 1;
                var col = cp.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1f, 2f);
                col.offset = new Vector2(0f, 1f);
                cp.AddComponent<Checkpoint>().Configure(sr, cpOff, cpOn);
            }

            // Spawn, player, runner.
            var s = g.Single('S');
            var spawnPos = new Vector2(s.x + 0.5f, s.y + 0.72f);
            var spawn = new GameObject("Spawn Point");
            spawn.transform.position = spawnPos;
            spawn.AddComponent<SpawnPoint>();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = spawnPos;
            new GameObject("Level Runner").AddComponent<LevelRunner>().Configure(def);

            Decorate(g, theme, decor, lf.Id.GetHashCode() & 0x7fffffff);
            LevelArt.Background(theme, 0f, W);
            var cam = LevelArt.Camera(player.transform, spawnPos, 0f, W, theme.cameraBackground);
            cam.GetComponent<CameraFollow>().SetBounds(0f, W, 0f, Mathf.Max(H + 1f, 12f));

            string path = ScenePathFor(lf.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(scene, path);
            return def;
        }

        // ------------------------------------------------------------------ terrain

        private static void BuildTerrain(Grid2 g, string themeId, Transform parent)
        {
            var gridGo = new GameObject("Terrain");
            gridGo.transform.SetParent(parent);
            gridGo.AddComponent<UnityEngine.Grid>().cellSize = Vector3.one;
            var tmGo = new GameObject("Ground");
            tmGo.transform.SetParent(gridGo.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            tmGo.AddComponent<TilemapRenderer>().sortingOrder = LevelArt.SortTerrain;
            var rb = tmGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tc = tmGo.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var comp = tmGo.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;

            for (int y = 0; y < g.Height; y++)
                for (int x = 0; x < g.Width; x++)
                {
                    if (g[x, y] != '#') continue;
                    tm.SetTile(new Vector3Int(x, y, 0), TileFor(themeId, Mask(g, x, y), Variant(x, y)));
                }
            // Bake the collider now: batch-mode builds never run the editor update that would,
            // and player builds use the saved composite shape (empty = fall through the floor).
            tm.RefreshAllTiles();
            tc.ProcessTilemapChanges();
            comp.GenerateGeometry();
            if (comp.pathCount == 0) throw new Exception("Terrain collider generated no geometry.");
        }

        private static int Mask(Grid2 g, int x, int y) =>
            (g.Solid(x, y + 1) ? 0 : 1) | (g.Solid(x + 1, y) ? 0 : 2)
            | (y == 0 || g.Solid(x, y - 1) ? 0 : 4) | (g.Solid(x - 1, y) ? 0 : 8);

        private static int Variant(int x, int y) => ((x * 7 + y * 3) ^ (x >> 2)) & 1;

        /// <summary>Child sprites drawing a rectangle of cells with exactly the tiles the ground would use.</summary>
        private static void DisguiseAsGround(GameObject parent, Grid2 g, string themeId, Run rect, int order)
        {
            for (int y = rect.y; y <= rect.y2; y++)
                for (int x = rect.x0; x <= rect.x1; x++)
                {
                    var cell = new GameObject($"Tile {x},{y}");
                    cell.transform.SetParent(parent.transform);
                    cell.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var sr = cell.AddComponent<SpriteRenderer>();
                    sr.sprite = TileFor(themeId, Mask(g, x, y), Variant(x, y)).sprite;
                    sr.sortingOrder = order;
                }
        }

        private static readonly Dictionary<string, Tile> tileCache = new Dictionary<string, Tile>();

        private static Tile TileFor(string themeId, int mask, int variant)
        {
            string key = $"{themeId}/g_{mask:00}_{variant}";
            if (tileCache.TryGetValue(key, out var t) && t != null) return t;
            string path = $"{TileDir}/{key}.asset";
            t = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (t == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                t = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(t, path);
            }
            t.sprite = LevelArt.Sprite($"Tilesets/{key.Replace("/g_", "/tiles/g_")}.png");
            t.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(t);
            tileCache[key] = t;
            return t;
        }

        // ------------------------------------------------------------------ traps

        private static GameObject Spikes(Transform parent, string name, Run run, int order)
        {
            int w = run.x1 + 1 - run.x0;
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(run.x0 + w * 0.5f, run.y + 0.3125f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/spikes_tile.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, 0.625f);
            sr.sortingOrder = order;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w - 0.3f, 0.45f);
            col.offset = new Vector2(0f, -0.06f);
            return go;
        }

        private static Trap HiddenSpikes(Transform parent, Run run)
        {
            int w = run.x1 + 1 - run.x0;
            var root = new GameObject("T01 Hidden Spikes");
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(run.x0 + w * 0.5f, run.y, 0f);
            var child = Spikes(root.transform, "Spikes", run, LevelArt.SortTraps + 1);
            child.AddComponent<Hazard>();
            var trap = root.AddComponent<HiddenSpikes>();
            Set(trap, "spikes", child.transform);
            Set(trap, "hiddenDepth", 0.7f);
            return trap;
        }

        private static void Timed(Transform parent, Run run, float down, float up, float phase)
        {
            int w = run.x1 + 1 - run.x0;
            var root = new GameObject("T08 Timed Spikes");
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(run.x0 + w * 0.5f, run.y, 0f);
            var child = Spikes(root.transform, "Spikes", run, -1); // behind terrain so they sink out of sight
            child.AddComponent<Hazard>();
            var ts = root.AddComponent<TimedSpikes>();
            Set(ts, "spikes", child.transform);
            Set(ts, "downTime", down);
            Set(ts, "upTime", up);
            Set(ts, "phase", phase);
            Set(ts, "hiddenDepth", 0.68f);
        }

        private static Trap Ceiling(Transform parent, Run run)
        {
            int w = run.x1 + 1 - run.x0;
            var go = new GameObject("T03 Falling Ceiling");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(run.x0 + w * 0.5f, run.y + 0.5f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/crusher.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, 1f);
            sr.sortingOrder = LevelArt.SortTraps;
            go.AddComponent<BoxCollider2D>().size = new Vector2(w, 1f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Hazard>().enabled = false;
            return go.AddComponent<FallingCeiling>();
        }

        private static Trap Floor(Transform parent, WorldTheme theme, Run rect, bool onContact)
        {
            var go = LevelArt.Terrain(parent, onContact ? "T02 Disappearing Floor" : "T11 Trapdoor", theme.groundCracked,
                rect.x0, rect.x1 + 1, rect.y, rect.y2 + 1, LevelArt.SortTerrain + 1);
            var trap = go.AddComponent<DisappearingFloor>();
            Set(trap, "fireOnPlayerContact", onContact);
            Set(trap, "contactFromAboveOnly", true);
            Set(trap, "triggerDelay", onContact ? 0.25f : 0f);
            return trap;
        }

        private static void Mover(Transform parent, Grid2 g, Run run, float speed, bool always)
        {
            int w = run.x1 + 1 - run.x0;
            int right = 0, left = 0, up = 0;
            while (g[run.x1 + 1 + right, run.y] == '>') right++;
            while (g[run.x0 - 1 - left, run.y] == '<') left++;
            while (g[run.x0, run.y + 1 + up] == ':') up++;
            // Lifts stop a hair above the ledge so the player doesn't catch on its corner.
            var travel = new Vector2(right - left, up > 0 ? up + 0.09f : 0f);
            if (travel == Vector2.zero) throw new Exception($"Moving platform at x={run.x0} y={run.y} has no '>', '<' or ':' travel cells.");
            var go = new GameObject(always ? "T04 Moving Platform (looping)" : "T04 Moving Platform");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(run.x0 + w * 0.5f, run.y + 0.75f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.Sprite("Traps/lift.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, 0.5f);
            sr.sortingOrder = LevelArt.SortTraps;
            go.AddComponent<BoxCollider2D>().size = new Vector2(w, 0.5f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var mp = go.AddComponent<MovingPlatform>();
            Set(mp, "travel", travel);
            Set(mp, "speed", speed);
            Set(mp, "moveOnStart", always);
            Set(mp, "pingPong", always);
            if (always) Set(mp, "endPause", 0.9f); // looping platforms rest long enough to step on fairly
            Set(mp, "fireOnPlayerContact", !always);
            Set(mp, "contactFromAboveOnly", true);
        }

        // ------------------------------------------------------------------ decoration

        private static void Decorate(Grid2 g, WorldTheme theme, Transform parent, int seed)
        {
            if (theme.decorations == null || theme.decorations.Length == 0) return;
            var rng = new System.Random(seed);
            int lastX = -10;
            for (int x = 1; x < g.Width - 1; x++)
                for (int y = g.Height - 2; y >= 0; y--)
                {
                    if (g[x, y] != '#' || g[x, y + 1] != '.' || g[x, y + 2] != '.') continue;
                    if (x - lastX < 2 || rng.NextDouble() > 0.3) break;
                    bool clear = true;
                    for (int dx = -2; dx <= 2 && clear; dx++)
                        for (int dy = -1; dy <= 6 && clear; dy++)
                        {
                            char c = g[x + dx, y + dy];
                            if (c != '.' && c != '#' && c != '=' && c != 'T' && c != 'k') clear = false;
                        }
                    if (!clear) break;
                    var sprite = theme.decorations[rng.Next(theme.decorations.Length)];
                    LevelArt.Decor(parent, sprite, x + 0.5f, y + 1f, rng.Next(2) == 0);
                    lastX = x;
                    break;
                }
        }

        // ------------------------------------------------------------------ helpers

        private static GameObject Box(Transform parent, string name, Vector2 center, Vector2 size, bool trigger)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = trigger;
            return go;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void Set(UnityEngine.Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field) ?? throw new ArgumentException($"No field '{field}' on {target.GetType().Name}");
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case float f: p.floatValue = f; break;
                case Vector2 v: p.vector2Value = v; break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                default: throw new ArgumentException($"Unsupported type for '{field}'");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ parsing

        /// <summary>A horizontal run (x0..x1 on row y) or a rectangle (rows y..y2).</summary>
        public struct Run
        {
            public int x0, x1, y, y2;
            public Run(int x0, int x1, int y, int y2 = -1) { this.x0 = x0; this.x1 = x1; this.y = y; this.y2 = y2 < 0 ? y : y2; }
        }

        public struct Col { public int x0, y0, y1; }

        /// <summary>Character grid with row 0 at the bottom.</summary>
        public class Grid2
        {
            private readonly char[][] rows; // rows[y][x], y=0 bottom
            public int Width { get; }
            public int Height => rows.Length;

            public Grid2(List<string> topDown)
            {
                Width = topDown.Max(r => r.Length);
                rows = topDown.AsEnumerable().Reverse()
                    .Select(r => r.PadRight(Width, '.').Replace(' ', '.').ToCharArray()).ToArray();
            }

            public char this[int x, int y] => x < 0 || y < 0 || x >= Width || y >= Height ? '.' : rows[y][x];
            /// <summary>Looks like ground for auto-tiling: real ground plus disguised traps (T, G).</summary>
            public bool Solid(int x, int y) { char c = this[x, y]; return c == '#' || c == 'T' || c == 'G'; }

            public int Count(char c) => rows.Sum(r => r.Count(ch => ch == c));

            public List<Vector2Int> Find(char c)
            {
                var list = new List<Vector2Int>();
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                        if (rows[y][x] == c) list.Add(new Vector2Int(x, y));
                return list;
            }

            public Vector2Int Single(char c)
            {
                var f = Find(c);
                if (f.Count != 1) throw new Exception($"Expected exactly one '{c}', found {f.Count}.");
                return f[0];
            }

            public IEnumerable<Run> Runs(char c)
            {
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        if (rows[y][x] != c) continue;
                        int x1 = x;
                        while (this[x1 + 1, y] == c) x1++;
                        yield return new Run(x, x1, y);
                        x = x1;
                    }
            }

            /// <summary>Runs merged upward into rectangles when the same span repeats.</summary>
            public IEnumerable<Run> Rects(char c)
            {
                var runs = Runs(c).ToList();
                var used = new HashSet<int>();
                for (int i = 0; i < runs.Count; i++)
                {
                    if (used.Contains(i)) continue;
                    var r = runs[i];
                    int top = r.y;
                    while (true)
                    {
                        int j = runs.FindIndex(o => o.y == top + 1 && o.x0 == r.x0 && o.x1 == r.x1);
                        if (j < 0) break;
                        used.Add(j);
                        top++;
                    }
                    yield return new Run(r.x0, r.x1, r.y, top);
                }
            }

            public IEnumerable<Col> Columns(char c)
            {
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                    {
                        if (rows[y][x] != c) continue;
                        int y1 = y;
                        while (this[x, y1 + 1] == c) y1++;
                        yield return new Col { x0 = x, y0 = y, y1 = y1 };
                        y = y1;
                    }
            }

            public IEnumerable<Run> BottomGaps()
            {
                for (int x = 0; x < Width; x++)
                {
                    if (Solid(x, 0)) continue;
                    int x1 = x;
                    while (x1 + 1 < Width && !Solid(x1 + 1, 0)) x1++;
                    yield return new Run(x, x1, 0);
                    x = x1;
                }
            }
        }

        public class LevelFile
        {
            public string Id, Name, Route = "", Notes = "";
            public int World, Index, Difficulty = 1;
            public float Par = 20f, Speed = 3f, TimedDown = 1.6f, TimedUp = 1.0f, TimedStagger = 0f, ChaseTime = 6f;
            public string[] Tags = new string[0];
            public Grid2 Grid;

            public static LevelFile Parse(string file)
            {
                var lf = new LevelFile();
                var lines = File.ReadAllLines(file);
                int i = 0;
                var route = new List<string>();
                string section = null;
                for (; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.TrimEnd() == "grid:") { i++; break; }
                    if (section == "route" && (line.StartsWith(" ") || line.StartsWith("\t")))
                    {
                        route.Add(line.Trim());
                        continue;
                    }
                    section = null;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    int colon = line.IndexOf(':');
                    if (colon < 0) throw new Exception($"Bad header line {i + 1}: '{line}'");
                    string key = line.Substring(0, colon).Trim(), val = line.Substring(colon + 1).Trim();
                    switch (key)
                    {
                        case "id": lf.Id = val; break;
                        case "name": lf.Name = val; break;
                        case "difficulty": lf.Difficulty = int.Parse(val); break;
                        case "par": lf.Par = F(val); break;
                        case "speed": lf.Speed = F(val); break;
                        case "chase": lf.ChaseTime = F(val); break;
                        case "tags": lf.Tags = val.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries); break;
                        case "notes": lf.Notes = val; break;
                        case "timed":
                            var p = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            lf.TimedDown = F(p[0]); lf.TimedUp = F(p[1]);
                            if (p.Length > 2) lf.TimedStagger = F(p[2]);
                            break;
                        case "route":
                            section = "route";
                            if (val.Length > 0) route.Add(val);
                            break;
                        default: throw new Exception($"Unknown header '{key}'");
                    }
                }
                var gridLines = new List<string>();
                for (; i < lines.Length; i++)
                    if (lines[i].Trim().Length > 0) gridLines.Add(lines[i].TrimEnd());
                if (gridLines.Count == 0) throw new Exception("Missing grid.");
                if (string.IsNullOrEmpty(lf.Id) || lf.Id.Length != 6) throw new Exception("id must look like W1-L01.");
                lf.World = lf.Id[1] - '0';
                lf.Index = int.Parse(lf.Id.Substring(4));
                if (lf.World < 1 || lf.World > 3) throw new Exception("World must be 1-3.");
                if (Path.GetFileNameWithoutExtension(file) != lf.Id) throw new Exception($"File name must match id {lf.Id}.");
                lf.Name ??= lf.Id;
                lf.Route = string.Join("\n", route);
                if (string.IsNullOrWhiteSpace(lf.Route)) throw new Exception("Every level needs a solution route.");
                lf.Grid = new Grid2(gridLines);
                const string legal = ".#=SECh^tdDcmM><:x!?kfuTGPKi%rRwa";
                foreach (var row in gridLines)
                    foreach (char ch in row)
                        if (ch != ' ' && legal.IndexOf(ch) < 0) throw new Exception($"Unknown grid character '{ch}'.");
                return lf;
            }

            private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        }
    }
}
