using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Player;
using ProjectTroll.Progression;
using ProjectTroll.Save;
using ProjectTroll.Traps;
using ProjectTroll.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>World progression, level metadata, checkpoints, restart and timed spikes.</summary>
public class ProgressionTests : InputTestFixture
{
    private Keyboard keyboard;
    private string dir;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
        dir = Path.Combine(Application.temporaryCachePath, "pt_progress_tests");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = Path.Combine(dir, "save.json");
        GameProgress.Reload();
    }

    public override void TearDown()
    {
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        SaveSystem.FilePath = null;
        GameProgress.Reload();
        base.TearDown();
    }

    private static LevelCatalog Catalog => GameProgress.Catalog;

    private static void Teleport(PlayerController p, Vector2 pos)
    {
        p.ResetMotion();
        var body = p.GetComponent<Rigidbody2D>();
        body.position = pos;
        p.transform.position = pos;
    }

    private IEnumerator Load(string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return new WaitForSeconds(0.3f);
    }

    // ---------- metadata ----------

    [Test]
    public void CatalogHas36LevelsInThreeWorldsWithCompleteMetadata()
    {
        Assert.IsNotNull(Catalog, "Resources/LevelCatalog missing: run Build All Levels.");
        Assert.AreEqual(36, Catalog.Count);
        for (int w = 1; w <= 3; w++)
            Assert.AreEqual(12, Catalog.levels.Count(l => l.world == w), $"World {w} should have 12 levels.");
        Assert.AreEqual(36, Catalog.levels.Select(l => l.levelId).Distinct().Count(), "Level IDs must be unique.");
        for (int i = 0; i < Catalog.Count; i++)
        {
            var l = Catalog.levels[i];
            Assert.AreEqual($"W{l.world}-L{i + 1:00}", l.levelId, "Catalog must be in play order.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(l.displayName), l.levelId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(l.solutionRoute), l.levelId);
            Assert.IsNotNull(l.theme, l.levelId);
            Assert.That(l.parTime, Is.GreaterThan(0f), l.levelId);
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded(l.sceneName), $"{l.sceneName} is not in the build.");
        }
    }

    // ---------- unlocking ----------

    [Test]
    public void LevelsUnlockInOrderAndResumeFromTheFirstUnfinished()
    {
        var l1 = Catalog.levels[0]; var l2 = Catalog.levels[1]; var l3 = Catalog.levels[2];
        Assert.IsTrue(GameProgress.IsUnlocked(l1));
        Assert.IsFalse(GameProgress.IsUnlocked(l2));
        Assert.AreEqual(l1, GameProgress.ResumeLevel());

        GameProgress.RecordCompletion(l1, 12.3f, 4);
        Assert.IsTrue(GameProgress.IsUnlocked(l2));
        Assert.IsFalse(GameProgress.IsUnlocked(l3));
        Assert.AreEqual(l2, GameProgress.ResumeLevel());

        GameProgress.RecordCompletion(l1, 15f, 1); // slower, fewer deaths
        var r = GameProgress.Data.Find(l1.levelId);
        Assert.AreEqual(12.3f, r.bestTime, 1e-4f);
        Assert.AreEqual(1, r.fewestDeaths);
        Assert.AreEqual(2, r.completions);

        GameProgress.Reload(); // read back from disk
        Assert.IsTrue(GameProgress.IsCompleted(l1));
        Assert.AreEqual(l2, GameProgress.ResumeLevel());
        Assert.AreEqual(Catalog.levels[12].world, 2);
    }

    // ---------- level runner ----------

    [UnityTest]
    public IEnumerator ReachingTheExitSavesCompletionAndLoadsTheNextLevel()
    {
        yield return Load("W1-L01");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        life.Die();
        yield return new WaitForSeconds(0.6f);
        var exit = Object.FindAnyObjectByType<LevelExit>();
        Teleport(player, exit.transform.position);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(LevelRunner.Current.IsComplete);

        GameProgress.Reload(); // what's on disk
        var r = GameProgress.Data.Find("W1-L01");
        Assert.IsNotNull(r, "Completion should be saved to disk.");
        Assert.IsTrue(r.completed);
        Assert.AreEqual(1, r.deaths);
        Assert.AreEqual(1, r.fewestDeaths);

        yield return new WaitForSeconds(2.8f); // results screen continues on its own
        Assert.AreEqual("W1-L02", SceneManager.GetActiveScene().name);
    }

    // ---------- checkpoints and restart ----------

    [UnityTest]
    public IEnumerator CheckpointBecomesRespawnAndRestartClearsIt()
    {
        yield return Load("W1-L07");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var cp = RealCheckpoint();
        Vector2 start = life.LevelStartPosition;
        Assert.IsFalse(cp.IsActive);

        Teleport(player, cp.RespawnPosition);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(cp.IsActive, "Touching the flag activates it.");

        life.Die();
        yield return new WaitForSeconds(0.6f);
        Assert.Less(Vector2.Distance(player.transform.position, cp.RespawnPosition), 0.3f, "Respawn at the checkpoint.");
        Assert.IsTrue(cp.IsActive, "Dying keeps the checkpoint.");

        Press(keyboard.rKey);
        yield return null;
        Release(keyboard.rKey);
        yield return new WaitForSeconds(0.2f);
        Assert.Less(Vector2.Distance(player.transform.position, start), 0.3f, "R restarts from the level start.");
        Assert.IsFalse(cp.IsActive, "Restart clears checkpoints.");
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Restarting is not a death.");
    }

    private static Checkpoint RealCheckpoint() =>
        Object.FindObjectsByType<Checkpoint>().First(c => !c.IsFake);

    [UnityTest]
    public IEnumerator FakeCheckpointRaisesItsFlagButSavesNothing()
    {
        yield return Load("W1-L07");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var fake = Object.FindObjectsByType<Checkpoint>().First(c => c.IsFake);
        var floor = fake.GetComponent<TrapTrigger>().Traps[0];
        Vector2 start = life.LevelStartPosition;

        Teleport(player, fake.RespawnPosition);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(fake.IsActive, "The bait flag looks like a real one.");
        Assert.AreNotEqual(TrapState.Dormant, floor.State, "Touching the bait springs its trap.");

        life.Die();
        yield return new WaitForSeconds(0.6f);
        Assert.Less(Vector2.Distance(player.transform.position, start), 0.3f, "A fake flag is not a respawn point.");
        Assert.IsFalse(fake.IsActive, "The bait flag lowers again after a death.");
        Assert.AreEqual(TrapState.Dormant, floor.State, "Its trap resets.");
    }

    [UnityTest]
    public IEnumerator SensesTricksBehaveAsDesigned()
    {
        yield return Load("W1-L05");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();

        // Waiting under the plain ceiling next to the fake crusher drops the ceiling.
        var wait = Object.FindObjectsByType<TrapTrigger>().First(t => t.DwellTime > 0f);
        var hidden = (FallingCeiling)wait.Traps[0];
        Teleport(player, new Vector2(wait.transform.position.x, 3.7f));
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(TrapState.Dormant, hidden.State, "Passing through quickly is safe.");
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Standing still under it is fatal.");

        // The hanging crusher stays put while you stand back, and drops on you when you're under it.
        yield return new WaitUntil(() => !life.IsDead);
        yield return new WaitForSeconds(0.2f);
        var hanging = Object.FindObjectsByType<FallingCeiling>().First(f => f.AimsAtPlayer);
        Vector2 at = hanging.StartPosition;
        Teleport(player, new Vector2(at.x - 2.6f, 3.7f));
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(TrapState.Dormant, hanging.State, "Standing back, it waits.");
        Teleport(player, new Vector2(at.x, 3.7f));
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(2, LevelRunner.Current.Deaths, "Under it, it drops on you.");
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(TrapState.Dormant, hanging.State, "Back up after the respawn.");
        Assert.Less(Vector2.Distance(at, hanging.transform.position), 0.01f);

        // The invisible block appears when bumped from below.
        var block = Object.FindAnyObjectByType<HiddenBlock>();
        Assert.IsFalse(block.Revealed);
        Teleport(player, (Vector2)block.transform.position + Vector2.down * 1.5f);
        yield return new WaitForSeconds(0.05f);
        player.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(0f, 12f);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(block.Revealed, "Bumping it reveals it.");
        life.Die();
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(block.Revealed, "Hidden again after a death.");
    }

    [UnityTest]
    public IEnumerator DecoySpikesSinkAndStayHarmless()
    {
        yield return Load("W1-L02");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var decoy = Object.FindAnyObjectByType<RetractingSpikes>();
        Assert.IsFalse(decoy.IsDown);
        Teleport(player, new Vector2(decoy.transform.position.x - 3f, 3.7f));
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(decoy.IsDown, "Spikes sink as the player comes near.");
        Teleport(player, new Vector2(decoy.transform.position.x, 3.7f));
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(0, LevelRunner.Current.Deaths, "Walking over sunken decoys is safe.");
    }

    // ---------- things that come for you ----------

    [UnityTest]
    public IEnumerator SkyDropAimsAheadOfARunningPlayerAndMissesOneWhoStops()
    {
        yield return Load("W1-L10");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var body = player.GetComponent<Rigidbody2D>();
        var drop = Object.FindAnyObjectByType<SkyDrop>();
        Teleport(player, new Vector2(drop.transform.position.x - 6f, 3.7f)); // before its trigger
        yield return new WaitForSeconds(0.3f);

        body.linearVelocity = new Vector2(7f, 0f);
        drop.Fire(life);
        float expected = player.transform.position.x + 7f * drop.LastDropTime;
        Assert.AreEqual(expected, drop.TargetX, 0.3f, "Aims where a running player will be.");
        player.ResetMotion();
        body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(1.6f);
        Assert.IsFalse(drop.IsFalling, "Landed.");
        Assert.AreEqual(0, LevelRunner.Current.Deaths, "Stopping dodges it.");

        // Standing still under a fresh one is fatal.
        drop.ResetTrap();
        yield return new WaitForSeconds(0.1f);
        drop.Fire(life);
        yield return new WaitForSeconds(1.6f);
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "A boulder aimed at a standing player hits.");
    }

    [UnityTest]
    public IEnumerator HeadHeightArrowMissesAGroundedPlayerButHitsAJumper()
    {
        yield return Load("W1-L08");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var arrow = Object.FindObjectsByType<Arrow>().First(a => a.transform.position.y > 4.2f);
        Vector2 stand = new Vector2(arrow.transform.position.x, 3.7f);
        Teleport(player, stand);
        yield return new WaitForSeconds(0.3f);
        arrow.Fire(life);
        yield return new WaitForSeconds(0.2f);
        Assert.IsFalse(arrow.IsFlying, "Warning first.");
        yield return new WaitForSeconds(1.8f);
        Assert.AreEqual(0, LevelRunner.Current.Deaths, "Passes over a player on the ground.");

        arrow.ResetTrap();
        Teleport(player, stand);
        yield return new WaitForSeconds(0.2f);
        arrow.Fire(life);
        float t = 0f;
        while (t < 2f && LevelRunner.Current.Deaths == 0)
        {
            Teleport(player, stand + Vector2.up * 0.9f); // held in the air as if mid-jump
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
        }
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Hits a player in the air.");
    }

    [UnityTest]
    public IEnumerator LowArrowHitsAPlayerOnTheGroundAndMissesAJumper()
    {
        yield return Load("W1-L01");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var arrow = Object.FindObjectsByType<Arrow>().First(a => a.transform.position.y < 4.2f);
        Vector2 stand = new Vector2(arrow.transform.position.x, 3.7f);
        Teleport(player, stand);
        yield return new WaitForSeconds(0.3f);
        arrow.Fire(life);
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Hits a player who stays on the ground.");
        Assert.AreEqual(DeathCause.Arrow, life.LastDeathCause);
        Assert.IsNotEmpty(GameUI.Instance.DeathTauntText, "A line about the death is shown.");

        yield return new WaitForSeconds(0.8f);
        arrow.ResetTrap();
        Teleport(player, stand);
        yield return new WaitForSeconds(0.2f);
        arrow.Fire(life);
        float t = 0f;
        while (t < 2f)
        {
            Teleport(player, stand + Vector2.up * 1.6f); // held in the air as if mid-jump
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
        }
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Passes under a jumping player.");
    }

    [Test]
    public void DeathLinesFollowTheCauseStreaksAndMilestones()
    {
        DeathQuotes.ResetForTests();
        Assert.AreEqual("FIRST OF MANY.", DeathQuotes.Pick(DeathCause.Spikes, 1, 1));
        string a = DeathQuotes.Pick(DeathCause.Lava, 2, 2);
        StringAssert.Contains(" ", a);
        string b = DeathQuotes.Pick(DeathCause.Lava, 3, 3);
        Assert.AreNotEqual(a, b, "Never the same line twice in a row.");
        string streak = DeathQuotes.Pick(DeathCause.Lava, 4, 4); // third lava death in a row
        Assert.IsTrue(streak.Contains("SAME") || streak.Contains("ELSE") || streak.Contains("CHANGE") || streak.Contains("LOVE") || streak.Contains("INSANITY"), streak);
        Assert.AreEqual("100 DEATHS! A WHOLE CENTURY.", DeathQuotes.Pick(DeathCause.Arrow, 5, 100));
        Assert.AreEqual("10 HERE. IT'S EASY. (IT'S NOT.)", DeathQuotes.Pick(DeathCause.Arrow, 10, 101));
        DeathQuotes.ResetForTests();
    }

    [UnityTest]
    public IEnumerator ChaserCatchesAPlayerWhoStopsAndGoesHomeAfterwards()
    {
        yield return Load("W1-L11");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var chaser = Object.FindAnyObjectByType<Chaser>();
        Vector3 home = chaser.transform.position;
        Assert.IsFalse(chaser.IsChasing, "Asleep until you walk past.");

        Teleport(player, new Vector2(home.x + 2f, 3.7f)); // inside the wake trigger, just past the statue
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(chaser.IsChasing, "Wakes when you walk past.");
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(1, LevelRunner.Current.Deaths, "Catches a player who stands still.");
        yield return new WaitForSeconds(0.2f);
        Assert.IsFalse(chaser.IsChasing);
        Assert.Less(Vector3.Distance(home, chaser.transform.position), 0.01f, "Back on its pedestal after a death.");
        Assert.Less(chaser.MaxSpeed, 7f, "Slower than the player's run speed, so running escapes.");
    }

    [UnityTest]
    public IEnumerator TrapsBeforeACheckpointResetWhenRespawningThere()
    {
        yield return Load("W1-L07");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var spikes = Object.FindAnyObjectByType<HiddenSpikes>();
        var cp = RealCheckpoint();
        Teleport(player, cp.RespawnPosition);
        yield return new WaitForSeconds(0.2f);
        spikes.Fire(life);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(spikes.SpikesOut);
        life.Die();
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(spikes.SpikesOut, "Traps reset on respawn, even at a checkpoint.");
    }

    // ---------- timed spikes ----------

    [UnityTest]
    public IEnumerator TimedSpikesCycleAndOnlyHurtWhileUp()
    {
        yield return Load("W2-L14");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var life = player.GetComponent<PlayerLife>();
        var spikes = Object.FindObjectsByType<TimedSpikes>().OrderBy(t => t.transform.position.x).First();
        bool sawUp = false, sawDown = false;
        float end = Time.time + 3f;
        while (Time.time < end) { sawUp |= spikes.IsUp; sawDown |= !spikes.IsUp; yield return null; }
        Assert.IsTrue(sawUp && sawDown, "Spikes should rise and sink within one cycle.");

        while (!(spikes.SafeTimeRemaining > 1f)) yield return null;
        Teleport(player, new Vector2(spikes.transform.position.x, 3.72f));
        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(life.IsDead, "Standing on sunk spikes is safe.");
        while (!spikes.IsUp) yield return null;
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(life.IsDead || life.DeathCount > 0, "Rising spikes kill.");
    }
}
