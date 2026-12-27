using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using ProjectTroll.Traps;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests for the trap framework against the Trap Test Room.
/// Layout: spawn x=-10 | spikes x=-1..1 (trigger -2.2..-1.6) | disappearing floor x=10..13 |
/// falling ceiling x=22..24 (trigger 19..19.5) | moving platform x=32..34 → 40..42 |
/// fake exit x=50 (trigger 46.5..47) flees to x=58.5 on the ledge x=55..62 (top -1.5).
/// </summary>
public class TrapTests : InputTestFixture
{
    private const float GroundRestY = -2.8125f; // collider 1.375 tall, ground top -3.5
    private Keyboard keyboard;
    private PlayerController player;
    private PlayerLife life;
    private Rigidbody2D body;
    private HiddenSpikes spikes;
    private DisappearingFloor floor;
    private FallingCeiling ceiling;
    private MovingPlatform platform;
    private FakeExit fakeExit;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
    }

    public override void TearDown()
    {
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        base.TearDown();
    }

    [UnitySetUp]
    public IEnumerator LoadRoom()
    {
        yield return SceneManager.LoadSceneAsync("TrapTestRoom");
        yield return new WaitForSeconds(0.4f);
        player = Object.FindAnyObjectByType<PlayerController>();
        life = player.GetComponent<PlayerLife>();
        body = player.GetComponent<Rigidbody2D>();
        spikes = Object.FindAnyObjectByType<HiddenSpikes>();
        floor = Object.FindAnyObjectByType<DisappearingFloor>();
        ceiling = Object.FindAnyObjectByType<FallingCeiling>();
        platform = Object.FindAnyObjectByType<MovingPlatform>();
        fakeExit = Object.FindAnyObjectByType<FakeExit>();
    }

    // ---------- helpers ----------

    private float X => player.transform.position.x;
    private float Y => player.transform.position.y;

    private void Teleport(Vector2 p)
    {
        player.ResetMotion();
        body.position = p;
        player.transform.position = p;
    }

    private IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
    {
        float end = Time.time + timeout;
        while (!condition() && Time.time < end) yield return null;
    }

    private IEnumerator Tap(ButtonControl key, float seconds)
    {
        Press(key);
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
        Release(key);
    }

    private IEnumerator DieAndRespawn()
    {
        life.Die();
        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        yield return new WaitForFixedUpdate();
    }

    // ---------- framework ----------

    [UnityTest]
    public IEnumerator RoomHasAllFiveTrapsAndAllStartDormant()
    {
        yield return null;
        var traps = Object.FindObjectsByType<Trap>();
        Assert.AreEqual(5, traps.Length, "Expected the five M4 traps in the room.");
        Assert.IsTrue(traps.All(t => t.State == TrapState.Dormant), "All traps should start Dormant.");
        Assert.IsTrue(floor.IsSolid);
        Assert.IsFalse(spikes.SpikesOut);
    }

    [UnityTest]
    public IEnumerator LifecycleRunsTriggeredThenActiveAndResets()
    {
        Assert.IsTrue(floor.Fire());
        Assert.AreEqual(TrapState.Triggered, floor.State, "Should wait in Triggered during the warning delay.");
        Assert.IsTrue(floor.IsSolid, "Floor stays solid during the warning.");
        Assert.IsFalse(floor.Fire(), "Firing again while not Dormant must be ignored.");

        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(TrapState.Active, floor.State);
        Assert.IsFalse(floor.IsSolid);

        floor.ResetTrap();
        Assert.AreEqual(TrapState.Dormant, floor.State);
        Assert.IsTrue(floor.IsSolid);
    }

    [UnityTest]
    public IEnumerator TimedTrapCoolsDownAndRearms()
    {
        var go = new GameObject("Test Floor");
        go.transform.position = new Vector3(0f, 20f, 0f); // out of the way
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<BoxCollider2D>();
        var trap = go.AddComponent<DisappearingFloor>();
        trap.ConfigureLifecycle(delay: 0f, duration: 0.2f, cooldownTime: 0.1f, rearmAfter: true);

        Assert.IsTrue(trap.Fire());
        Assert.AreEqual(TrapState.Active, trap.State, "No delay: active immediately.");
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(TrapState.Cooldown, trap.State);
        Assert.IsTrue(trap.IsSolid, "Floor comes back when the active time ends.");
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(TrapState.Dormant, trap.State, "Re-arms after cooldown.");
        Object.Destroy(go);
    }

    [UnityTest]
    public IEnumerator NonRearmingTrapEndsSpent()
    {
        var go = new GameObject("Test Floor");
        go.transform.position = new Vector3(0f, 20f, 0f);
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<BoxCollider2D>();
        var trap = go.AddComponent<DisappearingFloor>();
        trap.ConfigureLifecycle(0f, 0.1f, 0.05f, rearmAfter: false);
        trap.Fire();
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(TrapState.Spent, trap.State);
        Assert.IsFalse(trap.Fire(), "A spent trap cannot fire again until reset.");
        Object.Destroy(go);
    }

    [UnityTest]
    public IEnumerator TriggerFiresOncePerAttemptAndRearmsOnRespawn()
    {
        var trigger = Object.FindObjectsByType<TrapTrigger>()
            .First(t => t.Traps.Contains(spikes));
        Teleport(new Vector2(-4f, GroundRestY));
        yield return new WaitForSeconds(0.1f);
        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => trigger.HasFired, 2f);
        Release(keyboard.dKey);
        Assert.IsTrue(trigger.HasFired);
        yield return DieAndRespawn();
        Assert.IsFalse(trigger.HasFired, "Trigger should re-arm when the level resets.");
    }

    // ---------- T01 hidden spikes ----------

    [UnityTest]
    public IEnumerator HiddenSpikesKillPlayerWhoWalksIn()
    {
        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => life.DeathCount > 0, 4f);
        Release(keyboard.dKey);
        Assert.AreEqual(1, life.DeathCount, "Walking into the spikes should kill the player.");
        Assert.Less(X, 1.5f, "The player should die at the spikes, not past them.");
    }

    [UnityTest]
    public IEnumerator HiddenSpikesCanBeJumped()
    {
        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => X >= -3.3f, 3f);
        yield return Tap(keyboard.spaceKey, 0.35f);
        yield return WaitUntilOrTimeout(() => X > 3f || life.IsDead, 3f);
        Release(keyboard.dKey);
        Assert.AreEqual(0, life.DeathCount, "A running jump should clear the spikes.");
        Assert.IsTrue(spikes.SpikesOut, "The spikes should have popped up behind the player.");
    }

    // ---------- T02 disappearing floor ----------

    [UnityTest]
    public IEnumerator DisappearingFloorDropsPlayerStandingOnIt()
    {
        Teleport(new Vector2(11.5f, GroundRestY));
        yield return WaitUntilOrTimeout(() => floor.State == TrapState.Active, 1f);
        Assert.AreEqual(TrapState.Active, floor.State, "Standing on the floor should make it vanish.");
        yield return WaitUntilOrTimeout(() => life.DeathCount > 0, 3f);
        Assert.AreEqual(1, life.DeathCount, "The player should fall to their death.");
        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        Assert.IsTrue(floor.IsSolid, "The floor should be back after respawn.");
    }

    [UnityTest]
    public IEnumerator DisappearingFloorIgnoresBumpsFromBelow()
    {
        Teleport(new Vector2(11.5f, -6f)); // under the floor, falling away
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(TrapState.Dormant, floor.State);
    }

    // ---------- T03 falling ceiling ----------

    [UnityTest]
    public IEnumerator FallingCeilingCrushesPlayerUnderneath()
    {
        Teleport(new Vector2(23f, GroundRestY));
        yield return new WaitForSeconds(0.1f);
        ceiling.Fire();
        yield return WaitUntilOrTimeout(() => life.DeathCount > 0, 2f);
        Assert.AreEqual(1, life.DeathCount);
        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        Assert.AreEqual(TrapState.Dormant, ceiling.State);
        Assert.AreEqual(ceiling.StartPosition.y, ceiling.transform.position.y, 0.01f, "Block returns to the ceiling on respawn.");
    }

    [UnityTest]
    public IEnumerator FallingCeilingLandsAndBecomesSolidGround()
    {
        ceiling.Fire();
        yield return WaitUntilOrTimeout(() => ceiling.HasLanded, 2f);
        Assert.IsTrue(ceiling.HasLanded);
        var box = ceiling.GetComponent<BoxCollider2D>();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(-3.5f, box.bounds.min.y, 0.05f, "Block should rest on the ground.");
        Assert.IsFalse(box.isTrigger, "Landed block should be solid.");

        Teleport(new Vector2(23f, -1.5f)); // drop onto it
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(player.IsGrounded && !life.IsDead, "Player should be able to stand on the landed block.");
        Assert.AreEqual(-2.5f + 0.6875f, Y, 0.1f); // block top -2.5 + half the player height
    }

    [UnityTest]
    public IEnumerator RunningIntoCeilingTriggerAtFullSpeedGetsYouCrushed()
    {
        Teleport(new Vector2(14f, GroundRestY));
        yield return new WaitForSeconds(0.1f);
        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => life.DeathCount > 0 || X > 26f, 3f);
        Release(keyboard.dKey);
        Assert.AreEqual(1, life.DeathCount, "Running straight through should get the player crushed (the troll).");
    }

    // ---------- T04 moving platform ----------

    [UnityTest]
    public IEnumerator MovingPlatformCarriesPlayerAcrossThePit()
    {
        Teleport(new Vector2(33f, GroundRestY));
        yield return WaitUntilOrTimeout(() => platform.IsMoving, 1f);
        Assert.IsTrue(platform.IsMoving, "Stepping on the platform should start it.");
        yield return WaitUntilOrTimeout(() => platform.Progress >= 1f, 5f);
        yield return new WaitForSeconds(0.1f);
        Assert.AreEqual(1f, platform.Progress, 0.001f);
        Assert.IsFalse(life.IsDead, "Rider should survive the trip.");
        Assert.Greater(X, 40f, "The platform should carry the player to the far side.");
        Assert.IsTrue(player.IsGrounded);
    }

    [UnityTest]
    public IEnumerator MovingPlatformReturnsToStartOnReset()
    {
        platform.Fire();
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(platform.transform.position.x, platform.StartPosition.x + 0.5f);
        yield return DieAndRespawn();
        Assert.AreEqual(platform.StartPosition.x, platform.transform.position.x, 0.01f);
        Assert.IsFalse(platform.IsMoving);
    }

    // ---------- T05 fake exit ----------

    [UnityTest]
    public IEnumerator FakeExitRunsAwayWhenApproachedWithoutHurting()
    {
        bool reached = false;
        System.Action<LevelExit> onReached = _ => reached = true;
        LevelExit.Reached += onReached;
        try
        {
            Teleport(new Vector2(44f, GroundRestY));
            yield return new WaitForSeconds(0.1f);
            Press(keyboard.dKey);
            yield return WaitUntilOrTimeout(() => X >= 51f || life.IsDead, 3f);
            Release(keyboard.dKey);
            yield return WaitUntilOrTimeout(() => fakeExit.HasRelocated, 1f);
        }
        finally { LevelExit.Reached -= onReached; }

        Assert.IsTrue(fakeExit.HasRelocated, "The exit should flee when approached.");
        Assert.AreEqual(58.5f, fakeExit.transform.position.x, 0.05f);
        Assert.IsFalse(reached, "The player must not complete the level at the original spot.");
        Assert.AreEqual(0, life.DeathCount, "The fake exit does no damage.");
    }

    // ---------- reset on respawn ----------

    [UnityTest]
    public IEnumerator EveryTrapResetsWhenThePlayerRespawns()
    {
        spikes.Fire();
        floor.Fire();
        ceiling.Fire();
        platform.Fire();
        fakeExit.Fire();
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(spikes.SpikesOut && !floor.IsSolid && ceiling.HasLanded && fakeExit.HasRelocated);

        yield return DieAndRespawn();

        var traps = Object.FindObjectsByType<Trap>();
        Assert.IsTrue(traps.All(t => t.State == TrapState.Dormant), "All traps back to Dormant.");
        Assert.IsFalse(spikes.SpikesOut);
        Assert.IsTrue(floor.IsSolid);
        Assert.AreEqual(ceiling.StartPosition.y, ceiling.transform.position.y, 0.01f);
        Assert.AreEqual(platform.StartPosition.x, platform.transform.position.x, 0.01f);
        Assert.AreEqual(fakeExit.AuthoredPosition.x, fakeExit.transform.position.x, 0.01f);
    }

    [UnityTest]
    public IEnumerator SameMistakeKillsTheSameWayEveryAttempt()
    {
        // Deterministic retries: walking into the spikes three times dies at the same spot.
        var deathXs = new float[3];
        for (int i = 0; i < 3; i++)
        {
            float lastX = X;
            Press(keyboard.dKey);
            float end = Time.time + 4f;
            int before = life.DeathCount;
            while (life.DeathCount == before && Time.time < end) { lastX = X; yield return null; }
            Release(keyboard.dKey);
            deathXs[i] = lastX;
            yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
            yield return new WaitForSeconds(0.2f);
        }
        Assert.AreEqual(3, life.DeathCount);
        Assert.AreEqual(deathXs[0], deathXs[1], 0.3f);
        Assert.AreEqual(deathXs[0], deathXs[2], 0.3f);
    }

    // ---------- M4 exit: the room can be beaten with knowledge of the traps ----------

    [UnityTest]
    public IEnumerator TrapRoomIsCompletableOnceYouKnowTheTraps()
    {
        bool reached = false;
        System.Action<LevelExit> onReached = _ => reached = true;
        LevelExit.Reached += onReached;
        try
        {
            Press(keyboard.dKey);
            // T01: jump the spikes.
            yield return WaitUntilOrTimeout(() => X >= -3.3f, 3f);
            yield return Tap(keyboard.spaceKey, 0.35f);
            // T02: jump over the disappearing floor.
            yield return WaitUntilOrTimeout(() => X >= 8.3f && player.IsGrounded, 3f);
            yield return Tap(keyboard.spaceKey, 0.35f);
            // T03: step into the trigger, back off, let the block land, then hop over it.
            yield return WaitUntilOrTimeout(() => X >= 19.1f, 3f);
            Release(keyboard.dKey);
            yield return Tap(keyboard.aKey, 0.3f);
            yield return WaitUntilOrTimeout(() => ceiling.HasLanded, 2f);
            Press(keyboard.dKey);
            yield return WaitUntilOrTimeout(() => X >= 20f && player.IsGrounded, 2f);
            yield return Tap(keyboard.spaceKey, 0.35f);
            // T04: ride the platform.
            yield return WaitUntilOrTimeout(() => X >= 32.6f && player.IsGrounded, 3f);
            Release(keyboard.dKey);
            yield return WaitUntilOrTimeout(() => platform.Progress >= 1f, 5f);
            Press(keyboard.dKey);
            // T05: the exit runs onto the ledge; follow it up.
            yield return WaitUntilOrTimeout(() => X >= 53f && player.IsGrounded, 3f);
            yield return Tap(keyboard.spaceKey, 0.35f);
            yield return WaitUntilOrTimeout(() => reached || life.IsDead, 3f);
        }
        finally
        {
            Release(keyboard.dKey);
            LevelExit.Reached -= onReached;
        }
        Assert.AreEqual(0, life.DeathCount, $"The intended route should be deathless. Ended at x={X:F2}, y={Y:F2}.");
        Assert.IsTrue(reached, $"Player should reach the relocated exit. Ended at x={X:F2}, y={Y:F2}.");
    }
}
