using System.Collections.Generic;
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

        [Tooltip("Assign choice buttons in display order (e.g., Btn_ChoiceA, Btn_ChoiceB, Btn_ChoiceC).")]
        [SerializeField] private Button[] _choiceButtons;

        [Header("Read Choice Visuals")]
        [SerializeField] private Color _unreadTextColor = Color.white;
        [SerializeField] private Color _readTextColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
        [SerializeField] private Color _unreadButtonColor = Color.white;
        [SerializeField] private Color _readButtonColor = new Color(0.7f, 0.7f, 0.7f, 0.55f);

        private TMP_Text[] _choiceButtonLabels;
        private Image[] _choiceButtonImages;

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
                _choiceButtonImages = System.Array.Empty<Image>();
                return;
            }

            _choiceButtonLabels = new TMP_Text[_choiceButtons.Length];
            _choiceButtonImages = new Image[_choiceButtons.Length];

            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                Button button = _choiceButtons[i];
                if (button == null)
                {
                    continue;
                }

                _choiceButtonLabels[i] = button.GetComponentInChildren<TMP_Text>(true);
                _choiceButtonImages[i] = button.GetComponent<Image>();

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

        private void HandleChoicesPresented(IReadOnlyList<DialogueChoice> choices)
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

                bool isVisible = choices != null && i < choices.Count;
                button.gameObject.SetActive(isVisible);

                if (!isVisible)
                {
                    continue;
                }

                DialogueChoice choice = choices[i];
                bool isAlreadyRead = _dialogueController != null && _dialogueController.IsChoiceRead(choice.ChoiceId);

                if (_choiceButtonLabels[i] != null)
                {
                    _choiceButtonLabels[i].text = choice.ChoiceText;
                    _choiceButtonLabels[i].color = isAlreadyRead ? _readTextColor : _unreadTextColor;
                }

                if (_choiceButtonImages[i] != null)
                {
                    _choiceButtonImages[i].color = isAlreadyRead ? _readButtonColor : _unreadButtonColor;
                }
            }

            if (choices != null && choices.Count > _choiceButtons.Length)
            {
                Debug.LogWarning($"[DialogueUIView] Dialogue has {choices.Count} visible choices, but only {_choiceButtons.Length} buttons are assigned.");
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

        private void HandleChoiceButtonClicked(int visibleChoiceIndex)
        {
            ClearSelectedUI();

            if (_dialogueController != null)
            {
                _dialogueController.SelectChoice(visibleChoiceIndex);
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