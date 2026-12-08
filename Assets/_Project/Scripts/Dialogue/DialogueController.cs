using System;
using System.Collections.Generic;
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
        [Tooltip("StoryStateManager used to record flags, read choices, and hidden stats.")]
        [SerializeField] private StoryStateManager _storyStateManager;

        private readonly Stack<DialogueData> _hubStack = new Stack<DialogueData>();
        private readonly List<int> _visibleChoiceIndices = new List<int>(8);
        private readonly List<DialogueChoice> _visibleChoicesBuffer = new List<DialogueChoice>(8);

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
        public event Action<IReadOnlyList<DialogueChoice>> OnChoicesPresented;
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

            _hubStack.Clear();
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
                if (TryPresentChoicesForCurrentNode())
                {
                    return;
                }

                // If this was a leaf branch inside a Hub/Sub-Hub, return to the active Hub menu
                if (_hubStack.Count > 0)
                {
                    ResumeHub(_hubStack.Pop());
                    return;
                }

                EndDialogue();
                return;
            }

            DisplayCurrentLine();
        }

        public void SelectChoice(int visibleChoiceIndex)
        {
            if (!_isDialogueActive || !_isWaitingForChoice || _currentDialogue == null)
            {
                return;
            }

            if (visibleChoiceIndex < 0 || visibleChoiceIndex >= _visibleChoiceIndices.Count)
            {
                Debug.LogWarning($"[DialogueController] Visible choice index out of range: {visibleChoiceIndex}");
                return;
            }

            int rawIndex = _visibleChoiceIndices[visibleChoiceIndex];
            DialogueChoice selectedChoice = _currentDialogue.Choices[rawIndex];
            DialogueData sourceHub = _currentDialogue;

            _isWaitingForChoice = false;
            _openedFrame = Time.frameCount;

            OnChoicesHidden?.Invoke();
            RecordChoiceRead(selectedChoice);
            ApplyChoiceState(selectedChoice);

            switch (selectedChoice.PostAction)
            {
                case ChoicePostAction.ReturnToCurrentHub:
                    if (selectedChoice.NextDialogue != null && selectedChoice.NextDialogue.HasLines)
                    {
                        _hubStack.Push(sourceHub);
                        BeginDialogueNode(selectedChoice.NextDialogue);
                    }
                    else
                    {
                        ResumeHub(sourceHub);
                    }
                    break;

                case ChoicePostAction.ReturnToParentHub:
                    if (selectedChoice.NextDialogue != null && selectedChoice.NextDialogue.HasLines)
                    {
                        // Do not push sourceHub so finishing NextDialogue pops straight to parent Hub
                        BeginDialogueNode(selectedChoice.NextDialogue);
                    }
                    else if (_hubStack.Count > 0)
                    {
                        ResumeHub(_hubStack.Pop());
                    }
                    else
                    {
                        EndDialogue();
                    }
                    break;

                case ChoicePostAction.EndDialogue:
                default:
                    _hubStack.Clear();
                    if (selectedChoice.NextDialogue != null && selectedChoice.NextDialogue.HasLines)
                    {
                        BeginDialogueNode(selectedChoice.NextDialogue);
                    }
                    else
                    {
                        EndDialogue();
                    }
                    break;
            }
        }

        public bool IsChoiceRead(string choiceId)
        {
            if (_storyStateManager == null || string.IsNullOrWhiteSpace(choiceId))
            {
                return false;
            }

            return _storyStateManager.IsChoiceRead(choiceId);
        }

        private void BeginDialogueNode(DialogueData dialogueData)
        {
            _currentDialogue = dialogueData;
            _currentLineIndex = 0;
            _isWaitingForChoice = false;

            OnChoicesHidden?.Invoke();
            DisplayCurrentLine();
        }

        private void ResumeHub(DialogueData hubDialogue)
        {
            if (hubDialogue == null || !hubDialogue.HasLines)
            {
                EndDialogue();
                return;
            }

            _currentDialogue = hubDialogue;
            // Show the Hub's final prompt line while re-opening its choice list
            _currentLineIndex = hubDialogue.Lines.Length - 1;
            DisplayCurrentLine();

            if (!TryPresentChoicesForCurrentNode())
            {
                if (_hubStack.Count > 0)
                {
                    ResumeHub(_hubStack.Pop());
                }
                else
                {
                    EndDialogue();
                }
            }
        }

        private bool TryPresentChoicesForCurrentNode()
        {
            _visibleChoiceIndices.Clear();
            _visibleChoicesBuffer.Clear();

            if (_currentDialogue == null || !_currentDialogue.HasChoices)
            {
                return false;
            }

            DialogueChoice[] allChoices = _currentDialogue.Choices;
            for (int i = 0; i < allChoices.Length; i++)
            {
                if (!IsChoiceConditionMet(allChoices[i]))
                {
                    continue;
                }

                _visibleChoiceIndices.Add(i);
                _visibleChoicesBuffer.Add(allChoices[i]);
            }

            if (_visibleChoicesBuffer.Count == 0)
            {
                return false;
            }

            _isWaitingForChoice = true;
            OnChoicesPresented?.Invoke(_visibleChoicesBuffer);
            return true;
        }

        private bool IsChoiceConditionMet(DialogueChoice choice)
        {
            if (string.IsNullOrWhiteSpace(choice.RequiredFlag))
            {
                return true;
            }

            if (_storyStateManager == null)
            {
                return false;
            }

            return _storyStateManager.HasFlag(choice.RequiredFlag);
        }

        private void DisplayCurrentLine()
        {
            DialogueLine line = _currentDialogue.Lines[_currentLineIndex];
            OnLineDisplayed?.Invoke(line);
        }

        private void RecordChoiceRead(DialogueChoice choice)
        {
            if (_storyStateManager == null || string.IsNullOrWhiteSpace(choice.ChoiceId))
            {
                return;
            }

            _storyStateManager.MarkChoiceRead(choice.ChoiceId);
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
            _hubStack.Clear();
            _visibleChoiceIndices.Clear();
            _visibleChoicesBuffer.Clear();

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