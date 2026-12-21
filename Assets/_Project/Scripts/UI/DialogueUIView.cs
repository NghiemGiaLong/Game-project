using System.Collections.Generic;
using Orestes.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Orestes.UI
{
    public class DialogueUIView : MonoBehaviour
    {
        private readonly struct ChoiceSlot
        {
            public GameObject Root { get; }
            public Button Button { get; }
            public TMP_Text Label { get; }

            public ChoiceSlot(Button button, TMP_Text label)
            {
                Root = button.gameObject;
                Button = button;
                Label = label;
            }
        }

        [Header("Dependencies")]
        [Tooltip("Optional explicit reference. Falls back to DialogueController.Instance.")]
        [SerializeField] private DialogueController _dialogueController;

        [Header("Panel & Text")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private TMP_Text _speakerNameText;
        [SerializeField] private TMP_Text _contentText;
        [Tooltip("Optional prompt (e.g. '[E]') shown only on linear lines without choices.")]
        [SerializeField] private GameObject _continueIndicator;

        [Header("Choices")]
        [SerializeField] private Transform _choicesContainer;
        [Tooltip("Template Button (can be a Prefab or an inactive scene child) containing a TMP_Text child.")]
        [SerializeField] private Button _choiceButtonPrefab;
        [SerializeField] private Color _unreadChoiceColor = new Color(0.95f, 0.93f, 0.89f, 1f);
        [SerializeField] private Color _readChoiceColor = new Color(0.50f, 0.49f, 0.47f, 1f);
        [Tooltip("If checked, already-read choices become unclickable in addition to turning grey.")]
        [SerializeField] private bool _disableReadChoices;

        private readonly List<ChoiceSlot> _choicePool = new List<ChoiceSlot>(6);
        private bool _isSubscribed;
        private bool _isVisible;
        private bool _hasChoices;

        private void Awake()
        {
            SetPanelActive(false);

            // Hide scene-placed template button so it never renders as a stray option
            if (_choiceButtonPrefab != null && _choiceButtonPrefab.gameObject.scene.IsValid())
            {
                _choiceButtonPrefab.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            // Retry after all Awake() calls in case DialogueController initialized later
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (!_isVisible || _hasChoices || _dialogueController == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool keyPressed = keyboard != null
                && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
            bool clickPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;

            if (keyPressed || clickPressed)
            {
                _dialogueController.AdvanceDialogue();
            }
        }

        private void TrySubscribe()
        {
            if (_isSubscribed)
            {
                return;
            }

            if (_dialogueController == null)
            {
                _dialogueController = DialogueController.Instance;
            }

            if (_dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted += HandleDialogueStarted;
            _dialogueController.OnNodeChanged += HandleNodeChanged;
            _dialogueController.OnDialogueEnded += HandleDialogueEnded;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed || _dialogueController == null)
            {
                return;
            }

            _dialogueController.OnDialogueStarted -= HandleDialogueStarted;
            _dialogueController.OnNodeChanged -= HandleNodeChanged;
            _dialogueController.OnDialogueEnded -= HandleDialogueEnded;
            _isSubscribed = false;
        }

        private void HandleDialogueStarted()
        {
            _isVisible = true;
            SetPanelActive(true);
        }

        private void HandleDialogueEnded()
        {
            _isVisible = false;
            _hasChoices = false;
            HideAllChoices();
            SetPanelActive(false);
        }

        private void HandleNodeChanged(DialogueNode node, IReadOnlyList<ResolvedDialogueChoice> choices)
        {
            if (node == null)
            {
                return;
            }

            if (_speakerNameText != null)
            {
                bool hasSpeaker = !string.IsNullOrWhiteSpace(node.SpeakerName);
                _speakerNameText.gameObject.SetActive(hasSpeaker);
                if (hasSpeaker)
                {
                    _speakerNameText.text = node.SpeakerName;
                }
            }

            if (_contentText != null)
            {
                _contentText.text = node.Content;
            }

            int choiceCount = choices != null ? choices.Count : 0;
            _hasChoices = choiceCount > 0;

            if (_continueIndicator != null)
            {
                _continueIndicator.SetActive(!_hasChoices);
            }

            RenderChoices(choices, choiceCount);
        }

        private void RenderChoices(IReadOnlyList<ResolvedDialogueChoice> choices, int choiceCount)
        {
            if (_choicesContainer == null)
            {
                return;
            }

            _choicesContainer.gameObject.SetActive(choiceCount > 0);

            if (choiceCount == 0 || _choiceButtonPrefab == null)
            {
                HideAllChoices();
                return;
            }

            for (int i = 0; i < choiceCount; i++)
            {
                ChoiceSlot slot = GetOrCreateSlot(i);
                ResolvedDialogueChoice resolved = choices[i];

                slot.Root.SetActive(true);
                slot.Button.interactable = !(_disableReadChoices && resolved.IsRead);

                if (slot.Label != null)
                {
                    slot.Label.text = resolved.Choice.ChoiceText;
                    slot.Label.color = resolved.IsRead ? _readChoiceColor : _unreadChoiceColor;
                }
            }

            for (int i = choiceCount; i < _choicePool.Count; i++)
            {
                _choicePool[i].Root.SetActive(false);
            }
        }

        private ChoiceSlot GetOrCreateSlot(int index)
        {
            if (index < _choicePool.Count)
            {
                return _choicePool[index];
            }

            Button instance = Instantiate(_choiceButtonPrefab, _choicesContainer);
            instance.gameObject.name = $"Btn_Choice_{index}";

            int capturedIndex = index;
            instance.onClick.AddListener(() => HandleChoiceClicked(capturedIndex));

            TMP_Text label = instance.GetComponentInChildren<TMP_Text>(true);
            ChoiceSlot slot = new ChoiceSlot(instance, label);
            _choicePool.Add(slot);
            return slot;
        }

        private void HandleChoiceClicked(int choiceIndex)
        {
            _dialogueController?.SelectChoice(choiceIndex);
        }

        private void HideAllChoices()
        {
            for (int i = 0; i < _choicePool.Count; i++)
            {
                _choicePool[i].Root.SetActive(false);
            }
        }

        private void SetPanelActive(bool isActive)
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(isActive);
            }
        }
    }
}
