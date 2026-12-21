using Orestes.Dialogue;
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
        [Tooltip("Movement speed in Unity units/sec.")]
        [SerializeField] private float _moveSpeed = 3.5f;

        [Tooltip("Enable W/S depth movement on the Z axis. Leave unchecked for 2D horizontal-only movement (A/D).")]
        [SerializeField] private bool _allowDepthMovement;

        [Tooltip("Minimum horizontal input required to move/flip the sprite.")]
        [SerializeField] private float _flipThreshold = 0.05f;

        [Header("Presentation")]
        [Tooltip("SpriteRenderer on the child Visual object.")]
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Tooltip("Enable if the default sprite art faces left instead of right.")]
        [SerializeField] private bool _defaultFacingLeft;

        private Rigidbody _rb;
        private Vector2 _moveInput;
        private bool _isMovementEnabled = true;

        private DialogueController _dialogueController;
        private bool _isDialogueSubscribed;

        public bool IsMoving => _isMovementEnabled && _moveInput.sqrMagnitude > 0.001f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            // Lock rotation (and Z position in 2D mode) so 3D collisions never tip or push the sprite off its lane
            _rb.constraints = _allowDepthMovement
                ? RigidbodyConstraints.FreezeRotation
                : RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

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

            TrySubscribeDialogue();
        }

        private void Start()
        {
            // Retry after all Awake() calls in case GameSystems initialized later
            TrySubscribeDialogue();
        }

        private void OnDisable()
        {
            if (_moveAction != null)
            {
                _moveAction.action.Disable();
            }

            UnsubscribeDialogue();
            _moveInput = Vector2.zero;
        }

        private void Update()
        {
            if (!_isMovementEnabled)
            {
                return;
            }

            ReadInput();
            UpdateSpriteFacing();
        }

        private void FixedUpdate()
        {
            if (!_isMovementEnabled)
            {
                return;
            }

            ApplyMovement();
        }

        /// <summary>
        /// Locks or unlocks player movement (called by DialogueController or CutsceneManager).
        /// </summary>
        public void SetMovementEnabled(bool isEnabled)
        {
            _isMovementEnabled = isEnabled;

            if (!isEnabled)
            {
                _moveInput = Vector2.zero;

                if (_rb != null)
                {
                    // Zero horizontal/depth velocity immediately while preserving vertical gravity
                    _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                }
            }
        }

        private void ReadInput()
        {
            if (_moveAction == null)
            {
                _moveInput = Vector2.zero;
                return;
            }

            Vector2 rawInput = _moveAction.action.ReadValue<Vector2>();

            if (!_allowDepthMovement)
            {
                // Snap horizontal input so accidental W+D or S+D diagonal normalization does not slow horizontal speed
                float horizontal = Mathf.Abs(rawInput.x) > _flipThreshold ? Mathf.Sign(rawInput.x) : 0f;
                _moveInput = new Vector2(horizontal, 0f);
                return;
            }

            if (rawInput.sqrMagnitude > 1f)
            {
                rawInput.Normalize();
            }

            _moveInput = rawInput;
        }

        private void ApplyMovement()
        {
            Vector3 currentVelocity = _rb.linearVelocity;
            float zVelocity = _allowDepthMovement ? _moveInput.y * _moveSpeed : 0f;

            _rb.linearVelocity = new Vector3(
                _moveInput.x * _moveSpeed,
                currentVelocity.y,
                zVelocity
            );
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

        private void TrySubscribeDialogue()
        {
            if (_isDialogueSubscribed)
            {
                return;
            }

            _dialogueController = DialogueController.Instance;
            if (_dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted += HandleDialogueStarted;
            _dialogueController.OnDialogueEnded += HandleDialogueEnded;
            _isDialogueSubscribed = true;

            if (_dialogueController.IsDialogueActive)
            {
                SetMovementEnabled(false);
            }
        }

        private void UnsubscribeDialogue()
        {
            if (!_isDialogueSubscribed || _dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted -= HandleDialogueStarted;
            _dialogueController.OnDialogueEnded -= HandleDialogueEnded;
            _dialogueController = null;
            _isDialogueSubscribed = false;
        }

        private void HandleDialogueStarted() => SetMovementEnabled(false);
        private void HandleDialogueEnded() => SetMovementEnabled(true);
    }
}
