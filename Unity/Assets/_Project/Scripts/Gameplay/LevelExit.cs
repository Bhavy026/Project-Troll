using System;
using System.Collections;
using ProjectTroll.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Trigger at the end of a level. Raises <see cref="Reached"/>. In real levels the LevelRunner
    /// handles progression; in test scenes without one, the next scene in the build list loads.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        public static event Action<LevelExit> Reached;

        [Tooltip("Seconds before loading the next scene in the build list. Negative = stay.")]
        [SerializeField] private float loadNextSceneAfter = 1f;

        public bool IsReached { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsReached) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;
            IsReached = true;
            Debug.Log($"[LevelExit] Level complete. Deaths: {life.DeathCount}");
            Reached?.Invoke(this);
            if (loadNextSceneAfter >= 0f && Progression.LevelRunner.Current == null) StartCoroutine(LoadNextScene());
        }

        private IEnumerator LoadNextScene()
        {
            yield return new WaitForSeconds(loadNextSceneAfter);
            int count = SceneManager.sceneCountInBuildSettings;
            if (count == 0) yield break;
            int next = (SceneManager.GetActiveScene().buildIndex + 1) % count;
            SceneManager.LoadScene(next);
        }
    }
}
