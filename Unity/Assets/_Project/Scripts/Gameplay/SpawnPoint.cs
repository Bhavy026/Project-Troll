using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>Marks where the player starts and respawns in a level.</summary>
    public class SpawnPoint : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(1f, 1f, 0f));
        }
    }
}
