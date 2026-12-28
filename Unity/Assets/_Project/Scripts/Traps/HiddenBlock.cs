using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// An invisible solid block that appears when the player bumps into it, usually placed
    /// in the arc of an obvious jump. Hidden again on level reset.
    /// </summary>
    public class HiddenBlock : MonoBehaviour
    {
        private Renderer[] renderers;
        public bool Revealed { get; private set; }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            Show(false);
        }

        private void OnEnable() => LevelReset.Reset += Hide;
        private void OnDisable() => LevelReset.Reset -= Hide;
        private void Hide() => Show(false);

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (!Revealed && c.collider.GetComponentInParent<PlayerLife>() != null)
            {
                Show(true);
                GameAudio.Play("trap", 0.8f, 1.3f);
            }
        }

        private void Show(bool on)
        {
            Revealed = on;
            foreach (var r in renderers) r.enabled = on;
        }
    }
}
