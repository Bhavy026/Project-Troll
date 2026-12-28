using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Player;
using UnityEngine;
using ProjectTroll.UI;
using UnityEngine.InputSystem;

namespace ProjectTroll.Progression
{
    /// <summary>
    /// One per level scene. Times the run, counts deaths, handles restart (R / gamepad Select),
    /// records completion in the save when the exit is reached, shows the results, then loads
    /// the next level (after the last one: the credits). Starts the world's music and the HUD.
    /// </summary>
    public class LevelRunner : MonoBehaviour
    {
        [SerializeField] private LevelDefinition level;
        [Tooltip("Results screen continues on its own after this many seconds (< 0: wait for a button).")]
        [SerializeField] private float nextLevelDelay = 2.5f;

        public static LevelRunner Current { get; private set; }

        public LevelDefinition Level => level;
        public int Deaths { get; private set; }
        public float ElapsedTime => (completed ? completedAt : Time.time) - startTime;
        public bool IsComplete => completed;

        private PlayerLife life;
        private float startTime;
        private float completedAt;
        private bool completed;
        private PlayerController controller;
        private bool advancing;

        public void Configure(LevelDefinition definition) => level = definition;

        private void OnEnable()
        {
            Current = this;
            LevelExit.Reached += OnExitReached;
        }

        private void OnDisable()
        {
            LevelExit.Reached -= OnExitReached;
            if (life != null) life.Died -= OnDied;
            if (controller != null)
            {
                controller.Jumped -= OnJumped;
                controller.Landed -= OnLanded;
            }
            if (Current == this) Current = null;
        }

        private void Start()
        {
            life = FindAnyObjectByType<PlayerLife>();
            if (life != null) life.Died += OnDied;
            controller = life != null ? life.GetComponent<PlayerController>() : null;
            if (controller != null)
            {
                controller.Jumped += OnJumped;
                controller.Landed += OnLanded;
            }
            startTime = Time.time;
            GameProgress.MarkPlaying(level);
            AudioManager.Ensure();
            GameSettings.Apply(display: false);
            if (level != null) AudioManager.Instance.PlayMusic("world" + Mathf.Clamp(level.world, 1, 3));
            GameUI.Ensure().OnLevelStarted(level);
            Debug.Log($"[LevelRunner] {(level != null ? level.levelId + " " + level.displayName : "(no level)")}");
        }

        private void Update()
        {
            if (completed || GameUI.BlocksGameplayInput) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame))
                Restart();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Developer shortcuts for reviewing levels.
            if (kb != null && kb.rightBracketKey.wasPressedThisFrame) GameProgress.Load(GameProgress.Next(level) ?? level);
            if (kb != null && kb.leftBracketKey.wasPressedThisFrame) GameProgress.Load(GameProgress.Previous(level) ?? level);
#endif
        }

        /// <summary>Back to the level start: checkpoints cleared, traps reset, timer restarted.</summary>
        public void Restart()
        {
            if (life == null) return;
            Checkpoint.ResetAll();
            life.RestartAt(life.LevelStartPosition);
            startTime = Time.time;
        }

        private void OnDied()
        {
            Deaths++;
            GameProgress.RecordDeath(level);
            GameAudio.Play("death");
            if (GameUI.Instance != null) GameUI.Instance.OnDeath(Deaths, life != null ? life.LastDeathCause : "other", GameProgress.Data.totalDeaths);
        }

        private void OnJumped() => GameAudio.PlayVaried("jump", 0.8f);

        private void OnLanded(float impact)
        {
            if (impact > 4f) GameAudio.PlayVaried("land", Mathf.Clamp01(impact / 18f));
        }

        private void OnExitReached(LevelExit exit)
        {
            if (completed) return;
            completed = true;
            completedAt = Time.time;
            var before = level != null ? GameProgress.Data.Find(level.levelId) : null;
            float previousBest = before != null ? before.bestTime : 0f;
            GameProgress.RecordCompletion(level, ElapsedTime, Deaths);
            Debug.Log($"[LevelRunner] Completed {level?.levelId} in {ElapsedTime:F2}s with {Deaths} deaths.");
            GameAudio.Play("exit");
            bool newBest = previousBest > 0f && ElapsedTime < previousBest;
            GameUI.Ensure().ShowResults(level, ElapsedTime, Deaths, newBest, nextLevelDelay, Advance);
        }

        /// <summary>Leave the finished level: the next one, or the credits after the last.</summary>
        public void Advance()
        {
            if (advancing) return;
            advancing = true;
            var next = GameProgress.Next(level);
            if (next != null) GameUI.Ensure().StartLevel(next);
            else GameUI.Ensure().ShowCredits();
        }
    }
}
