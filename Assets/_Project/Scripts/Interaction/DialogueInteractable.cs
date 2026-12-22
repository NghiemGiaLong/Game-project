using Orestes.Dialogue;
using OrestesGame.Core;
using OrestesGame.Interaction;
using UnityEngine;

namespace Orestes.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class DialogueInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [Tooltip("Prompt label displayed by the interaction UI when in range.")]
        [SerializeField] private string _interactPrompt = "Examine";

        [Tooltip("Optional custom pivot for distance checks or prompt placement. Uses this transform if empty.")]
        [SerializeField] private Transform _interactionPoint;

        [Header("Dialogue")]
        [Tooltip("Primary dialogue played before the completion flag is set.")]
        [SerializeField] private DialogueData _dialogueData;

        [Header("Post-Completion Dialogue (Optional)")]
        [Tooltip("If StoryStateManager already has this flag, plays After Flag Dialogue instead.")]
        [SerializeField] private string _completedFlag;

        [Tooltip("Short monologue played on subsequent interactions without granting stats again.")]
        [SerializeField] private DialogueData _afterFlagDialogue;

        [Header("Dependencies")]
        [Tooltip("Optional explicit reference. Falls back to DialogueController.Instance.")]
        [SerializeField] private DialogueController _dialogueController;

        public string InteractPrompt => _interactPrompt;
        public Transform InteractionTransform => _interactionPoint != null ? _interactionPoint : transform;

        public bool CanInteract
        {
            get
            {
                DialogueData activeDialogue = ResolveActiveDialogue();
                if (activeDialogue == null || activeDialogue.NodeCount == 0)
                {
                    return false;
                }

                DialogueController controller = ResolveController();
                return controller != null && !controller.IsDialogueActive;
            }
        }

        public void Interact(GameObject interactor)
        {
            DialogueData activeDialogue = ResolveActiveDialogue();
            DialogueController controller = ResolveController();

            if (activeDialogue == null || activeDialogue.NodeCount == 0 || controller == null || controller.IsDialogueActive)
            {
                return;
            }

            controller.StartDialogue(activeDialogue);
        }

        private DialogueData ResolveActiveDialogue()
        {
            if (!string.IsNullOrWhiteSpace(_completedFlag) && _afterFlagDialogue != null)
            {
                StoryStateManager storyState = StoryStateManager.Instance;
                if (storyState != null && storyState.HasFlag(_completedFlag))
                {
                    return _afterFlagDialogue;
                }
            }

            return _dialogueData;
        }

        private DialogueController ResolveController()
        {
            if (_dialogueController == null)
            {
                _dialogueController = DialogueController.Instance;
            }

            return _dialogueController;
        }
    }
}
