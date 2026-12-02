using UnityEngine;
using UnityEngine.InputSystem;

namespace OrestesGame.Player
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerMovement25D : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Assign Player/Move action from InputSystem_Actions.")]
        [SerializeField] private InputActionReference _moveAction;

        [Header("Movement Settings")]
        [Tooltip("Horizontal (X) and depth (Z) movement speed in Unity units/sec.")]
        [SerializeField] private float _moveSpeed = 3.5f;

        [Tooltip("Minimum horizontal input required to flip the sprite.")]
        [SerializeField] private float _flipThreshold = 0.05f;

        [Header("Presentation")]
        [Tooltip("SpriteRenderer on the child Visual object.")]
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Tooltip("Enable if the default sprite art faces left instead of right.")]
        [SerializeField] private bool _defaultFacingLeft;

        private Rigidbody _rb;
        private Vector2 _moveInput;

        public bool IsMoving => _moveInput.sqrMagnitude > 0.001f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            // Lock rotation to prevent 3D physics from tipping the 2D sprite over
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            if (_moveAction != null)
            {
                _moveAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (_moveAction != null)
            {
                _moveAction.action.Disable();
            }

            _moveInput = Vector2.zero;
        }

        private void Update()
        {
            ReadInput();
            UpdateSpriteFacing();
        }

        private void FixedUpdate()
        {
            ApplyMovement();
        }

        private void ReadInput()
        {
            if (_moveAction == null)
            {
                _moveInput = Vector2.zero;
                return;
            }

            _moveInput = _moveAction.action.ReadValue<Vector2>();

            // Prevent faster diagonal movement on the XZ plane
            if (_moveInput.sqrMagnitude > 1f)
            {
                _moveInput.Normalize();
            }
        }

        private void ApplyMovement()
        {
            Vector3 currentVelocity = _rb.linearVelocity;
            Vector3 targetVelocity = new Vector3(
                _moveInput.x * _moveSpeed,
                currentVelocity.y,
                _moveInput.y * _moveSpeed
            );

            _rb.linearVelocity = targetVelocity;
        }

        private void UpdateSpriteFacing()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_moveInput.x > _flipThreshold)
            {
                _spriteRenderer.flipX = _defaultFacingLeft;
            }
            else if (_moveInput.x < -_flipThreshold)
            {
                _spriteRenderer.flipX = !_defaultFacingLeft;
            }
        }
    }
}
