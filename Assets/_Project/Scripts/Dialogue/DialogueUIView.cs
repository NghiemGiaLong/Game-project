using TMPro;
using UnityEngine;

namespace OrestesGame.Dialogue
{
    public class DialogueUIView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueController _dialogueController;

        [Tooltip("Root panel GameObject that toggles visibility.")]
        [SerializeField] private GameObject _panelRoot;

        [Tooltip("TextMeshPro for speaker name.")]
        [SerializeField] private TMP_Text _speakerNameText;

        [Tooltip("TextMeshPro for dialogue content.")]
        [SerializeField] private TMP_Text _contentText;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted += HandleDialogueStarted;
            _dialogueController.OnLineDisplayed += HandleLineDisplayed;
            _dialogueController.OnDialogueEnded += HandleDialogueEnded;
        }

        private void OnDisable()
        {
            if (_dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted -= HandleDialogueStarted;
            _dialogueController.OnLineDisplayed -= HandleLineDisplayed;
            _dialogueController.OnDialogueEnded -= HandleDialogueEnded;
        }

        private void HandleDialogueStarted()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(true);
            }
        }

        private void HandleLineDisplayed(DialogueLine line)
        {
            if (_speakerNameText != null)
            {
                bool hasSpeaker = !string.IsNullOrWhiteSpace(line.SpeakerName);
                _speakerNameText.gameObject.SetActive(hasSpeaker);
                _speakerNameText.text = line.SpeakerName;
            }

            if (_contentText != null)
            {
                _contentText.text = line.Content;
            }
        }

        private void HandleDialogueEnded()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }
    }
}