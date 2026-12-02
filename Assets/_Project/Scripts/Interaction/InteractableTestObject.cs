using UnityEngine;

namespace OrestesGame.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class InteractableTestObject : MonoBehaviour, IInteractable
    {
        [Header("Test Data")]
        [Tooltip("Unique ID matching Master_Bible (e.g., OBJ_Bed, OBJ_BathroomDoor).")]
        [SerializeField] private string _objectId = "OBJ_Test";

        [Tooltip("Short prompt shown when player is in range.")]
        [SerializeField] private string _interactPrompt = "Inspect Object";

        [Tooltip("Response text printed to Console when pressing E.")]
        [TextArea(2, 4)]
        [SerializeField] private string _debugResponse = "Orestes inspects the object.";

        [SerializeField] private bool _canInteract = true;

        public string InteractPrompt => _interactPrompt;
        public bool CanInteract => _canInteract;
        public Transform InteractionTransform => transform;

        public void Interact(GameObject interactor)
        {
            if (!_canInteract)
            {
                return;
            }

            Debug.Log($"[Interactable:{_objectId}] {interactor.name} interacted -> \"{_debugResponse}\"");
        }
    }
}