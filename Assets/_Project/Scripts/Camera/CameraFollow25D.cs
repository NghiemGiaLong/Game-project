using UnityEngine;

namespace OrestesGame.Camera
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CameraFollow25D : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform to follow horizontally (assign Player_Orestes).")]
        [SerializeField] private Transform _target;

        [Tooltip("Horizontal offset relative to the target's X position.")]
        [SerializeField] private float _horizontalOffset;

        [Header("Smoothing")]
        [Tooltip("Approximate time in seconds for the camera to catch up. Lower = snappier, 0 = instant.")]
        [Min(0f)]
        [SerializeField] private float _smoothTime = 0.18f;

        [Tooltip("Snap directly to the clamped target X when the scene starts.")]
        [SerializeField] private bool _snapOnStart = true;

        [Header("Horizontal Bounds (Camera Center X)")]
        [Tooltip("Minimum world X allowed for the camera center (left wall limit).")]
        [SerializeField] private float _minX = -2f;

        [Tooltip("Maximum world X allowed for the camera center (right wall limit).")]
        [SerializeField] private float _maxX = 2f;

        private float _currentVelocityX;

        private void Start()
        {
            if (_snapOnStart)
            {
                SnapToTarget();
            }
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            float targetX = GetClampedTargetX();
            Vector3 currentPosition = transform.position;

            float nextX = _smoothTime > 0.0001f
                ? Mathf.SmoothDamp(currentPosition.x, targetX, ref _currentVelocityX, _smoothTime)
                : targetX;

            // Final clamp guarantees zero overshoot past room edges
            nextX = ClampX(nextX);

            transform.position = new Vector3(nextX, currentPosition.y, currentPosition.z);
        }

        /// <summary>
        /// Teleports camera X immediately to the clamped target position (useful on scene start or room transitions).
        /// </summary>
        public void SnapToTarget()
        {
            if (_target == null)
            {
                return;
            }

            _currentVelocityX = 0f;
            Vector3 currentPosition = transform.position;
            transform.position = new Vector3(GetClampedTargetX(), currentPosition.y, currentPosition.z);
        }

        /// <summary>
        /// Updates horizontal clamp limits at runtime (useful when switching zones/rooms).
        /// </summary>
        public void SetBounds(float minX, float maxX, bool snapImmediately = false)
        {
            _minX = minX;
            _maxX = maxX;

            if (snapImmediately)
            {
                SnapToTarget();
            }
        }

        private float GetClampedTargetX()
        {
            return ClampX(_target.position.x + _horizontalOffset);
        }

        private float ClampX(float x)
        {
            float lower = Mathf.Min(_minX, _maxX);
            float upper = Mathf.Max(_minX, _maxX);
            return Mathf.Clamp(x, lower, upper);
        }

        private void OnDrawGizmosSelected()
        {
            float lower = Mathf.Min(_minX, _maxX);
            float upper = Mathf.Max(_minX, _maxX);
            float y = transform.position.y;
            float z = transform.position.z;

            Gizmos.color = Color.cyan;
            Vector3 leftPoint = new Vector3(lower, y, z);
            Vector3 rightPoint = new Vector3(upper, y, z);

            Gizmos.DrawLine(leftPoint, rightPoint);
            Gizmos.DrawLine(leftPoint + Vector3.down * 0.5f, leftPoint + Vector3.up * 0.5f);
            Gizmos.DrawLine(rightPoint + Vector3.down * 0.5f, rightPoint + Vector3.up * 0.5f);
        }
    }
}