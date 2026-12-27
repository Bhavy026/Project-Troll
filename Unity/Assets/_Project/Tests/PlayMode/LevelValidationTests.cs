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
/// Completion validation: plays every level's solution route in the real physics and requires
/// reaching the exit with zero deaths. Every frame advances exactly 1/60 s of game time (like the
/// real game at 60 fps) but frames run as fast as the machine allows, so the suite stays quick.
/// The dev build's autoplay replays the same routes in real time.
/// </summary>
public class LevelValidationTests : InputTestFixture
{
    private const float FrameTime = 1f / 60f;
    private Keyboard keyboard;
    private string dir;

    public static IEnumerable<string> LevelIds()
    {
        var c = Resources.Load<LevelCatalog>("LevelCatalog");
        return c == null ? new[] { "missing-catalog" } : c.levels.Select(l => l.levelId).ToArray();
    }

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
        dir = Path.Combine(Application.temporaryCachePath, "pt_level_tests");
        SaveSystem.FilePath = Path.Combine(dir, "save.json");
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
        SaveSystem.DeleteAll();
        SaveSystem.FilePath = null;
        GameProgress.Reload();
        base.TearDown();
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator LevelIsCompletableWithoutDying([ValueSource(nameof(LevelIds))] string levelId)
    {
        var def = GameProgress.Catalog.Find(levelId);
        Assert.IsNotNull(def, $"{levelId} missing from catalog");
        yield return SceneManager.LoadSceneAsync(def.sceneName);
        yield return new WaitForSeconds(0.3f);
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();

        Time.captureDeltaTime = FrameTime;
        int frames = 0;
        float realStart = Time.realtimeSinceStartup;
        var route = new RouteRunner(def.solutionRoute, player, (key, down) =>
        {
            if (down) Press(keyboard[key]); else Release(keyboard[key]);
        });
        while (route.Tick() == RouteRunner.Status.Running) { frames++; yield return null; }
        float real = Time.realtimeSinceStartup - realStart;
        Time.captureDeltaTime = 0f;

        Debug.Log($"[LevelValidation] {levelId}: {route.State} - {route.Message} ({frames / Mathf.Max(real, 0.01f):F0} fps)");
        Assert.AreEqual(RouteRunner.Status.Succeeded, route.State, $"{levelId} '{def.displayName}': {route.Message}");
        Assert.AreEqual(0, life.DeathCount, "The solution route must not die.");
        Assert.IsTrue(GameProgress.IsCompleted(def), "Completion should be recorded.");
        Assert.That(LevelRunner.Current.ElapsedTime, Is.LessThan(def.parTime * 2f + 5f), "Route far slower than par: check par time.");
    }
}
