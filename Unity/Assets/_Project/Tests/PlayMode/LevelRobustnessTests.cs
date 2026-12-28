using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProjectTroll.Levels;
using ProjectTroll.Player;
using ProjectTroll.Progression;
using ProjectTroll.Save;
using ProjectTroll.Tools;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// M8 robustness ("monkey") pass. For every level, several episodes: follow the solution route for
/// part of the level, then press random keys. Every frame it checks the player never leaves the
/// level alive, never sits inside solid ground, never stops being able to move or die, and that
/// no errors are logged. Fixed seeds, so failures reproduce.
/// </summary>
public class LevelRobustnessTests : InputTestFixture
{
    private const float FrameTime = 1f / 60f;
    private const float RandomSeconds = 12f;
    private static readonly float[] RouteFractions = { 0.15f, 0.45f, 0.75f };

    private Keyboard keyboard;
    private readonly HashSet<Key> down = new HashSet<Key>();

    public static IEnumerable<string> LevelIds() => LevelValidationTests.LevelIds();

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
        SaveSystem.FilePath = Path.Combine(Application.temporaryCachePath, "pt_monkey", "save.json");
        SaveSystem.DeleteAll();
        GameProgress.Reload();
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
    }

    public override void TearDown()
    {
        Time.captureDeltaTime = 0f;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        down.Clear();
        SaveSystem.DeleteAll();
        SaveSystem.FilePath = null;
        GameProgress.Reload();
        base.TearDown();
    }

    private void Set(Key key, bool on)
    {
        if (on && down.Add(key)) Press(keyboard[key]);
        else if (!on && down.Remove(key)) Release(keyboard[key]);
    }

    private void ReleaseAll()
    {
        foreach (var k in down.ToArray()) Set(k, false);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator RandomPlayFindsNoEscapesStuckStatesOrErrors([ValueSource(nameof(LevelIds))] string levelId)
    {
        var def = GameProgress.Catalog.Find(levelId);
        Assert.IsNotNull(def);
        yield return SceneManager.LoadSceneAsync(def.sceneName);
        yield return new WaitForSeconds(0.3f);
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var body = player.GetComponent<Rigidbody2D>();
        var col = player.GetComponent<Collider2D>();
        var cam = Object.FindAnyObjectByType<ProjectTroll.Gameplay.CameraFollow>();
        float width = LevelWidth();
        var problems = new List<string>();
        var rng = new System.Random(levelId.GetHashCode() & 0x7fffffff);
        var solid = new ContactFilter2D { useTriggers = false };
        var overlaps = new Collider2D[8];
        int episodes = 0, deaths0 = life.DeathCount;

        Time.captureDeltaTime = FrameTime;
        foreach (float fraction in RouteFractions)
        {
            episodes++;
            ReleaseAll();
            LevelRunner.Current.Restart();
            yield return null;

            // 1) Route prefix: get somewhere interesting.
            var route = new RouteRunner(def.solutionRoute, player, (key, on) => Set(key, on));
            float prefix = def.parTime * fraction, t = 0f;
            while (t < prefix && route.Tick() == RouteRunner.Status.Running) { t += FrameTime; yield return null; }
            ReleaseAll();

            // 2) Random play with per-frame checks.
            float elapsed = 0f, nextChange = 0f, stillFor = 0f, embeddedFor = 0f;
            Vector2 lastPos = body.position;
            while (elapsed < RandomSeconds)
            {
                if (elapsed >= nextChange)
                {
                    ReleaseAll();
                    int a = rng.Next(10);
                    if (a < 4) Set(Key.D, true);                                     // run right
                    else if (a < 6) { Set(Key.D, true); Set(Key.Space, true); }     // jump right
                    else if (a < 7) Set(Key.A, true);                                // back off
                    else if (a < 8) { Set(Key.A, true); Set(Key.Space, true); }     // jump back
                    else if (a < 9) Set(Key.Space, true);                            // jump in place
                    // else: stand still (hesitating is a valid way to play here)
                    nextChange = elapsed + 0.15f + (float)rng.NextDouble() * 0.7f;
                }
                elapsed += FrameTime;
                yield return null;
                if (LevelRunner.Current == null || LevelRunner.Current.IsComplete) break;

                Vector2 p = body.position;
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y))
                { problems.Add($"ep{episodes}: player position is not a number"); break; }
                if (!life.IsDead)
                {
                    if (p.x < -0.6f || p.x > width + 0.6f) problems.Add($"ep{episodes}: alive outside the level at {p}");
                    if (p.y < -3.6f) problems.Add($"ep{episodes}: alive below the kill zone at {p}");

                    // Inside solid ground (shrunk collider overlapping a non-trigger collider other than its own).
                    var b = col.bounds;
                    int n = Physics2D.OverlapBox(b.center, b.size * 0.5f, 0f, solid, overlaps);
                    bool embedded = false;
                    for (int i = 0; i < n; i++)
                        if (overlaps[i] != col && overlaps[i].GetComponentInParent<PlayerLife>() == null) embedded = true;
                    embeddedFor = embedded ? embeddedFor + FrameTime : 0f;
                    if (embeddedFor > 0.5f) { problems.Add($"ep{episodes}: stuck inside {overlaps[0].name} at {p}"); embeddedFor = -999f; }

                    stillFor = (p - lastPos).sqrMagnitude < 1e-6f && down.Count > 0 ? stillFor + FrameTime : 0f;
                    if (stillFor > 4f) { problems.Add($"ep{episodes}: can't move for 4 s at {p} (keys {string.Join("+", down)})"); stillFor = -999f; }
                }
                lastPos = p;
                if (cam != null && !life.IsDead && Mathf.Abs(cam.transform.position.x - p.x) > 12f)
                { problems.Add($"ep{episodes}: camera lost the player ({cam.transform.position.x:F1} vs {p.x:F1})"); }
                if (problems.Count > 6) break;
            }
            if (problems.Count > 6) break;
        }
        ReleaseAll();
        Time.captureDeltaTime = 0f;
        Debug.Log($"[Monkey] {levelId}: {episodes} episodes, {life.DeathCount - deaths0} deaths, {problems.Count} problems");
        Assert.IsEmpty(problems, $"{levelId} '{def.displayName}':\n" + string.Join("\n", problems.Distinct().Take(6)));
    }

    /// <summary>Level width from the side walls the builder adds (right wall's inner edge).</summary>
    private static float LevelWidth()
    {
        var exit = Object.FindAnyObjectByType<ProjectTroll.Gameplay.LevelExit>();
        float w = 0f;
        foreach (var c in Object.FindObjectsByType<BoxCollider2D>())
            if (c.name.Contains("Wall") && !c.isTrigger) w = Mathf.Max(w, c.bounds.min.x);
        if (w <= 0f && exit != null) w = exit.transform.position.x + 4f;
        return w;
    }
}
