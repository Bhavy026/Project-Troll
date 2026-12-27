using System;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Raised when the level returns to its authored state (on player respawn).
    /// Traps, triggers and other resettable objects subscribe in OnEnable/OnDisable.
    /// Objects that must reset should never deactivate their own GameObject, or they
    /// would unsubscribe and miss the reset; toggle renderers/colliders instead.
    /// </summary>
    public static class LevelReset
    {
        public static event Action Reset;

        public static void Raise() => Reset?.Invoke();
    }
}
