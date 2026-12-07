using OrestesGame.Interaction;
using UnityEngine;

namespace OrestesGame.Dialogue
{
    [RequireComponent(typeof(Collider))]
    public class DialogueInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private string _interactPrompt = "Inspect";
        [SerializeField] private bool _canInteract = true;

        [Header("Dialogue")]
        [SerializeField] private DialogueController _dialogueController;
        [SerializeField] private DialogueData _dialogueData;

        public string InteractPrompt => _interactPrompt;
        public bool CanInteract => _canInteract && _dialogueData != null && _dialogueController != null;
        public Transform InteractionTransform => transform;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract)
            {
                return;
            }

            _dialogueController.StartDialogue(_dialogueData);
        }
    }
}