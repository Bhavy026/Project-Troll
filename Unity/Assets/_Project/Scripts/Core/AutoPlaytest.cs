#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using ProjectTroll.Progression;
using ProjectTroll.Save;
using ProjectTroll.Tools;
using ProjectTroll.Traps;
using ProjectTroll.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace ProjectTroll.Core
{
    /// <summary>
    /// Development-only scripted playtest. Launch a dev build with
    ///   -autoplaytest -autoplaytest-out /some/dir [-autoplaytest-scene TrapTestRoom]
    /// or, to replay every level's solution route at normal speed,
    ///   -autoplaytest -autoplaytest-out /some/dir -autoplaytest-levels all   (or W1-L01,W2-L15)
    /// It drives a virtual keyboard, saves screenshots, writes autoplaytest.log and quits
    /// with exit code 0 (all checks passed) or 1. Not compiled into release builds.
    /// </summary>
    public class AutoPlaytest : MonoBehaviour
    {
        private Keyboard keyboard;
        private Key[] held = Array.Empty<Key>();
        private string outDir;
        private string sceneName;
        private string levels;
        private bool menus;
        private readonly HashSet<Key> routeKeys = new HashSet<Key>();
        private readonly StringBuilder log = new StringBuilder();
        private PlayerController player;
        private PlayerLife life;
        private Camera cam;
        private int failures;
        private bool exitReached;
        private float maxDelta;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-autoplaytest") < 0) return;
            var go = new GameObject("AutoPlaytest");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<AutoPlaytest>();
            t.outDir = Arg(args, "-autoplaytest-out") ?? Application.persistentDataPath;
            t.sceneName = Arg(args, "-autoplaytest-scene");
            t.levels = Arg(args, "-autoplaytest-levels");
            t.menus = Array.IndexOf(args, "-autoplaytest-menus") >= 0;
            if (t.sceneName == null && t.levels == null && !t.menus) t.sceneName = "Bootstrap";
            Directory.CreateDirectory(t.outDir);
            SaveSystem.FilePath = Path.Combine(t.outDir, "autoplay_save.json"); // never touch the real save
            SaveSystem.DeleteAll();
            GameProgress.Reload();
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private void Update()
        {
            if (Time.frameCount > 5) maxDelta = Mathf.Max(maxDelta, Time.unscaledDeltaTime);
            // Re-send held keys every frame so the state persists.
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState(held));
        }

        private float X => player.transform.position.x;
        private float Y => player.transform.position.y;

        private IEnumerator Start()
        {
            Directory.CreateDirectory(outDir);
            // The compositor throttles vsync for windows that aren't visible (to ~1 fps), which
            // would make scripted timing meaningless. Disable vsync and cap at 60 for the test run.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("AutoplayKeyboard");
            keyboard.MakeCurrent();
            LevelExit.Reached += _ => exitReached = true;

            if (menus)
            {
                yield return MenusScenario();
                Finish();
                yield break;
            }
            if (levels != null)
            {
                yield return LevelsScenario();
                Finish();
                yield break;
            }

            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                yield return null;
            }
            yield return new WaitForSeconds(1.0f);

            player = FindAnyObjectByType<PlayerController>();
            life = player != null ? player.GetComponent<PlayerLife>() : null;
            cam = Camera.main;
            if (player == null || life == null) { Check("player found", false, "none"); Finish(); yield break; }

            Write($"SCENE {SceneManager.GetActiveScene().name}");
            if (SceneManager.GetActiveScene().name == "TrapTestRoom") yield return TrapRoomScenario();
            else yield return BootstrapScenario();
            Finish();
        }

        // ---------------- Bootstrap course (M3) ----------------

        private IEnumerator BootstrapScenario()
        {
            yield return Shot("01_spawn");
            Check("spawned grounded at spawn", player.IsGrounded && Mathf.Abs(X + 10f) < 0.2f, $"x={X:F2}");

            float camStart = cam.transform.position.x;
            held = new[] { Key.D };
            yield return WaitUntil(() => X > 1.5f, 4f);
            yield return Shot("02_running_camera_follows");
            Check("camera follows player", cam.transform.position.x > camStart + 3f, $"camX {camStart:F2} -> {cam.transform.position.x:F2}");
            yield return WaitUntil(() => Y < -6f, 3f);
            held = Array.Empty<Key>();
            yield return Shot("03_falling_into_gap");
            yield return WaitUntil(() => life.DeathCount == 1, 3f);
            Check("dies after falling in gap", life.DeathCount == 1, $"deaths={life.DeathCount}");
            float diedAt = Time.time;
            yield return WaitUntil(() => !life.IsDead, 2f);
            Check("respawns quickly", !life.IsDead && Time.time - diedAt < 0.6f, $"{Time.time - diedAt:F2}s");
            yield return new WaitForSeconds(0.15f);
            yield return Shot("04_respawned_at_start");

            held = new[] { Key.D };
            yield return WaitUntil(() => X >= 2.8f, 4f);
            yield return Jump(0.35f, "05_jumping_the_gap");
            yield return WaitUntil(() => player.IsGrounded || life.IsDead, 3f);
            Check("cleared the gap", !life.IsDead && X > 7f, $"x={X:F2}");
            yield return WaitUntil(() => X >= 17.8f, 4f);
            yield return Jump(0.35f, null);
            yield return WaitUntil(() => player.IsGrounded, 3f);
            yield return Shot("06_on_the_step");
            yield return WaitUntil(() => exitReached || life.IsDead, 4f);
            held = Array.Empty<Key>();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("07_exit_reached");
            Check("reached the exit", exitReached, $"x={X:F2}");
            Check("no deaths on intended route", life.DeathCount == 1, $"deaths={life.DeathCount}");
        }

        // ---------------- Trap Test Room (M4) ----------------

        private IEnumerator TrapRoomScenario()
        {
            var spikes = FindAnyObjectByType<HiddenSpikes>();
            var floor = FindAnyObjectByType<DisappearingFloor>();
            var ceiling = FindAnyObjectByType<FallingCeiling>();
            var platform = FindAnyObjectByType<MovingPlatform>();
            var fakeExit = FindAnyObjectByType<FakeExit>();
            Check("all five traps present", spikes && floor && ceiling && platform && fakeExit, "");

            yield return Shot("01_trap_room_spawn");

            // 1) Walk straight into the hidden spikes: they pop and kill.
            held = new[] { Key.D };
            yield return WaitUntil(() => spikes.SpikesOut, 3f);
            yield return Shot("02_spikes_pop_up");
            yield return WaitUntil(() => life.IsDead, 2f);
            held = Array.Empty<Key>();
            Check("walking into hidden spikes kills", life.DeathCount == 1, $"deaths={life.DeathCount} x={X:F2}");
            yield return WaitUntil(() => !life.IsDead, 2f);
            yield return new WaitForSeconds(0.15f);
            yield return Shot("03_respawn_spikes_hidden_again");
            Check("spikes reset on respawn", !spikes.SpikesOut && spikes.State == TrapState.Dormant, $"{spikes.State}");

            // 2) Now with knowledge: jump the spikes.
            held = new[] { Key.D };
            yield return WaitUntil(() => X >= -3.3f, 3f);
            yield return Jump(0.35f, "04_jumping_over_spikes");
            yield return WaitUntil(() => X > 3f || life.IsDead, 3f);
            Check("cleared the spikes", !life.IsDead && X > 3f, $"x={X:F2}");

            // 3) Jump the disappearing floor.
            yield return WaitUntil(() => X >= 8.3f && player.IsGrounded, 3f);
            yield return Jump(0.35f, "05_jumping_disappearing_floor");
            yield return WaitUntil(() => X > 14f && player.IsGrounded || life.IsDead, 3f);
            Check("cleared the disappearing floor", !life.IsDead && X > 13f, $"x={X:F2}");

            // 4) Falling ceiling: step into the trigger, back off, hop the landed block.
            yield return WaitUntil(() => X >= 19.1f, 3f);
            held = new[] { Key.A };
            yield return new WaitForSeconds(0.3f);
            held = Array.Empty<Key>();
            yield return WaitUntil(() => ceiling.transform.position.y < 0f, 1f);
            yield return Shot("06_ceiling_falling");
            yield return WaitUntil(() => ceiling.HasLanded, 2f);
            Check("ceiling fell and landed", ceiling.HasLanded && !life.IsDead, $"blockY={ceiling.transform.position.y:F2}");
            held = new[] { Key.D };
            yield return WaitUntil(() => X >= 20f && player.IsGrounded, 2f);
            yield return Jump(0.35f, "07_hopping_landed_block");
            yield return WaitUntil(() => X > 25f && player.IsGrounded || life.IsDead, 3f);
            Check("hopped the landed block", !life.IsDead && X > 24.5f, $"x={X:F2}");

            // 5) Ride the moving platform.
            yield return WaitUntil(() => X >= 32.6f && player.IsGrounded, 3f);
            held = Array.Empty<Key>();
            yield return WaitUntil(() => platform.Progress > 0.5f, 3f);
            yield return Shot("08_riding_platform");
            yield return WaitUntil(() => platform.Progress >= 1f, 4f);
            Check("platform carried player across", !life.IsDead && X > 40f, $"x={X:F2}");

            // 6) The exit flees onto the ledge; follow it.
            held = new[] { Key.D };
            yield return WaitUntil(() => fakeExit.HasRelocated, 3f);
            yield return Shot("09_exit_ran_away");
            Check("exit ran away harmlessly", fakeExit.HasRelocated && !exitReached && !life.IsDead, $"doorX={fakeExit.transform.position.x:F2}");
            yield return WaitUntil(() => X >= 53f && player.IsGrounded, 3f);
            yield return Jump(0.35f, null);
            yield return WaitUntil(() => exitReached || life.IsDead, 3f);
            held = Array.Empty<Key>();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("10_exit_reached");
            Check("reached the relocated exit", exitReached, $"x={X:F2} y={Y:F2}");
            Check("only the deliberate death", life.DeathCount == 1, $"deaths={life.DeathCount}");
        }

        // ---------------- every level's solution route (M6) ----------------

        private IEnumerator LevelsScenario()
        {
            var catalog = GameProgress.Catalog;
            var wanted = levels == "all" ? null : new HashSet<string>(levels.Split(','));
            int played = 0;
            foreach (var def in catalog.levels)
            {
                if (wanted != null && !wanted.Contains(def.levelId)) continue;
                played++;
                SceneManager.LoadScene(def.sceneName);
                yield return null;
                yield return new WaitForSeconds(0.4f);
                player = FindAnyObjectByType<PlayerController>();
                life = player.GetComponent<PlayerLife>();
                yield return Shot($"{def.levelId}_a_start");

                routeKeys.Clear();
                held = Array.Empty<Key>();
                var route = new RouteRunner(def.solutionRoute, player, (key, down) =>
                {
                    if (down) routeKeys.Add(key); else routeKeys.Remove(key);
                    held = new List<Key>(routeKeys).ToArray();
                });
                float start = Time.time;
                bool midShot = false;
                while (route.Tick() == RouteRunner.Status.Running)
                {
                    if (!midShot && Time.time - start > def.parTime * 0.45f)
                    {
                        midShot = true;
                        yield return Shot($"{def.levelId}_b_mid");
                    }
                    else yield return null;
                }
                held = Array.Empty<Key>();
                yield return new WaitForSeconds(0.25f);
                yield return Shot($"{def.levelId}_c_end");
                Check($"{def.levelId} '{def.displayName}' completed without dying",
                    route.State == RouteRunner.Status.Succeeded && life.DeathCount == 0,
                    $"{route.Message}; deaths={life.DeathCount}; time={Time.time - start:F1}s par={def.parTime}");
            }
            Check("played at least one level", played > 0, $"{played} played");
            if (wanted == null)
                Check("progress saved for every level", GameProgress.CompletedCount == catalog.Count,
                    $"{GameProgress.CompletedCount}/{catalog.Count}");
        }

        // ---------------- helpers ----------------

        /// <summary>Hold Space (while keeping D held) for the given time; optional mid-jump screenshot.</summary>
        private IEnumerator Jump(float holdSeconds, string shotName)
        {
            held = new[] { Key.D, Key.Space };
            if (shotName != null)
            {
                yield return new WaitForSeconds(holdSeconds * 0.6f);
                yield return Shot(shotName);
                yield return new WaitForSeconds(holdSeconds * 0.4f);
            }
            else yield return new WaitForSeconds(holdSeconds);
            held = new[] { Key.D };
        }

        private IEnumerator WaitUntil(Func<bool> condition, float timeout)
        {
            float end = Time.time + timeout;
            while (!condition() && Time.time < end) yield return null;
        }

        // ---------------- Menus tour (M7) ----------------

        private IEnumerator UiShot(string name)
        {
            yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            Write($"SHOT {name} top={(GameUI.Instance != null && GameUI.Instance.Top != null ? GameUI.Instance.Top.GetType().Name : "none")}");
            yield return null;
        }

        private IEnumerator Tap(Key key)
        {
            held = new[] { key };
            yield return null;
            yield return null;
            held = Array.Empty<Key>();
            yield return null;
            yield return null;
        }

        private IEnumerator MenusScenario()
        {
            var cat = GameProgress.Catalog;
            for (int i = 0; i < 14; i++) GameProgress.RecordCompletion(cat.levels[i], 8f + i * 1.7f, i % 4);
            GameProgress.Data.totalDeaths = 57;
            SceneManager.LoadScene("Boot");
            yield return new WaitForSecondsRealtime(0.6f);
            Audio.AudioManager.Ensure();
            GameSettings.Apply(false);
            GameUI.Ensure().ShowMainMenu();
            yield return UiShot("m01_main_menu");
            Check("main menu shown", GameUI.Instance.Top is MainMenuScreen, GameUI.Instance.Top?.GetType().Name);
            Check("menu music", Audio.AudioManager.Instance.CurrentMusic == "menu", Audio.AudioManager.Instance.CurrentMusic);

            yield return Tap(Key.DownArrow);
            yield return Tap(Key.Enter);
            yield return UiShot("m02_level_select");
            Check("keyboard opens level select", GameUI.Instance.Top is LevelSelectScreen, GameUI.Instance.Top?.GetType().Name);
            yield return Tap(Key.Escape);
            GameUI.Instance.Push(new SettingsScreen());
            yield return UiShot("m03_settings");
            GameUI.Instance.Pop();
            GameUI.Instance.Push(new AchievementsScreen());
            yield return UiShot("m04_achievements");
            GameUI.Instance.ShowMainMenu();
            yield return null;

            yield return Tap(Key.Enter); // CONTINUE
            yield return new WaitForSecondsRealtime(1.0f);
            Check("continue loads the next level", SceneManager.GetActiveScene().name == "W2-L15", SceneManager.GetActiveScene().name);
            yield return UiShot("m05_level_banner_hud");
            var lifeHere = FindAnyObjectByType<PlayerLife>();
            if (lifeHere == null) yield break;
            lifeHere.Die();
            yield return new WaitForSecondsRealtime(0.15f);
            yield return UiShot("m06_death_taunt");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tap(Key.Escape);
            yield return UiShot("m07_pause");
            Check("esc pauses", Time.timeScale == 0f && GameUI.Instance.Top is PauseScreen, $"timeScale={Time.timeScale}");
            yield return Tap(Key.Escape);
            Check("esc resumes", Time.timeScale == 1f && GameUI.Instance.Top == null, $"timeScale={Time.timeScale}");

            var playerHere = FindAnyObjectByType<PlayerController>();
            var exit = FindAnyObjectByType<LevelExit>();
            playerHere.ResetMotion();
            playerHere.GetComponent<Rigidbody2D>().position = exit.transform.position;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return UiShot("m08_results");
            Check("results shown", GameUI.Instance.Top is ResultsScreen, GameUI.Instance.Top?.GetType().Name);
            GameUI.Instance.ShowCredits();
            yield return UiShot("m09_credits");
            Write($"INFO achievements={string.Join(",", GameProgress.Data.achievements)}");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            Write($"SHOT {name} pos=({X:F2}, {Y:F2}) grounded={player.IsGrounded} dead={life.IsDead}");
            yield return null;
        }

        private void Check(string what, bool ok, string detail)
        {
            if (!ok) failures++;
            Write($"{(ok ? "PASS" : "FAIL")} {what} ({detail})");
        }

        private void Write(string line)
        {
            Debug.Log("[AutoPlaytest] " + line);
            log.AppendLine(line);
        }

        private void Finish()
        {
            Write($"INFO frames={Time.frameCount} avgFps={Time.frameCount / Time.realtimeSinceStartup:F1} maxDelta={maxDelta:F3}s");
            Write(failures == 0 ? "RESULT: ALL CHECKS PASSED" : $"RESULT: {failures} CHECK(S) FAILED");
            File.WriteAllText(Path.Combine(outDir, "autoplaytest.log"), log.ToString());
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
#endif
