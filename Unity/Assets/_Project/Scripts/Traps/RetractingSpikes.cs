using ProjectTroll.Audio;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    /// <summary>
    /// Decoy spikes: they look exactly like real spikes, but sink into the ground when the player
    /// walks up to them and stay down. Players who "know" spikes are dangerous jump over them,
    /// often straight into the real trap behind. Rise again on level reset.
    /// </summary>
    public class RetractingSpikes : MonoBehaviour
    {
        [SerializeField] private Transform spikes;
        [SerializeField] private float senseDistance = 2.6f;
        [SerializeField] private float sinkTime = 0.12f;
        [SerializeField] private float hiddenDepth = 0.7f;

        private Vector3 shownLocal;
        private Collider2D hitbox;
        private Transform player;
        private float sink;
        private bool sinking;

        public bool IsDown => sinking;

        public void Configure(Transform spikeChild) => spikes = spikeChild;

        private void Awake()
        {
            if (spikes == null && transform.childCount > 0) spikes = transform.GetChild(0);
            shownLocal = spikes.localPosition;
            hitbox = spikes.GetComponent<Collider2D>();
        }

        private void OnEnable() => LevelReset.Reset += ResetSpikes;
        private void OnDisable() => LevelReset.Reset -= ResetSpikes;

        private void Start()
        {
            var life = FindAnyObjectByType<PlayerLife>();
            if (life != null) player = life.transform;
        }

        private void ResetSpikes()
        {
            sinking = false;
            sink = 0f;
            hitbox.enabled = true;
            spikes.localPosition = shownLocal;
        }

        private void FixedUpdate()
        {
            if (player == null) return;
            if (!sinking)
            {
                Vector2 d = player.position - transform.position;
                float halfWidth = spikes.GetComponent<SpriteRenderer>().size.x * 0.5f;
                if (Mathf.Abs(d.x) < halfWidth + senseDistance && d.y > -0.5f && d.y < 2.2f)
                {
                    sinking = true;
                    GameAudio.Play("trap", 0.4f, 0.8f);
                    hitbox.enabled = false;
                }
                return;
            }
            sink = Mathf.Min(1f, sink + Time.fixedDeltaTime / sinkTime);
            spikes.localPosition = shownLocal + Vector3.down * (hiddenDepth * sink);
        }
    }
}
