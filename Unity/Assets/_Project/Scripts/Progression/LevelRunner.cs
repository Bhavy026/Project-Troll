using System.Collections;
using ProjectTroll.Gameplay;
using ProjectTroll.Levels;
using ProjectTroll.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTroll.Progression
{
    /// <summary>
    /// One per level scene. Times the run, counts deaths, handles restart (R / gamepad Select),
    /// records completion in the save when the exit is reached, then loads the next level.
    /// </summary>
    public class LevelRunner : MonoBehaviour
    {
        [SerializeField] private LevelDefinition level;
        [SerializeField] private float nextLevelDelay = 1.2f;

        public static LevelRunner Current { get; private set; }

        public LevelDefinition Level => level;
        public int Deaths { get; private set; }
        public float ElapsedTime => (completed ? completedAt : Time.time) - startTime;
        public bool IsComplete => completed;

        private PlayerLife life;
        private float startTime;
        private float completedAt;
        private bool completed;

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
            if (Current == this) Current = null;
        }

        private void Start()
        {
            life = FindAnyObjectByType<PlayerLife>();
            if (life != null) life.Died += OnDied;
            startTime = Time.time;
            GameProgress.MarkPlaying(level);
            Debug.Log($"[LevelRunner] {(level != null ? level.levelId + " " + level.displayName : "(no level)")}");
        }

        private void Update()
        {
            if (completed) return;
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
        }

        private void OnExitReached(LevelExit exit)
        {
            if (completed) return;
            completed = true;
            completedAt = Time.time;
            GameProgress.RecordCompletion(level, ElapsedTime, Deaths);
            Debug.Log($"[LevelRunner] Completed {level?.levelId} in {ElapsedTime:F2}s with {Deaths} deaths.");
            if (nextLevelDelay >= 0f) StartCoroutine(LoadNext());
        }

        private IEnumerator LoadNext()
        {
            yield return new WaitForSeconds(nextLevelDelay);
            var next = GameProgress.Next(level);
            if (next == null)
            {
                Debug.Log("[LevelRunner] Final level complete. Returning to the first level until menus exist (M7).");
                next = GameProgress.Catalog.levels[0];
            }
            GameProgress.Load(next);
        }
    }
}
