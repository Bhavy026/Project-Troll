using ProjectTroll.Traps;
using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>What killed the player, as a short key the death messages are chosen by.</summary>
    public static class DeathCause
    {
        public const string Spikes = "spikes", Crusher = "crusher", Arrow = "arrow", Chaser = "chaser",
            Boulder = "boulder", Lava = "lava", Fall = "fall", Floor = "floor", Other = "other";

        /// <summary>Time a floor last gave way: a fall soon after it is the floor's fault.</summary>
        public static float LastFloorDropTime { get; set; } = -100f;

        public static string Of(Component killer)
        {
            if (killer == null) return Other;
            var trap = killer.GetComponentInParent<Trap>();
            switch (trap)
            {
                case FallingCeiling _: return Crusher;
                case Traps.Arrow _: return Arrow;
                case Traps.Chaser _: return Chaser;
                case SkyDrop _: return Boulder;
                case HiddenSpikes _: return Spikes;
            }
            string n = killer.name + " " + (killer.transform.parent != null ? killer.transform.parent.name : "");
            if (n.Contains("Spike")) return Spikes;
            if (n.Contains("Lava")) return LavaOrFloor();
            if (n.Contains("Kill Zone")) return FallOrFloor();
            return Other;
        }

        public static string FallOrFloor() => Time.time - LastFloorDropTime < 2.5f ? Floor : Fall;
        private static string LavaOrFloor() => Time.time - LastFloorDropTime < 2.5f ? Floor : Lava;
    }
}
