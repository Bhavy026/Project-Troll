using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>Loops a list of sprites (portal swirl, torches...).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private float framesPerSecond = 8f;

        private SpriteRenderer sprite;
        private float time;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime;
            sprite.sprite = frames[(int)(time * framesPerSecond) % frames.Length];
        }
    }
}
