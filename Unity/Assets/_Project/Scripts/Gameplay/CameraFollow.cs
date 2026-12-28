using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Gameplay
{
    /// <summary>
    /// Smooth side-view follow with horizontal look-ahead, clamped to level bounds so the
    /// camera never shows outside the level. Holds still while the player is dead and
    /// snaps back on respawn.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 2f);
        [SerializeField] private float smoothTime = 0.12f;
        [SerializeField] private float lookAhead = 1.5f;
        [SerializeField] private float lookAheadSmoothTime = 0.3f;

        [Header("Level bounds (world units)")]
        [SerializeField] private bool clampToBounds = true;
        [SerializeField] private float minX = -12f;
        [SerializeField] private float maxX = 30f;
        [SerializeField] private float minY = -6f;
        [SerializeField] private float maxY = 20f;

        private Camera cam;
        private Rigidbody2D targetBody;
        private PlayerLife targetLife;
        private Vector3 velocity;
        private float currentLookAhead;
        private float lookAheadVelocity;
        private Vector3 basePosition;   // follow position before shake
        private float shakeTime;
        private float shakeDuration;
        private float shakeAmount;

        /// <summary>Screen shake setting (Settings > Screen shake).</summary>
        public static bool ShakeEnabled = true;

        public Transform Target => target;

        public void SetBounds(float left, float right, float bottom, float top)
        {
            minX = left; maxX = right; minY = bottom; maxY = top;
        }

        public void SetTarget(Transform newTarget)
        {
            Unbind();
            target = newTarget;
            Bind();
            SnapToTarget();
        }

        /// <summary>Brief decaying shake (e.g. on death).</summary>
        public void Shake(float amount, float duration)
        {
            if (!ShakeEnabled) return;
            shakeAmount = amount;
            shakeDuration = shakeTime = duration;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            basePosition = transform.position;
            if (target == null)
            {
                var player = FindAnyObjectByType<PlayerController>();
                if (player != null) target = player.transform;
            }
            Bind();
        }

        private void Start() => SnapToTarget();
        private void OnDestroy() => Unbind();

        private void Bind()
        {
            if (target == null) return;
            targetBody = target.GetComponent<Rigidbody2D>();
            targetLife = target.GetComponent<PlayerLife>();
            if (targetLife != null) targetLife.Respawned += SnapToTarget;
        }

        private void Unbind()
        {
            if (targetLife != null) targetLife.Respawned -= SnapToTarget;
            targetLife = null;
            targetBody = null;
        }

        private void LateUpdate()
        {
            bool dead = targetLife != null && targetLife.IsDead;
            if (target != null && !dead)
            {
                float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
                float desiredLookAhead = Mathf.Abs(vx) > 0.5f ? Mathf.Sign(vx) * lookAhead : currentLookAhead;
                currentLookAhead = Mathf.SmoothDamp(currentLookAhead, desiredLookAhead, ref lookAheadVelocity, lookAheadSmoothTime);

                Vector3 desired = Clamp(new Vector3(
                    target.position.x + offset.x + currentLookAhead,
                    target.position.y + offset.y,
                    basePosition.z));
                basePosition = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);
            }

            Vector3 shake = Vector3.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                float k = shakeAmount * Mathf.Clamp01(shakeTime / shakeDuration);
                shake = new Vector3(Random.Range(-k, k), Random.Range(-k, k), 0f);
            }
            transform.position = basePosition + shake;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            currentLookAhead = 0f;
            lookAheadVelocity = 0f;
            velocity = Vector3.zero;
            basePosition = Clamp(new Vector3(target.position.x + offset.x, target.position.y + offset.y, basePosition.z));
            transform.position = basePosition;
        }

        private Vector3 Clamp(Vector3 p)
        {
            if (!clampToBounds || cam == null) return p;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = maxX - minX > 2f * halfW ? Mathf.Clamp(p.x, minX + halfW, maxX - halfW) : (minX + maxX) * 0.5f;
            p.y = maxY - minY > 2f * halfH ? Mathf.Clamp(p.y, minY + halfH, maxY - halfH) : (minY + maxY) * 0.5f;
            return p;
        }
    }
}
