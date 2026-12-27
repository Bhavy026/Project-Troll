using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T08 Timed hazard: visible spikes that rise and sink on a fixed cycle, with a short
    /// "peek" warning before rising. The cycle runs on level time, so it is fully predictable.
    /// </summary>
    public class TimedSpikes : MonoBehaviour
    {
        [SerializeField] private Transform spikes;
        [SerializeField] private float downTime = 1.6f;
        [SerializeField] private float upTime = 1.0f;
        [SerializeField] private float warnTime = 0.35f;
        [SerializeField] private float phase;
        [SerializeField] private float hiddenDepth = 0.62f;
        [SerializeField] private float peekDepth = 0.4f;

        private Vector3 shownLocal;
        private Collider2D hitbox;

        public float Cycle => downTime + upTime;
        public bool IsUp => hitbox != null && hitbox.enabled;
        private float CycleTime => Mathf.Repeat(Time.timeSinceLevelLoad + phase, Cycle);

        /// <summary>Seconds until the spikes can hurt again (0 while up).</summary>
        public float SafeTimeRemaining => IsUp ? 0f : Mathf.Max(0f, downTime - CycleTime);

        public void Configure(Transform spikeChild, float down, float up, float offset)
        {
            spikes = spikeChild;
            downTime = down;
            upTime = up;
            phase = offset;
        }

        private void Awake()
        {
            if (spikes == null && transform.childCount > 0) spikes = transform.GetChild(0);
            shownLocal = spikes.localPosition;
            hitbox = spikes.GetComponent<Collider2D>();
            FixedUpdate();
        }

        private void FixedUpdate()
        {
            float t = CycleTime;
            float depth;
            bool up = t >= downTime;
            if (up) depth = 0f;
            else if (t >= downTime - warnTime) depth = peekDepth;
            else depth = hiddenDepth;
            hitbox.enabled = up;
            spikes.localPosition = shownLocal + Vector3.down * depth;
        }
    }
}
