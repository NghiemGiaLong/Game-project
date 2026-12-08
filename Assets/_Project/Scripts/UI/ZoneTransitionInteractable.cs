using OrestesGame.Camera;
using OrestesGame.Core;
using OrestesGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrestesGame.Interaction
{
    public enum ZoneTransitionMode
    {
        SameSceneTeleport,
        LoadScene
    }

    [RequireComponent(typeof(Collider))]
    public class ZoneTransitionInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private string _interactPrompt = "Enter Next Room";
        [SerializeField] private bool _canInteract = true;

        [Tooltip("Optional flag required in StoryStateManager before this door can be used.")]
        [SerializeField] private string _requiredFlag;

        [Header("Transition Core")]
        [SerializeField] private ZoneTransitionMode _transitionMode = ZoneTransitionMode.SameSceneTeleport;
        [SerializeField] private ScreenFader _screenFader;

        [Header("Same-Scene Teleport Settings")]
        [Tooltip("Target transform where Orestes spawns in the next room.")]
        [SerializeField] private Transform _destinationPoint;

        [Tooltip("Keep Orestes's current Y height so floor alignment never breaks.")]
        [SerializeField] private bool _preservePlayerY = true;

        [Tooltip("Keep Orestes's current Z plane for 2D horizontal movement.")]
        [SerializeField] private bool _preservePlayerZ = true;

        [Header("Camera Bounds Update")]
        [SerializeField] private CameraFollow25D _cameraFollow;
        [SerializeField] private bool _updateCameraBounds = true;
        [SerializeField] private float _newCameraMinX;
        [SerializeField] private float _newCameraMaxX;

        [Header("Load Scene Settings (Optional)")]
        [SerializeField] private string _targetSceneName;

        [Header("State Verification (Debug)")]
        [SerializeField] private StoryStateManager _storyStateManager;
        [SerializeField] private bool _logStoryStateOnArrive = true;

        public string InteractPrompt => _interactPrompt;
        public Transform InteractionTransform => transform;

        public bool CanInteract
        {
            get
            {
                if (!_canInteract || _screenFader == null || _screenFader.IsTransitioning)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(_requiredFlag))
                {
                    StoryStateManager stateManager = ResolveStoryStateManager();
                    if (stateManager == null || !stateManager.HasFlag(_requiredFlag))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null)
            {
                return;
            }

            if (_transitionMode == ZoneTransitionMode.LoadScene)
            {
                if (string.IsNullOrWhiteSpace(_targetSceneName))
                {
                    Debug.LogWarning($"[ZoneTransition:{name}] Target scene name is empty.");
                    return;
                }

                _screenFader.PlayTransition(() =>
                {
                    LogStoryStateIfEnabled("Before Scene Load");
                    SceneManager.LoadScene(_targetSceneName);
                }, unlockPlayerOnComplete: false);

                return;
            }

            if (_destinationPoint == null)
            {
                Debug.LogWarning($"[ZoneTransition:{name}] Destination point is not assigned.");
                return;
            }

            _screenFader.PlayTransition(() =>
            {
                TeleportPlayer(interactor);
                UpdateCameraForDestination();
                LogStoryStateIfEnabled($"Arrived at {_destinationPoint.name}");
            });
        }

        private void TeleportPlayer(GameObject interactor)
        {
            Vector3 currentPos = interactor.transform.position;
            Vector3 targetPos = new Vector3(
                _destinationPoint.position.x,
                _preservePlayerY ? currentPos.y : _destinationPoint.position.y,
                _preservePlayerZ ? currentPos.z : _destinationPoint.position.z
            );

            if (interactor.TryGetComponent(out Rigidbody rb))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = targetPos;
            }

            interactor.transform.position = targetPos;
            Physics.SyncTransforms();
        }

        private void UpdateCameraForDestination()
        {
            if (_cameraFollow == null)
            {
                return;
            }

            if (_updateCameraBounds)
            {
                _cameraFollow.SetBounds(_newCameraMinX, _newCameraMaxX, snapImmediately: true);
            }
            else
            {
                _cameraFollow.SnapToTarget();
            }
        }

        private StoryStateManager ResolveStoryStateManager()
        {
            return _storyStateManager != null ? _storyStateManager : StoryStateManager.Instance;
        }

        private void LogStoryStateIfEnabled(string context)
        {
            if (!_logStoryStateOnArrive)
            {
                return;
            }

            StoryStateManager stateManager = ResolveStoryStateManager();
            if (stateManager != null)
            {
                stateManager.LogStateSummary(context);
            }
        }
    }
}