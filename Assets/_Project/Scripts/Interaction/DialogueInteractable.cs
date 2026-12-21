using Orestes.Dialogue;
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
        [SerializeField] private DialogueData _dialogueData;

        [Tooltip("Optional explicit reference. Falls back to DialogueController.Instance.")]
        [SerializeField] private DialogueController _dialogueController;

        public string InteractPrompt => _interactPrompt;
        public Transform InteractionTransform => _interactionPoint != null ? _interactionPoint : transform;

        public bool CanInteract
        {
            get
            {
                if (_dialogueData == null)
                {
                    return false;
                }

                DialogueController controller = ResolveController();
                return controller != null && !controller.IsDialogueActive;
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract)
            {
                return;
            }

            ResolveController().StartDialogue(_dialogueData);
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
