using System;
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

        private DialogueData _currentDialogue;
        private int _currentLineIndex = -1;
        private bool _isDialogueActive;

        // Frame guards prevent the same E press from skipping line 0 or re-opening dialogue
        private int _openedFrame = -1;
        private int _closedFrame = -1;
        private bool _hasPendingInteractionUnlock;

        public bool IsDialogueActive => _isDialogueActive;

        public event Action OnDialogueStarted;
        public event Action<DialogueLine> OnLineDisplayed;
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

            _currentDialogue = dialogueData;
            _currentLineIndex = 0;
            _isDialogueActive = true;
            _openedFrame = Time.frameCount;
            _hasPendingInteractionUnlock = false;

            LockPlayerControl(true);

            OnDialogueStarted?.Invoke();
            DisplayCurrentLine();
        }

        public void AdvanceDialogue()
        {
            if (!_isDialogueActive)
            {
                return;
            }

            _currentLineIndex++;

            if (_currentLineIndex >= _currentDialogue.Lines.Length)
            {
                EndDialogue();
                return;
            }

            DisplayCurrentLine();
        }

        private void DisplayCurrentLine()
        {
            DialogueLine line = _currentDialogue.Lines[_currentLineIndex];
            OnLineDisplayed?.Invoke(line);
        }

        private void EndDialogue()
        {
            _isDialogueActive = false;
            _currentDialogue = null;
            _currentLineIndex = -1;
            _closedFrame = Time.frameCount;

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
            if (!_isDialogueActive || Time.frameCount == _openedFrame)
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