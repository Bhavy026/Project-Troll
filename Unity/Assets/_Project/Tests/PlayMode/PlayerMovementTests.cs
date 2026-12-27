using System.Collections;
using NUnit.Framework;
using System.Linq;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// PlayMode tests against the Bootstrap test course.
/// Course: ground A [-12..4], gap [4..7], ground B [7..20] (tops at -3.5),
/// step up [20..30] (top -1.5), exit at x=28, spawn at (-10, -3).
/// </summary>
public class PlayerMovementTests : InputTestFixture
{
    private const string BootstrapScene = "Bootstrap";
    private const float GroundRestY = -2.8125f; // player centre on ground A/B (collider 1.375 tall, ground top -3.5)
    private Keyboard keyboard;
    private PlayerController player;
    private PlayerLife life;
    private Rigidbody2D body;

    // Runs after UnitySetUp, so the fixture is ready before the keyboard device is created.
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
    public IEnumerator LoadBootstrap()
    {
        yield return SceneManager.LoadSceneAsync(BootstrapScene);
        yield return new WaitForSeconds(0.5f); // settle on the ground
        player = Object.FindAnyObjectByType<PlayerController>();
        Assert.IsNotNull(player, "No PlayerController in the Bootstrap scene.");
        life = player.GetComponent<PlayerLife>();
        body = player.GetComponent<Rigidbody2D>();
    }

    // ---------- helpers ----------

    private float X => player.transform.position.x;
    private float Y => player.transform.position.y;

    private IEnumerator HoldFor(float seconds, ButtonControl key)
    {
        Press(key);
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
        Release(key);
        yield return null;
    }

    private IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
    {
        float end = Time.time + timeout;
        while (!condition() && Time.time < end) yield return null;
    }

    private void Teleport(Vector2 position)
    {
        player.ResetMotion();
        body.position = position;
        player.transform.position = position;
    }

    /// <summary>Press jump, optionally hold it, and record the peak height reached.</summary>
    private IEnumerator JumpAndMeasure(float holdSeconds, float[] peakOut)
    {
        float startY = Y;
        float peak = startY;
        Press(keyboard.spaceKey);
        float releaseAt = Time.time + holdSeconds;
        bool released = false;
        bool left = false;
        float end = Time.time + 4f;
        while (Time.time < end)
        {
            if (!released && Time.time >= releaseAt) { Release(keyboard.spaceKey); released = true; }
            yield return new WaitForFixedUpdate();
            peak = Mathf.Max(peak, Y);
            if (!player.IsGrounded) left = true;
            if (left && player.IsGrounded && released) break;
        }
        if (!released) Release(keyboard.spaceKey);
        peakOut[0] = peak - startY;
    }

    // ---------- basics ----------

    [UnityTest]
    public IEnumerator SpawnsAtSpawnPointAndStandsOnGround()
    {
        yield return null;
        Assert.IsTrue(player.IsGrounded, "Player should be grounded after settling.");
        Assert.AreEqual(-10f, X, 0.1f, "Player should start at the spawn point.");
        Assert.AreEqual(GroundRestY, Y, 0.1f, "Player should be standing on ground A.");
    }

    [UnityTest]
    public IEnumerator MovesRightWhenDHeld()
    {
        float startX = X;
        yield return HoldFor(0.5f, keyboard.dKey);
        Assert.Greater(X - startX, 2f, $"Moved {X - startX:F2}.");
    }

    [UnityTest]
    public IEnumerator MovesLeftWhenAHeld()
    {
        Teleport(new Vector2(-5f, GroundRestY));
        yield return new WaitForSeconds(0.2f);
        float startX = X;
        yield return HoldFor(0.5f, keyboard.aKey);
        Assert.Less(X - startX, -2f, $"Moved {X - startX:F2}.");
    }

    [UnityTest]
    public IEnumerator StopsQuicklyWhenKeyReleased()
    {
        yield return HoldFor(0.5f, keyboard.dKey);
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(0f, player.Velocity.x, 0.05f, "Player should stop within 0.2 s of releasing.");
    }

    [UnityTest]
    public IEnumerator LeftWallBlocksThePlayer()
    {
        yield return HoldFor(1.5f, keyboard.aKey);
        Assert.Greater(X, -12f, "Player should be stopped by the left wall.");
    }

    // ---------- jumping ----------

    [UnityTest]
    public IEnumerator FullJumpReachesAboutThreeUnits()
    {
        var peak = new float[1];
        yield return JumpAndMeasure(0.6f, peak);
        Assert.That(peak[0], Is.InRange(2.6f, 3.8f), $"Full jump rose {peak[0]:F2} units.");
        Assert.IsTrue(player.IsGrounded, "Player should land again.");
    }

    [UnityTest]
    public IEnumerator TappingJumpGivesALowerJump()
    {
        var full = new float[1];
        yield return JumpAndMeasure(0.6f, full);
        yield return new WaitForSeconds(0.2f);
        var tap = new float[1];
        yield return JumpAndMeasure(0.03f, tap);
        Assert.Less(tap[0], full[0] * 0.75f, $"Tap {tap[0]:F2} should be clearly lower than full {full[0]:F2}.");
        Assert.Greater(tap[0], 0.3f, "A tap should still leave the ground.");
    }

