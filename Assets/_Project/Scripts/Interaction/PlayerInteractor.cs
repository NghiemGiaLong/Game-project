using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrestesGame.Interaction
{
    public class PlayerInteractor : MonoBehaviour
    {
        private const int MAX_DETECTED_COLLIDERS = 16;

        [Header("Input")]
        [Tooltip("Assign Player/Interact action (default E) from InputSystem_Actions.")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("Detection Settings")]
        [Tooltip("Radius of the 3D sphere used to detect interactables.")]
        [SerializeField] private float _interactRadius = 1.25f;

        [Tooltip("Offset from player pivot (0, 0.875, 0 = chest height for 1.75m character).")]
        [SerializeField] private Vector3 _detectionOffset = new Vector3(0f, 0.875f, 0f);

        [Tooltip("Only colliders on this layer will be scanned.")]
        [SerializeField] private LayerMask _interactableLayer;

        [Header("Debug")]
        [SerializeField] private bool _logTargetChanges = true;

        private readonly Collider[] _hitBuffer = new Collider[MAX_DETECTED_COLLIDERS];
        private IInteractable _currentTarget;
        private bool _isInteractionEnabled = true;

        public IInteractable CurrentTarget => _currentTarget;

        public event Action<IInteractable> OnTargetChanged;
        public event Action<IInteractable> OnInteracted;

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed += HandleInteractPerformed;
                _interactAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed -= HandleInteractPerformed;
                _interactAction.action.Disable();
            }

            SetCurrentTarget(null);
        }

        private void Update()
        {
            if (!_isInteractionEnabled)
            {
                SetCurrentTarget(null);
                return;
            }

            DetectNearestInteractable();
        }

        /// <summary>
        /// Called by DialogueSystem or CutsceneManager to lock/unlock interaction.
        /// </summary>
        public void SetInteractionEnabled(bool isEnabled)
        {
            _isInteractionEnabled = isEnabled;
            if (!isEnabled)
            {
                SetCurrentTarget(null);
            }
        }

        private void DetectNearestInteractable()
        {
            Vector3 origin = transform.position + _detectionOffset;
            int hitCount = Physics.OverlapSphereNonAlloc(
                origin,
                _interactRadius,
                _hitBuffer,
                _interactableLayer,
                QueryTriggerInteraction.Collide
            );

            IInteractable nearestTarget = null;
            float shortestSqrDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _hitBuffer[i];
                if (hitCollider == null)
                {
                    continue;
                }

                if (!hitCollider.TryGetComponent(out IInteractable interactable) || !interactable.CanInteract)
                {
                    continue;
                }

                float sqrDistance = (interactable.InteractionTransform.position - origin).sqrMagnitude;
                if (sqrDistance < shortestSqrDistance)
                {
                    shortestSqrDistance = sqrDistance;
                    nearestTarget = interactable;
                }
            }

            SetCurrentTarget(nearestTarget);
        }

        private void SetCurrentTarget(IInteractable newTarget)
        {
            if (ReferenceEquals(_currentTarget, newTarget))
            {
                return;
            }

            _currentTarget = newTarget;
            OnTargetChanged?.Invoke(_currentTarget);

            if (_logTargetChanges)
            {
                if (_currentTarget != null)
                {
                    Debug.Log($"[Interaction] Target in range: {_currentTarget.InteractPrompt} (Press E)");
                }
                else
                {
                    Debug.Log("[Interaction] No target in range.");
                }
            }
        }

        private void HandleInteractPerformed(InputAction.CallbackContext context)
        {
            if (!_isInteractionEnabled || _currentTarget == null || !_currentTarget.CanInteract)
            {
                return;
            }

            _currentTarget.Interact(gameObject);
            OnInteracted?.Invoke(_currentTarget);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _currentTarget != null ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position + _detectionOffset, _interactRadius);
        }
    }
}