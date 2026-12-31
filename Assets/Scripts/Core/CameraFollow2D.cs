using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.15f;
        public float lookAheadDistance = 2.2f;
        public Vector2 minBounds = new Vector2(-1f, -2f);
        public Vector2 maxBounds = new Vector2(230f, 18f);

        private Camera _cam;
        private Vector3 _velocity;
        private float _lastAspect;
        private float _shakeTimer;
        private float _shakeIntensity;

        public void Shake(float intensity = 0.18f, float duration = 0.12f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = 4.5f;
            UpdateLetterbox();
        }

        private void Update()
        {
            if (!Mathf.Approximately(_lastAspect, (float)Screen.width / Screen.height))
            {
                UpdateLetterbox();
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                var p = FindFirstObjectByType<PlayerController>();
                if (p != null) target = p.transform;
                else return;
            }

            float lookX = 0f;
            if (target.TryGetComponent<PlayerController>(out var pc))
            {
                lookX = pc.FacingRight ? lookAheadDistance : -lookAheadDistance;
            }

            Vector3 desired = new Vector3(target.position.x + lookX, target.position.y + 1.2f, -10f);
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);

            float halfH = _cam.orthographicSize;
            float halfW = halfH * (16f / 9f);

            float clampedX = Mathf.Clamp(smoothed.x, minBounds.x + halfW, maxBounds.x - halfW);
            float clampedY = Mathf.Clamp(smoothed.y, minBounds.y + halfH, maxBounds.y - halfH);

            Vector3 shakeOffset = Vector3.zero;
            if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsVictory || GameManager.Instance.IsPaused))
            {
                _shakeTimer = 0f;
                _shakeIntensity = 0f;
            }
            else if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                shakeOffset = (Vector3)(Random.insideUnitCircle * _shakeIntensity);
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = new Vector3(clampedX, clampedY, -10f) + shakeOffset;
        }

        private void UpdateLetterbox()
        {
            float targetAspect = 16f / 9f;
            float windowAspect = (float)Screen.width / Screen.height;
            _lastAspect = windowAspect;
            float scaleHeight = windowAspect / targetAspect;

            if (scaleHeight < 1f)
            {
                Rect rect = _cam.rect;
                rect.width = 1f;
                rect.height = scaleHeight;
                rect.x = 0f;
                rect.y = (1f - scaleHeight) / 2f;
                _cam.rect = rect;
            }
            else
            {
                float scaleWidth = 1f / scaleHeight;
                Rect rect = _cam.rect;
                rect.width = scaleWidth;
                rect.height = 1f;
                rect.x = (1f - scaleWidth) / 2f;
                rect.y = 0f;
                _cam.rect = rect;
            }
        }
    }
}
