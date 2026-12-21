using System;
using System.Collections.Generic;
using OrestesGame.Core;
using UnityEngine;

namespace Orestes.Dialogue
{
    public readonly struct ResolvedDialogueChoice
    {
        public DialogueChoice Choice { get; }
        public bool IsRead { get; }

        public ResolvedDialogueChoice(DialogueChoice choice, bool isRead)
        {
            Choice = choice;
            IsRead = isRead;
        }
    }

    public class DialogueController : MonoBehaviour
    {
        public static DialogueController Instance { get; private set; }

        [Header("Dependencies")]
        [Tooltip("Optional explicit reference. Falls back to StoryStateManager on the same object or Singleton.")]
        [SerializeField] private StoryStateManager _storyState;

        [Header("Debug")]
        [SerializeField] private bool _logDialogueFlow = true;

        private readonly List<ResolvedDialogueChoice> _resolvedChoices = new List<ResolvedDialogueChoice>(8);
        private int _startedFrame = -1;

        public bool IsDialogueActive { get; private set; }
        public DialogueData CurrentDialogue { get; private set; }
        public DialogueNode CurrentNode { get; private set; }

        public event Action OnDialogueStarted;
        public event Action<DialogueNode, IReadOnlyList<ResolvedDialogueChoice>> OnNodeChanged;
        public event Action OnDialogueEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (_storyState == null)
            {
                TryGetComponent(out _storyState);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void StartDialogue(DialogueData dialogueData)
        {
            if (IsDialogueActive || dialogueData == null || dialogueData.NodeCount == 0)
            {
                return;
            }

            ResolveStoryState();

            CurrentDialogue = dialogueData;
            IsDialogueActive = true;
            _startedFrame = Time.frameCount;

            if (_logDialogueFlow)
            {
                Debug.Log($"[Dialogue] Started: '{dialogueData.name}'");
            }

            OnDialogueStarted?.Invoke();
            GoToNode(0);
        }

        public void AdvanceDialogue()
        {
            // Prevent same-frame E key press from immediately skipping Node 0
            if (!IsDialogueActive || CurrentNode == null || Time.frameCount == _startedFrame)
            {
                return;
            }

            if (_resolvedChoices.Count > 0)
            {
                return;
            }

            ApplyNodeFlag(CurrentNode);
            GoToNode(CurrentNode.NextNodeIndex);
        }

        public void SelectChoice(int visibleChoiceIndex)
        {
            if (!IsDialogueActive || CurrentNode == null)
            {
                return;
            }

            if (visibleChoiceIndex < 0 || visibleChoiceIndex >= _resolvedChoices.Count)
            {
                return;
            }

            DialogueChoice selected = _resolvedChoices[visibleChoiceIndex].Choice;
            ApplyNodeFlag(CurrentNode);

            if (_storyState != null)
            {
                if (!string.IsNullOrWhiteSpace(selected.ChoiceId))
                {
                    _storyState.MarkChoiceRead(selected.ChoiceId);
                }

                _storyState.ApplyChoiceEffects(selected.SetFlag, selected.CompassionDelta, selected.ApathyDelta);
            }

            GoToNode(selected.NextNodeIndex);
        }

        public void ForceEndDialogue()
        {
            EndDialogue();
        }

        private void GoToNode(int nodeIndex)
        {
            if (nodeIndex < 0 || CurrentDialogue == null || !CurrentDialogue.TryGetNode(nodeIndex, out DialogueNode nextNode))
            {
                EndDialogue();
                return;
            }

            CurrentNode = nextNode;
            BuildResolvedChoices(CurrentNode);
            OnNodeChanged?.Invoke(CurrentNode, _resolvedChoices);
        }

        private void BuildResolvedChoices(DialogueNode node)
        {
            _resolvedChoices.Clear();

            if (!node.HasChoices)
            {
                return;
            }

            DialogueChoice[] choices = node.Choices;
            for (int i = 0; i < choices.Length; i++)
            {
                DialogueChoice choice = choices[i];
                if (choice == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(choice.RequiredFlag))
                {
                    if (_storyState == null || !_storyState.HasFlag(choice.RequiredFlag))
                    {
                        continue;
                    }
                }

                bool isRead = _storyState != null
                    && !string.IsNullOrWhiteSpace(choice.ChoiceId)
                    && _storyState.IsChoiceRead(choice.ChoiceId);

                _resolvedChoices.Add(new ResolvedDialogueChoice(choice, isRead));
            }
        }

        private void ApplyNodeFlag(DialogueNode node)
        {
            if (_storyState != null && !string.IsNullOrWhiteSpace(node.SetFlag))
            {
                _storyState.AddFlag(node.SetFlag);
            }
        }

        private void EndDialogue()
        {
            if (!IsDialogueActive)
            {
                return;
            }

            string endedName = CurrentDialogue != null ? CurrentDialogue.name : "(unknown)";
            IsDialogueActive = false;
            CurrentDialogue = null;
            CurrentNode = null;
            _resolvedChoices.Clear();

            if (_logDialogueFlow)
            {
                Debug.Log($"[Dialogue] Ended: '{endedName}'");
            }

            OnDialogueEnded?.Invoke();
        }

        private void ResolveStoryState()
        {
            if (_storyState == null)
            {
                _storyState = StoryStateManager.Instance;
            }
        }
    }
}
