using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Platform;
using ProjectTroll.Player;
using ProjectTroll.Progression;
using ProjectTroll.Save;
using ProjectTroll.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>M7: menus, level select, settings, pause, HUD, results, credits, audio, platform.</summary>
public class UiTests : InputTestFixture
{
    private Keyboard keyboard;
    private string dir;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
        dir = Path.Combine(Application.temporaryCachePath, "pt_ui_tests");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = Path.Combine(dir, "save.json");
        GameProgress.Reload();
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        if (GameUI.Instance != null) GameUI.Instance.CloseAll();
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = null;
        GameProgress.Reload();
        PlatformServices.Reset();
        base.TearDown();
    }

    private IEnumerator Tap(ButtonControl key)
    {
        Press(key);
        yield return null;
        Release(key);
        yield return null;
    }

    private static IEnumerator Frames(int n)
    {
        for (int i = 0; i < n; i++) yield return null;
    }

    private static IEnumerator LoadScene(string name)
    {
        yield return SceneManager.LoadSceneAsync(name);
        yield return new WaitForSecondsRealtime(0.3f);
    }

    private static IEnumerator WaitForScene(string name, float timeout = 3f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
        yield return new WaitForSecondsRealtime(0.2f);
    }

    private static T Top<T>() where T : UiScreen => GameUI.Instance != null ? GameUI.Instance.Top as T : null;

    // ---------------- main menu ----------------

    [UnityTest]
    public IEnumerator BootShowsTheMainMenuAndContinueResumesFromTheSave()
    {
        var c = GameProgress.Catalog;
        for (int i = 0; i < 3; i++) GameProgress.RecordCompletion(c.levels[i], 10f, 0);
        GameProgress.Reload();
        yield return LoadScene("Boot");
        var menu = Top<MainMenuScreen>();
        Assert.IsNotNull(menu, "Boot shows the main menu.");
        Assert.AreEqual("Boot", SceneManager.GetActiveScene().name, "...and waits there.");
        Assert.AreEqual("CONTINUE", menu.Labels[0]);
        Assert.AreEqual("menu", AudioManager.Instance.CurrentMusic);

        yield return Tap(keyboard.enterKey);
        yield return WaitForScene("W1-L04");
        Assert.AreEqual("W1-L04", SceneManager.GetActiveScene().name);
        Assert.AreEqual("world1", AudioManager.Instance.CurrentMusic);
        StringAssert.Contains("W1-L04", GameUI.Instance.HudLevelText);
    }

    [UnityTest]
    public IEnumerator FreshSaveOffersNewGame()
    {
        yield return LoadScene("Boot");
        Assert.AreEqual("NEW GAME", Top<MainMenuScreen>().Labels[0]);
        yield return Tap(keyboard.enterKey);
        yield return WaitForScene("W1-L01");
        Assert.AreEqual("W1-L01", SceneManager.GetActiveScene().name);
    }

    // ---------------- level select ----------------

    [UnityTest]
    public IEnumerator LevelSelectRefusesLockedLevelsAndStartsUnlockedOnes()
    {
        GameProgress.RecordCompletion(GameProgress.Catalog.levels[0], 9f, 2);
        yield return LoadScene("Boot");
        yield return Tap(keyboard.downArrowKey);
        yield return Tap(keyboard.enterKey);
        var select = Top<LevelSelectScreen>();
        Assert.IsNotNull(select, "LEVEL SELECT opens the grid.");
        Assert.AreEqual("W1-L02", select.SelectedLevel.levelId, "Starts on the level to play next.");

        yield return Tap(keyboard.rightArrowKey);
        Assert.AreEqual("W1-L03", select.SelectedLevel.levelId);
        yield return Tap(keyboard.enterKey);
        yield return Frames(3);
        Assert.AreEqual("Boot", SceneManager.GetActiveScene().name, "A locked level does not start.");
        Assert.AreEqual("menu_locked", AudioManager.Instance.LastSfx);

        yield return Tap(keyboard.downArrowKey);
        Assert.AreEqual("W2-L15", select.SelectedLevel.levelId, "Down moves to the next world.");
        yield return Tap(keyboard.upArrowKey);
        yield return Tap(keyboard.leftArrowKey);
        yield return Tap(keyboard.leftArrowKey);
        Assert.AreEqual("W1-L01", select.SelectedLevel.levelId);
        yield return Tap(keyboard.enterKey);
        yield return WaitForScene("W1-L01");
        Assert.AreEqual("W1-L01", SceneManager.GetActiveScene().name, "A finished level can be replayed.");
    }

    [UnityTest]
    public IEnumerator BackLeavesLevelSelect()
    {
        yield return LoadScene("Boot");
        GameUI.Instance.Push(new LevelSelectScreen());
        yield return Frames(10);
        yield return Tap(keyboard.escapeKey);
        Assert.IsNotNull(Top<MainMenuScreen>());
    }

    // ---------------- settings ----------------

    [UnityTest]
    public IEnumerator SettingsChangeApplyAndAreSaved()
    {
        yield return LoadScene("Boot");
        GameUI.Instance.Push(new SettingsScreen());
        yield return Frames(10);
        var settings = Top<SettingsScreen>();
        Assert.AreEqual("MASTER VOLUME", settings.Labels[0]);
        yield return Tap(keyboard.leftArrowKey);
        yield return Tap(keyboard.leftArrowKey);
        Assert.AreEqual(0.8f, AudioManager.Instance.MasterVolume, 1e-4f, "Applies immediately.");

        settings.Select("SCREEN SHAKE");
        yield return Tap(keyboard.enterKey);
        Assert.IsFalse(CameraFollow.ShakeEnabled);

        yield return Tap(keyboard.escapeKey);
        Assert.IsNotNull(Top<MainMenuScreen>(), "Back returns to the menu.");
        GameProgress.Reload();
        Assert.AreEqual(0.8f, GameProgress.Data.settings.masterVolume, 1e-4f, "Saved to disk.");
        Assert.IsFalse(GameProgress.Data.settings.screenShake);
        GameProgress.Data.settings.screenShake = true;
        GameSettings.Apply(false);
    }

    // ---------------- in a level ----------------

    [UnityTest]
    public IEnumerator PauseFreezesTheGameAndBlocksInputUntilResumed()
    {
        yield return LoadScene("W1-L01");
        var player = Object.FindAnyObjectByType<PlayerController>();
        yield return Tap(keyboard.escapeKey);
        Assert.IsNotNull(Top<PauseScreen>(), "Esc opens the pause menu.");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(GameUI.BlocksGameplayInput);
        Assert.IsTrue(AudioManager.Instance.Ducked, "Music ducks while paused.");

        Press(keyboard.dKey);
        yield return Frames(5);
        Assert.AreEqual(0f, player.MoveInput, "Movement keys do nothing while paused.");
        Release(keyboard.dKey);

        yield return Tap(keyboard.escapeKey);
        Assert.IsNull(GameUI.Instance.Top, "Esc resumes.");
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator PauseMenuRestartsTheLevelAndGoesToTheMainMenu()
    {
        yield return LoadScene("W1-L01");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        player.ResetMotion();
        player.GetComponent<Rigidbody2D>().position = life.LevelStartPosition + new Vector2(6f, 0.5f);
        yield return new WaitForSeconds(0.3f);

        yield return Tap(keyboard.escapeKey);
        yield return Tap(keyboard.downArrowKey);
        yield return Tap(keyboard.enterKey); // RESTART LEVEL
        yield return new WaitForSecondsRealtime(0.2f); // real time: a stuck pause must fail, not hang
        Assert.AreEqual(1f, Time.timeScale);
        Assert.Less(Vector2.Distance(player.transform.position, life.LevelStartPosition), 0.4f, "Restart puts you at the start.");

        yield return Tap(keyboard.escapeKey);
        Top<PauseScreen>().Select("MAIN MENU");
        yield return Tap(keyboard.enterKey);
        yield return WaitForScene("Boot");
        Assert.AreEqual("Boot", SceneManager.GetActiveScene().name);
        Assert.IsNotNull(Top<MainMenuScreen>());
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator HudShowsTheLevelAndCountsDeaths()
    {
        yield return LoadScene("W1-L03");
        StringAssert.Contains("W1-L03", GameUI.Instance.HudLevelText);
        StringAssert.Contains("SURPRISE", GameUI.Instance.HudLevelText);
        Assert.AreEqual("0", GameUI.Instance.HudDeathsText);
        Object.FindAnyObjectByType<PlayerLife>().Die();
        yield return new WaitForSeconds(0.1f);
        Assert.AreEqual("1", GameUI.Instance.HudDeathsText);
        Assert.AreEqual("DEATH 1", GameUI.Instance.DeathPopText);
        Assert.AreEqual("death", AudioManager.Instance.LastSfx);
    }

    [UnityTest]
    public IEnumerator JumpPlaysASound()
    {
        yield return LoadScene("W1-L01");
        yield return new WaitForSeconds(0.3f);
        Press(keyboard.spaceKey);
        yield return new WaitForSeconds(0.1f);
        Release(keyboard.spaceKey);
        Assert.AreEqual("jump", AudioManager.Instance.LastSfx);
    }

    [UnityTest]
    public IEnumerator ResultsScreenContinuesOnAButtonPress()
    {
        yield return LoadScene("W1-L01");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var exit = Object.FindAnyObjectByType<LevelExit>();
        player.ResetMotion();
        player.GetComponent<Rigidbody2D>().position = exit.transform.position;
        yield return new WaitForSeconds(0.2f);
        Assert.IsNotNull(Top<ResultsScreen>(), "Finishing shows the results.");
        CollectionAssert.Contains(AudioManager.Instance.RecentSfx, "exit");
        yield return new WaitForSeconds(0.4f);
        yield return Tap(keyboard.spaceKey);
        yield return WaitForScene("W1-L02", 1.5f);
        Assert.AreEqual("W1-L02", SceneManager.GetActiveScene().name, "Space continues right away.");
    }

    [UnityTest]
    public IEnumerator FinishingTheLastLevelShowsTheCreditsThenTheMainMenu()
    {
        var c = GameProgress.Catalog;
        for (int i = 0; i < c.Count - 1; i++) GameProgress.RecordCompletion(c.levels[i], 10f, 1);
        yield return LoadScene(c.levels[c.Count - 1].sceneName);
        var player = Object.FindAnyObjectByType<PlayerController>();
        var exit = Object.FindObjectsByType<LevelExit>().First();
        player.ResetMotion();
        player.GetComponent<Rigidbody2D>().position = exit.transform.position;
        yield return new WaitForSeconds(0.3f);
        LevelRunner.Current.Advance();
        yield return null;
        Assert.IsNotNull(Top<CreditsScreen>(), "The end.");
        Assert.AreEqual("victory", AudioManager.Instance.CurrentMusic);
        Assert.IsTrue(PlatformServices.Current.IsAchievementUnlocked(Achievements.AllLevels));
        yield return new WaitForSecondsRealtime(1.1f);
        yield return Tap(keyboard.enterKey);
        yield return WaitForScene("Boot");
        Assert.IsNotNull(Top<MainMenuScreen>());
    }

    // ---------------- gamepad ----------------

    [UnityTest]
    public IEnumerator AGamepadCanDriveTheMenusPauseAndPlay()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            yield return LoadScene("Boot");
            yield return Tap(pad.dpad.down);
            yield return Tap(pad.buttonSouth);
            Assert.IsNotNull(Top<LevelSelectScreen>(), "D-pad + A open level select.");
            yield return Tap(pad.buttonEast);
            Assert.IsNotNull(Top<MainMenuScreen>(), "B goes back.");
            Assert.AreEqual("LEVEL SELECT", Top<MainMenuScreen>().Labels[Top<MainMenuScreen>().Selected], "The menu remembers where you were.");
            yield return Tap(pad.dpad.up);
            yield return Tap(pad.dpad.up);
            Assert.AreEqual("QUIT", Top<MainMenuScreen>().Labels[Top<MainMenuScreen>().Selected], "Up from the top wraps to the bottom.");
            yield return Tap(pad.dpad.down);
            yield return Tap(pad.buttonSouth); // NEW GAME
            yield return WaitForScene("W1-L01");

            var player = Object.FindAnyObjectByType<PlayerController>();
            yield return new WaitForSeconds(0.3f);
            float x0 = player.transform.position.x;
            Set(pad.leftStick, new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.transform.position.x, x0 + 1f, "Left stick runs.");
            Set(pad.leftStick, Vector2.zero);
            Press(pad.buttonSouth);
            yield return new WaitForSeconds(0.1f);
            Release(pad.buttonSouth);
            CollectionAssert.Contains(AudioManager.Instance.RecentSfx, "jump", "A jumps.");

            yield return Tap(pad.startButton);
            Assert.IsNotNull(Top<PauseScreen>(), "Start pauses.");
            yield return Tap(pad.startButton);
            Assert.IsNull(GameUI.Instance.Top, "Start resumes.");
            Press(pad.selectButton);
            yield return null;
            Release(pad.selectButton);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(Mathf.Abs(player.transform.position.x - Object.FindAnyObjectByType<PlayerLife>().LevelStartPosition.x), 0.5f, "Select restarts the level.");
        }
        finally { InputSystem.RemoveDevice(pad); }
    }

    // ---------------- platform ----------------

    private class BrokenStore : IPlatformServices
    {
        public string Name => "Broken";
        public bool Initialize() => throw new System.Exception("no store client running");
        public void UnlockAchievement(string id) => throw new System.Exception("boom");
        public bool IsAchievementUnlocked(string id) => false;
        public bool CloudAvailable => false;
        public void CloudUpload(string json) { }
        public void Shutdown() { }
    }

    [Test]
    public void AStoreThatFailsToStartFallsBackToOffline()
    {
        LogAssert.ignoreFailingMessages = true;
        PlatformServices.Use(new BrokenStore());
        Assert.AreEqual("Offline", PlatformServices.Current.Name);
        GameProgress.RecordCompletion(GameProgress.Catalog.levels[0], 5f, 0); // must not throw
        Assert.IsTrue(PlatformServices.Current.IsAchievementUnlocked(Achievements.FirstClear));
    }

    [Test]
    public void AchievementsAreKeptInTheSave()
    {
        var w1 = GameProgress.Catalog.levels.Where(l => l.world == 1).ToList();
        foreach (var l in w1) GameProgress.RecordCompletion(l, 5f, 3);
        GameProgress.Reload();
        var p = PlatformServices.Current;
        Assert.IsTrue(p.IsAchievementUnlocked(Achievements.FirstClear));
        Assert.IsTrue(p.IsAchievementUnlocked(Achievements.World1));
        Assert.IsFalse(p.IsAchievementUnlocked(Achievements.World2));
        CollectionAssert.Contains(GameProgress.Data.achievements, Achievements.World1);
    }
}
