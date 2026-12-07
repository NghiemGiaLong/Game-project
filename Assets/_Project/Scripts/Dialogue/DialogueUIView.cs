using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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

        [Header("Choice UI (MVP)")]
        [Tooltip("Parent object containing temporary choice buttons.")]
        [SerializeField] private GameObject _choicesContainer;

        [Tooltip("Assign choice buttons in display order (e.g., Btn_ChoiceA, Btn_ChoiceB).")]
        [SerializeField] private Button[] _choiceButtons;

        private TMP_Text[] _choiceButtonLabels;

        private void Awake()
        {
            CacheAndBindChoiceButtons();

            if (_choicesContainer != null)
            {
                _choicesContainer.SetActive(false);
            }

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
            _dialogueController.OnChoicesPresented += HandleChoicesPresented;
            _dialogueController.OnChoicesHidden += HandleChoicesHidden;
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
            _dialogueController.OnChoicesPresented -= HandleChoicesPresented;
            _dialogueController.OnChoicesHidden -= HandleChoicesHidden;
            _dialogueController.OnDialogueEnded -= HandleDialogueEnded;
        }

        private void CacheAndBindChoiceButtons()
        {
            if (_choiceButtons == null || _choiceButtons.Length == 0)
            {
                _choiceButtonLabels = System.Array.Empty<TMP_Text>();
                return;
            }

            _choiceButtonLabels = new TMP_Text[_choiceButtons.Length];

            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                Button button = _choiceButtons[i];
                if (button == null)
                {
                    continue;
                }

                _choiceButtonLabels[i] = button.GetComponentInChildren<TMP_Text>(true);

                int capturedIndex = i;
                button.onClick.AddListener(() => HandleChoiceButtonClicked(capturedIndex));
            }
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

        private void HandleChoicesPresented(DialogueChoice[] choices)
        {
            if (_choicesContainer == null || _choiceButtons == null)
            {
                return;
            }

            _choicesContainer.SetActive(true);

            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                Button button = _choiceButtons[i];
                if (button == null)
                {
                    continue;
                }

                bool isVisible = choices != null && i < choices.Length;
                button.gameObject.SetActive(isVisible);

                if (isVisible && _choiceButtonLabels[i] != null)
                {
                    _choiceButtonLabels[i].text = choices[i].ChoiceText;
                }
            }

            if (choices != null && choices.Length > _choiceButtons.Length)
            {
                Debug.LogWarning($"[DialogueUIView] Dialogue has {choices.Length} choices, but only {_choiceButtons.Length} buttons are assigned.");
            }
        }

        private void HandleChoicesHidden()
        {
            ClearSelectedUI();

            if (_choicesContainer != null)
            {
                _choicesContainer.SetActive(false);
            }
        }

        private void HandleDialogueEnded()
        {
            HandleChoicesHidden();

            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void HandleChoiceButtonClicked(int choiceIndex)
        {
            ClearSelectedUI();

            if (_dialogueController != null)
            {
                _dialogueController.SelectChoice(choiceIndex);
            }
        }

        private static void ClearSelectedUI()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}