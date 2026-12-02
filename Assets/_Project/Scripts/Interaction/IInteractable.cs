using UnityEngine;

namespace OrestesGame.Interaction
{
    public interface IInteractable
    {
        string InteractPrompt { get; }
        bool CanInteract { get; }
        Transform InteractionTransform { get; }

        void Interact(GameObject interactor);
    }
}