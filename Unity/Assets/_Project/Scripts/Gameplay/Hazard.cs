using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Kills the player on contact. Works as a trigger (kill zones, spikes) or a solid collider.
    /// Disable the component (or its collider) to make it harmless; Unity still sends physics
    /// callbacks to disabled behaviours, so the enabled check below matters.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other) => TryKill(other);
        private void OnTriggerStay2D(Collider2D other) => TryKill(other);
        private void OnCollisionEnter2D(Collision2D collision) => TryKill(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => TryKill(collision.collider);

        private void TryKill(Collider2D other)
        {
            if (!isActiveAndEnabled) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life != null) life.Die(DeathCause.Of(this));
        }
    }
}
