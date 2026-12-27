using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Background layer that follows the camera at a fraction of its horizontal movement
    /// (factor 1 = fixed to the camera, i.e. infinitely far; 0 = part of the world).
    /// Vertically it is anchored to the camera, optionally to the bottom of the view.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float factor = 0.5f;
        [SerializeField] private float centerX;
        [SerializeField] private bool anchorToBottom = true;
        [SerializeField] private float verticalOffset;
        [Tooltip("Horizontal drift in units per second (clouds).")]
        [SerializeField] private float drift;

        private Camera cam;
        private SpriteRenderer sprite;
        private float driftOffset;

        public void Configure(float parallaxFactor, float levelCenterX, bool bottomAnchor, float offsetY, float driftSpeed)
        {
            factor = parallaxFactor;
            centerX = levelCenterX;
            anchorToBottom = bottomAnchor;
            verticalOffset = offsetY;
            drift = driftSpeed;
        }

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (drift != 0f && sprite.sprite != null)
            {
                float tile = sprite.sprite.rect.width / sprite.sprite.pixelsPerUnit;
                driftOffset = Mathf.Repeat(driftOffset + drift * Time.deltaTime, tile);
            }

            Vector3 c = cam.transform.position;
            float x = centerX + (c.x - centerX) * factor + driftOffset;
            float y = anchorToBottom ? c.y - cam.orthographicSize + verticalOffset : c.y + verticalOffset;
            transform.position = new Vector3(x, y, 0f);
        }
    }
}