    [UnityTest]
    public IEnumerator CannotJumpAgainInMidAir()
    {
        Press(keyboard.spaceKey);
        yield return null;
        Release(keyboard.spaceKey);
        yield return new WaitForSeconds(0.25f); // rising, well past coyote time
        float vyBefore = player.Velocity.y;
        Press(keyboard.spaceKey);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Release(keyboard.spaceKey);
        Assert.LessOrEqual(player.Velocity.y, vyBefore + 0.01f, "A second mid-air press must not add a jump.");
    }

    [UnityTest]
    public IEnumerator CoyoteTimeAllowsJumpJustAfterLeavingLedge()
    {
        Teleport(new Vector2(2.5f, GroundRestY));
        yield return new WaitForSeconds(0.2f);
        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => !player.IsGrounded, 2f);
        Assert.IsFalse(player.IsGrounded, "Player should have walked off ground A's edge.");
        Assert.LessOrEqual(player.Velocity.y, 0.01f, "Player should be falling, not jumping, when leaving the ledge.");

        Press(keyboard.spaceKey); // within coyote time
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Release(keyboard.spaceKey);
        Assert.Greater(player.Velocity.y, 5f, "Coyote jump should launch the player upwards.");

        // Holding right, the coyote jump should carry the player across the gap.
        yield return WaitUntilOrTimeout(() => player.IsGrounded || life.IsDead, 3f);
        Release(keyboard.dKey);
        Assert.IsFalse(life.IsDead, "Player should clear the gap after a coyote jump.");
        Assert.Greater(X, 7f, "Player should land on ground B.");
    }

    [UnityTest]
    public IEnumerator JumpBufferedJustBeforeLandingStillJumps()
    {
        Teleport(new Vector2(-6f, -1f)); // two units above resting height
        // Press ~1 unit above landing: several physics steps before touching down,
        // but inside the 0.12 s buffer window. Without buffering this press is lost.
        yield return WaitUntilOrTimeout(() => Y < GroundRestY + 1.0f && player.Velocity.y < 0f, 2f);
        Assert.IsFalse(player.IsGrounded, "Precondition: still in the air when pressing jump.");

        Press(keyboard.spaceKey);
        yield return null;
        Release(keyboard.spaceKey);

        // Only measure height after touching down, so the pre-landing fall can't count as a jump.
        bool landed = false;
        float peakAfterLanding = float.NegativeInfinity;
        float end = Time.time + 0.8f;
        while (Time.time < end)
        {
            yield return new WaitForFixedUpdate();
            if (!landed && Y <= GroundRestY + 0.15f) landed = true;
            if (landed) peakAfterLanding = Mathf.Max(peakAfterLanding, Y);
        }
        Assert.IsTrue(landed, "Player should reach the ground.");
        Assert.Greater(peakAfterLanding, GroundRestY + 1f, "A jump pressed just before landing should fire on landing.");
    }

    // ---------- death and respawn ----------

    [UnityTest]
    public IEnumerator FallingIntoGapKillsAndRespawnsAtSpawn()
    {
        Teleport(new Vector2(3f, GroundRestY));
        yield return new WaitForSeconds(0.1f);
        int deathsBefore = life.DeathCount;

        yield return HoldFor(0.4f, keyboard.dKey); // walk into the gap, no jump
        yield return WaitUntilOrTimeout(() => life.DeathCount > deathsBefore, 3f);
        Assert.AreEqual(deathsBefore + 1, life.DeathCount, "Falling into the gap should kill the player once.");

        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        Assert.IsFalse(life.IsDead, "Player should respawn.");
        Assert.AreEqual(-10f, X, 0.1f, "Player should respawn at the spawn point.");
        Assert.AreEqual(Vector2.zero, player.Velocity, "Respawn should clear velocity.");
    }

    [UnityTest]
    public IEnumerator RespawnIsFast()
    {
        float diedAt = 0f, respawnedAt = 0f;
        life.Died += () => diedAt = Time.time;
        life.Respawned += () => respawnedAt = Time.time;
        life.Die();
        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        Assert.Less(respawnedAt - diedAt, 0.6f, "Retry should be quick (under 0.6 s).");
    }

    [UnityTest]
    public IEnumerator ControlsAreIgnoredWhileDead()
    {
        life.Die();
        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(life.IsDead);
        Assert.AreEqual(-10f, X, 0.6f, "Dead player must not move.");
        Release(keyboard.dKey);
    }

    [UnityTest]
    public IEnumerator SolidHazardKillsOnContact()
    {
        var spike = new GameObject("Test Spike");
        spike.transform.position = new Vector3(-7.5f, -3f, 0f);
        spike.AddComponent<BoxCollider2D>();
        spike.AddComponent<Hazard>();
        int deathsBefore = life.DeathCount;

        Press(keyboard.dKey);
        yield return WaitUntilOrTimeout(() => life.DeathCount > deathsBefore, 2f);
        Release(keyboard.dKey);
        Object.Destroy(spike);
        Assert.AreEqual(deathsBefore + 1, life.DeathCount, "Running into a hazard should kill the player.");
    }

    // ---------- camera ----------

    [UnityTest]
    public IEnumerator CameraFollowsPlayerAndStaysInsideLevel()
    {
        var cam = Camera.main;
        float halfW = cam.orthographicSize * cam.aspect;
        Assert.GreaterOrEqual(cam.transform.position.x - halfW, -13.01f, "Camera must not show past the left wall.");

        float camStart = cam.transform.position.x;
        yield return HoldFor(1.2f, keyboard.dKey); // stays on ground A (edge at 4)
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(cam.transform.position.x, camStart + 3f, "Camera should follow the player to the right.");
        float camX = cam.transform.position.x;
        Assert.Less(Mathf.Abs(camX - X), halfW - 1f, "Player should stay on screen.");
    }

    [UnityTest]
    public IEnumerator CameraSnapsBackOnRespawn()
    {
        var cam = Camera.main;
        float camAtSpawn = cam.transform.position.x;
        Teleport(new Vector2(3f, GroundRestY));
        yield return new WaitForSeconds(0.6f);
        life.Die();
        yield return WaitUntilOrTimeout(() => !life.IsDead, 2f);
        yield return null;
        Assert.AreEqual(camAtSpawn, cam.transform.position.x, 0.5f, "Camera should be back at the spawn view.");
    }

    // ---------- presentation (M5) ----------

    [UnityTest]
    public IEnumerator AnimatorShowsIdleRunJumpAndFacing()
    {
        var anim = player.GetComponent<PlayerAnimator>();
        Assert.IsNotNull(anim, "Player needs a PlayerAnimator.");
        yield return new WaitForSeconds(0.1f);
        StringAssert.Contains("idle", anim.CurrentSprite.name);

        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.3f);
        StringAssert.Contains("run", anim.CurrentSprite.name);
        Assert.IsFalse(anim.FacingLeft);
        Release(keyboard.dKey);

        Press(keyboard.aKey);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(anim.FacingLeft, "Should face left when moving left.");
        Release(keyboard.aKey);
        yield return new WaitForSeconds(0.3f);

        Press(keyboard.spaceKey);
        yield return new WaitForSeconds(0.12f);
        StringAssert.Contains("jump", anim.CurrentSprite.name);
        Release(keyboard.spaceKey);
        yield return WaitUntilOrTimeout(() => player.Velocity.y < -1f, 2f);
        yield return null;
        StringAssert.Contains("fall", anim.CurrentSprite.name);
    }

    [UnityTest]
    public IEnumerator DeathSpawnsAParticleBurst()
    {
        life.Die();
        yield return null;
        Assert.Greater(PixelFx.Instance.AliveCount, 10, "Dying should burst into pixels.");
    }

    [UnityTest]
    public IEnumerator BackgroundLayersScrollSlowerThanTheWorld()
    {
        var layers = Object.FindObjectsByType<ParallaxLayer>();
        Assert.AreEqual(4, layers.Length, "Expected sky, clouds, far and mid layers.");
        var mid = layers.First(l => l.name == "Mid").transform;
        var cam = Camera.main.transform;
        float camStart = cam.position.x, midStart = mid.position.x;
        yield return HoldFor(1.2f, keyboard.dKey);
        yield return new WaitForSeconds(0.3f);
        float camMoved = cam.position.x - camStart;
        float midMoved = mid.position.x - midStart;
        Assert.Greater(camMoved, 3f);
        Assert.That(midMoved, Is.GreaterThan(0f).And.LessThan(camMoved), "Mid layer should lag behind the camera (parallax).");
    }

    // ---------- M3 exit criterion ----------

    [UnityTest]
    public IEnumerator TestCourseIsCompletable()
    {
        bool reached = false;
        System.Action<LevelExit> onReached = _ => reached = true;
        LevelExit.Reached += onReached;
        try
        {
            Press(keyboard.dKey);
            // Jump the gap from near the edge of ground A.
            yield return WaitUntilOrTimeout(() => X >= 2.8f, 4f);
            yield return HoldFor(0.35f, keyboard.spaceKey);
            // Jump onto the step from ground B.
            yield return WaitUntilOrTimeout(() => X >= 17.8f && player.IsGrounded, 4f);
            yield return HoldFor(0.35f, keyboard.spaceKey);
            yield return WaitUntilOrTimeout(() => reached || life.IsDead, 4f);
        }
        finally
        {
            Release(keyboard.dKey);
            LevelExit.Reached -= onReached;
        }
        Assert.AreEqual(0, life.DeathCount, "The intended route should not kill the player.");
        Assert.IsTrue(reached, $"Player should reach the exit. Ended at x={X:F2}, y={Y:F2}.");

        // Until world progression exists, finishing a level loads the next scene in the build list.
        yield return WaitUntilOrTimeout(() => SceneManager.GetActiveScene().name == "TrapTestRoom", 3f);
        Assert.AreEqual("TrapTestRoom", SceneManager.GetActiveScene().name, "Reaching the exit should load the next level.");
    }
}
