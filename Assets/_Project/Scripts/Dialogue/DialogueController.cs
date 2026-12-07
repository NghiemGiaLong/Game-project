using System;
using OrestesGame.Core;
using OrestesGame.Interaction;
using OrestesGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrestesGame.Dialogue
{
    public class DialogueController : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Primary advance key (assign Player/Interact for E).")]
        [SerializeField] private InputActionReference _advanceAction;

        [Tooltip("Optional secondary advance key (assign Player/Jump for Space).")]
        [SerializeField] private InputActionReference _secondaryAdvanceAction;

        [Header("Player Lock References")]
        [Tooltip("PlayerMovement25D on Player_Orestes in the scene.")]
        [SerializeField] private PlayerMovement25D _playerMovement;

        [Tooltip("PlayerInteractor on Player_Orestes in the scene.")]
        [SerializeField] private PlayerInteractor _playerInteractor;

        [Header("Story State")]
        [Tooltip("StoryStateManager used to record flags and hidden stats.")]
        [SerializeField] private StoryStateManager _storyStateManager;

        private DialogueData _currentDialogue;
        private int _currentLineIndex = -1;
        private bool _isDialogueActive;
        private bool _isWaitingForChoice;

        // Frame guards prevent the same E/Space press from skipping line 0 or re-opening dialogue
        private int _openedFrame = -1;
        private int _closedFrame = -1;
        private bool _hasPendingInteractionUnlock;

        public bool IsDialogueActive => _isDialogueActive;
        public bool IsWaitingForChoice => _isWaitingForChoice;

        public event Action OnDialogueStarted;
        public event Action<DialogueLine> OnLineDisplayed;
        public event Action<DialogueChoice[]> OnChoicesPresented;
        public event Action OnChoicesHidden;
        public event Action OnDialogueEnded;

        private void OnEnable()
        {
            SubscribeInput(_advanceAction);
            SubscribeInput(_secondaryAdvanceAction);
        }

        private void OnDisable()
        {
            UnsubscribeInput(_advanceAction);
            UnsubscribeInput(_secondaryAdvanceAction);
        }

        private void Update()
        {
            if (_hasPendingInteractionUnlock && Time.frameCount > _closedFrame)
            {
                _hasPendingInteractionUnlock = false;
                if (_playerInteractor != null)
                {
                    _playerInteractor.SetInteractionEnabled(true);
                }
            }
        }

        public void StartDialogue(DialogueData dialogueData)
        {
            if (_isDialogueActive)
            {
                return;
            }

            if (dialogueData == null || !dialogueData.HasLines)
            {
                Debug.LogWarning("[DialogueController] Cannot start dialogue: DialogueData is null or empty.");
                return;
            }

            _isDialogueActive = true;
            _openedFrame = Time.frameCount;
            _hasPendingInteractionUnlock = false;

            LockPlayerControl(true);
            OnDialogueStarted?.Invoke();

            BeginDialogueNode(dialogueData);
        }

        public void AdvanceDialogue()
        {
            if (!_isDialogueActive || _isWaitingForChoice)
            {
                return;
            }

            _currentLineIndex++;

            if (_currentLineIndex >= _currentDialogue.Lines.Length)
            {
                if (_currentDialogue.HasChoices)
                {
                    _isWaitingForChoice = true;
                    OnChoicesPresented?.Invoke(_currentDialogue.Choices);
                    return;
                }

                EndDialogue();
                return;
            }

            DisplayCurrentLine();
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!_isDialogueActive || !_isWaitingForChoice || _currentDialogue == null || !_currentDialogue.HasChoices)
            {
                return;
            }

            if (choiceIndex < 0 || choiceIndex >= _currentDialogue.Choices.Length)
            {
                Debug.LogWarning($"[DialogueController] Choice index out of range: {choiceIndex}");
                return;
            }

            DialogueChoice selectedChoice = _currentDialogue.Choices[choiceIndex];
            _isWaitingForChoice = false;
            _openedFrame = Time.frameCount;

            OnChoicesHidden?.Invoke();
            ApplyChoiceState(selectedChoice);

            if (selectedChoice.NextDialogue != null && selectedChoice.NextDialogue.HasLines)
            {
                BeginDialogueNode(selectedChoice.NextDialogue);
                return;
            }

            EndDialogue();
        }

        private void BeginDialogueNode(DialogueData dialogueData)
        {
            _currentDialogue = dialogueData;
            _currentLineIndex = 0;
            _isWaitingForChoice = false;

            OnChoicesHidden?.Invoke();
            DisplayCurrentLine();
        }

        private void DisplayCurrentLine()
        {
            DialogueLine line = _currentDialogue.Lines[_currentLineIndex];
            OnLineDisplayed?.Invoke(line);
        }

        private void ApplyChoiceState(DialogueChoice choice)
        {
            bool hasStateEffect = !string.IsNullOrWhiteSpace(choice.FlagToSet)
                || choice.GoodnessDelta != 0
                || choice.ApathyDelta != 0;

            if (!hasStateEffect)
            {
                return;
            }

            if (_storyStateManager == null)
            {
                Debug.LogWarning("[DialogueController] StoryStateManager is not assigned; choice flag/stats were skipped.");
                return;
            }

            _storyStateManager.ApplyChoiceEffects(choice.FlagToSet, choice.GoodnessDelta, choice.ApathyDelta);
        }

        private void EndDialogue()
        {
            _isDialogueActive = false;
            _isWaitingForChoice = false;
            _currentDialogue = null;
            _currentLineIndex = -1;
            _closedFrame = Time.frameCount;

            OnChoicesHidden?.Invoke();
            LockPlayerControl(false);
            OnDialogueEnded?.Invoke();
        }

        private void LockPlayerControl(bool isLocked)
        {
            if (_playerMovement != null)
            {
                _playerMovement.SetMovementEnabled(!isLocked);
            }

            if (_playerInteractor == null)
            {
                return;
            }

            if (isLocked)
            {
                _playerInteractor.SetInteractionEnabled(false);
            }
            else
            {
                // Re-enable on the next frame so closing with E does not re-trigger IInteractable
                _hasPendingInteractionUnlock = true;
            }
        }

        private void HandleAdvancePerformed(InputAction.CallbackContext context)
        {
            if (!_isDialogueActive || _isWaitingForChoice || Time.frameCount == _openedFrame)
            {
                return;
            }

            AdvanceDialogue();
        }

        private void SubscribeInput(InputActionReference actionRef)
        {
            if (actionRef == null)
            {
                return;
            }

            actionRef.action.performed += HandleAdvancePerformed;
            actionRef.action.Enable();
        }

        private void UnsubscribeInput(InputActionReference actionRef)
        {
            if (actionRef == null)
            {
                return;
            }

            actionRef.action.performed -= HandleAdvancePerformed;
        }
    }
}