using ProjectTroll.Audio;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// T01 Hidden spikes. Spikes sit hidden below the surface and pop up when fired
    /// (usually by a TrapTrigger just in front of them). The spikes child holds the
    /// SpriteRenderer, a trigger collider and a Hazard; its collider is only enabled while out.
    /// </summary>
    public class HiddenSpikes : Trap
    {
        [SerializeField] private Transform spikes;
        [SerializeField] private float hiddenDepth = 0.6f;
        [SerializeField] private float popTime = 0.06f;

        private Vector3 shownLocal;
        private Collider2D spikeCollider;
        private Renderer spikeRenderer;
        private float popProgress;

        public bool SpikesOut => spikeCollider != null && spikeCollider.enabled;

        private Vector3 HiddenLocal => shownLocal + Vector3.down * hiddenDepth;

        private void Awake()
        {
            if (spikes == null && transform.childCount > 0) spikes = transform.GetChild(0);
            shownLocal = spikes.localPosition;
            spikeCollider = spikes.GetComponent<Collider2D>();
            spikeRenderer = spikes.GetComponent<Renderer>();
        }

        protected override void OnReset()
        {
            popProgress = 0f;
            SetOut(false);
        }

        protected override void OnActivated()
        {
            GameAudio.PlayVaried("spikes");
            popProgress = 0f;
            SetOut(true);
        }

        protected override void OnDeactivated() => SetOut(false);

        protected override void OnFixedTick()
        {
            if (State != TrapState.Active || popProgress >= 1f) return;
            popProgress = popTime <= 0f ? 1f : Mathf.Min(1f, popProgress + Time.fixedDeltaTime / popTime);
            spikes.localPosition = Vector3.Lerp(HiddenLocal, shownLocal, popProgress);
        }

        private void SetOut(bool isOut)
        {
            spikeCollider.enabled = isOut;
            spikeRenderer.enabled = isOut;
            spikes.localPosition = HiddenLocal; // always start below the surface; OnFixedTick pops them up
        }
    }
}
