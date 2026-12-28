#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using ProjectTroll.Traps;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTroll.Tools
{
    /// <summary>
    /// Plays a level from a written solution route, one frame at a time, to prove it can be
    /// finished without dying. Used by the level validation tests and the dev-build autoplay.
    ///
    /// Route language (commands separated by ';' or new lines):
    ///   R / L / S         hold right / hold left / stop moving
    ///   J                 full jump (held until the top of the jump)
    ///   j                 short hop;   J0.2 = hold jump for 0.2 s
    ///   @x>12  @x<4       wait until the player's x passes a value (also @y>, @y<)
    ///   @g                wait until landed (standing, and 0.15 s after the last jump press)
    ///   @t0.5             wait 0.5 s
    ///   @safe  @safe1.2   wait until the next timed spikes ahead stay down for 0.8 s (or 1.2 s)
    ///   @px<11  @py<2.8   wait until the nearest moving platform's centre passes a value
    ///   # text            comment
    /// The run succeeds when the level exit is reached, and fails on death or timeout.
    /// </summary>
    public class RouteRunner
    {
        public enum Status { Running, Succeeded, Failed }

        private readonly List<string> steps = new List<string>();
        private readonly PlayerController player;
        private readonly PlayerLife life;
        private readonly Action<Key, bool> setKey;
        private readonly float timeout;
        private int index;
        private float waitUntil = -1f;
        private bool jumpHeld;
        private float jumpReleaseAt;
        private bool jumpUntilApex;
        private float jumpStart = -10f;
        private bool exitReached;
        private float startTime;
        private readonly List<string> trace = new List<string>();

        public Status State { get; private set; } = Status.Running;
        public string Message { get; private set; } = "";
        public int StepIndex => index;

        public RouteRunner(string route, PlayerController player, Action<Key, bool> setKey, float timeout = 90f)
        {
            this.player = player;
            life = player.GetComponent<PlayerLife>();
            this.setKey = setKey;
            this.timeout = timeout;
            foreach (var line in (route ?? "").Replace("\r", "").Split('\n'))
            {
                string code = line;
                int hash = code.IndexOf('#');
                if (hash >= 0) code = code.Substring(0, hash);
                foreach (var part in code.Split(';'))
                {
                    string s = part.Trim();
                    if (s.Length > 0) steps.Add(s);
                }
            }
            LevelExit.Reached += OnExit;
            startTime = Time.time;
        }

        private void OnExit(LevelExit _) => exitReached = true;

        private float X => player.transform.position.x;
        private float Y => player.transform.position.y;

        /// <summary>Advance by one frame. Call every frame until State is not Running.</summary>
        public Status Tick()
        {
            if (State != Status.Running) return State;
            if (exitReached) return Finish(Status.Succeeded, $"exit reached in {Time.time - startTime:F2}s");
            if (life.IsDead) return Finish(Status.Failed, $"died (by {life.LastDeathCause}) at ({X:F2}, {Y:F2}) during step {index + 1} '{Current}'");
            if (Time.time - startTime > timeout) return Finish(Status.Failed, $"timed out at ({X:F2}, {Y:F2}) on step {index + 1} '{Current}'");

            UpdateJump();
            int guard = 0;
            while (index < steps.Count && guard++ < 64)
            {
                if (!Execute(steps[index])) break; // waiting
                var plat = NearestPlatform();
                string platInfo = plat != null ? $"[p {plat.name.Split(' ')[0]} {plat.position.x:F2},{plat.position.y:F2} t{Time.time:F2}]" : "";
                trace.Add($"{steps[index]}@({X:F2},{Y:F2}){(player.IsGrounded ? "g" : "a")}{platInfo}");
                if (trace.Count > 8) trace.RemoveAt(0);
                index++;
            }
            return State;
        }

        private string Current => index < steps.Count ? steps[index] : "(end of route)";

        private void UpdateJump()
        {
            if (!jumpHeld) return;
            bool release = jumpUntilApex
                ? Time.time - jumpStart > 0.08f && (player.Velocity.y <= 0.5f || Time.time - jumpStart > 0.7f)
                : Time.time >= jumpReleaseAt;
            if (release)
            {
                setKey(Key.Space, false);
                jumpHeld = false;
            }
        }

        /// <summary>Runs one step; returns false while it is still waiting.</summary>
        private bool Execute(string s)
        {
            switch (s[0])
            {
                case 'R': setKey(Key.A, false); setKey(Key.D, true); return true;
                case 'L': setKey(Key.D, false); setKey(Key.A, true); return true;
                case 'S': setKey(Key.D, false); setKey(Key.A, false); return true;
                case 'J':
                case 'j':
                    if (jumpHeld) return false; // previous jump still held
                    setKey(Key.Space, true);
                    jumpHeld = true;
                    jumpStart = Time.time;
                    jumpUntilApex = s == "J";
                    jumpReleaseAt = Time.time + (s.Length > 1 ? Num(s.Substring(1)) : 0.08f);
                    return true;
                case '@':
                    return Wait(s.Substring(1));
                default:
                    Finish(Status.Failed, $"unknown route step '{s}'");
                    return false;
            }
        }

        private bool Wait(string c)
        {
            if (c == "g") return player.IsGrounded && Time.time - jumpStart > 0.15f;
            if (c.StartsWith("arrow"))
            {
                // wait until an arrow in flight is this close (to the right): then jump it
                float near = c.Length > 5 ? Num(c.Substring(5)) : 3f;
                foreach (var a in UnityEngine.Object.FindObjectsByType<Arrow>())
                    if (a.IsFlying && a.transform.position.x > X && a.transform.position.x - X < near) return true;
                return false;
            }
            if (c == "landed")
            {
                // wait until the nearest aimed crusher ahead has come down
                FallingCeiling best = null;
                float bestDx = float.MaxValue;
                foreach (var f in UnityEngine.Object.FindObjectsByType<FallingCeiling>())
                {
                    float dx = f.StartPosition.x - X;
                    if (f.AimsAtPlayer && dx > -0.5f && dx < bestDx) { best = f; bestDx = dx; }
                }
                return best == null || (best.HasLanded && best.transform.position.y < best.StartPosition.y - 1f);
            }
            if (c.StartsWith("safe"))
            {
                float need = c.Length > 4 ? Num(c.Substring(4)) : 0.8f;
                var spikes = NextTimedSpikes();
                return spikes == null || spikes.SafeTimeRemaining >= need;
            }
            if (c.Length > 3 && c[0] == 'p' && (c[1] == 'x' || c[1] == 'y'))
            {
                var p = NearestPlatform();
                if (p == null) { Finish(Status.Failed, "no moving platform for @" + c); return false; }
                float v = c[1] == 'x' ? p.position.x : p.position.y;
                float target = Num(c.Substring(3));
                return c[2] == '>' ? v > target : v < target;
            }
            if (c[0] == 't')
            {
                if (waitUntil < 0f) waitUntil = Time.time + Num(c.Substring(1));
                if (Time.time < waitUntil) return false;
                waitUntil = -1f;
                return true;
            }
            if (c.Length > 2 && (c[0] == 'x' || c[0] == 'y'))
            {
                float v = c[0] == 'x' ? X : Y;
                float target = Num(c.Substring(2));
                return c[1] == '>' ? v > target : v < target;
            }
            Finish(Status.Failed, $"unknown wait '@{c}'");
            return false;
        }

        private TimedSpikes NextTimedSpikes()
        {
            TimedSpikes best = null;
            float bestDx = float.MaxValue;
            foreach (var t in UnityEngine.Object.FindObjectsByType<TimedSpikes>())
            {
                float dx = t.transform.position.x - X;
                if (dx > -0.3f && dx < bestDx) { best = t; bestDx = dx; }
            }
            return best;
        }

        private Transform NearestPlatform()
        {
            Transform best = null;
            float bestD = float.MaxValue;
            foreach (var m in UnityEngine.Object.FindObjectsByType<MovingPlatform>())
            {
                float d = ((Vector2)m.transform.position - (Vector2)player.transform.position).sqrMagnitude;
                if (d < bestD) { best = m.transform; bestD = d; }
            }
            return best;
        }

        private static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        private Status Finish(Status status, string message)
        {
            State = status;
            Message = status == Status.Failed ? $"{message} | recent steps: {string.Join(" ", trace)}" : message;
            setKey(Key.D, false);
            setKey(Key.A, false);
            setKey(Key.Space, false);
            LevelExit.Reached -= OnExit;
            return status;
        }

        /// <summary>Stop listening for the exit (call if abandoning a run early).</summary>
        public void Dispose() => LevelExit.Reached -= OnExit;
    }
}
#endif
