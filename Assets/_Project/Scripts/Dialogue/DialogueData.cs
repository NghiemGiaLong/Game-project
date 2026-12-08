using System;
using UnityEngine;

namespace OrestesGame.Dialogue
{
    public enum ChoicePostAction
    {
        ReturnToCurrentHub,
        ReturnToParentHub,
        EndDialogue
    }

    [Serializable]
    public struct DialogueLine
    {
        [Tooltip("Speaker name displayed at the top of the dialogue box (leave empty for narration).")]
        [SerializeField] private string _speakerName;

        [TextArea(2, 5)]
        [SerializeField] private string _content;

        public string SpeakerName => _speakerName;
        public string Content => _content;
    }

    [Serializable]
    public struct DialogueChoice
    {
        [Tooltip("Unique ID used to grey out this option after reading (leave empty for 'Leave' / 'Back' buttons).")]
        [SerializeField] private string _choiceId;

        [Tooltip("Button label displayed to the player.")]
        [SerializeField] private string _choiceText;

        [Tooltip("Optional flag required in StoryStateManager for this choice to appear.")]
        [SerializeField] private string _requiredFlag;

        [Tooltip("Dialogue asset played after choosing this option. Leave empty to act immediately.")]
        [SerializeField] private DialogueData _nextDialogue;

        [Tooltip("What happens after Next Dialogue finishes (or immediately if Next Dialogue is empty).")]
        [SerializeField] private ChoicePostAction _postAction;

        [Tooltip("Optional flag recorded in StoryStateManager when chosen.")]
        [SerializeField] private string _flagToSet;

        [Tooltip("Optional change to Goodness (STAT_COMPASSION).")]
        [SerializeField] private int _goodnessDelta;

        [Tooltip("Optional change to Apathy (STAT_APATHY).")]
        [SerializeField] private int _apathyDelta;

        public string ChoiceId => _choiceId;
        public string ChoiceText => _choiceText;
        public string RequiredFlag => _requiredFlag;
        public DialogueData NextDialogue => _nextDialogue;
        public ChoicePostAction PostAction => _postAction;
        public string FlagToSet => _flagToSet;
        public int GoodnessDelta => _goodnessDelta;
        public int ApathyDelta => _apathyDelta;
    }

    [CreateAssetMenu(fileName = "DLG_NewDialogue", menuName = "Orestes/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [Header("Metadata")]
        [Tooltip("Unique dialogue ID matching Master_Bible (e.g., DLG_SCN01_Bed).")]
        [SerializeField] private string _dialogueId = "DLG_Test";

        [Header("Linear Lines")]
        [SerializeField] private DialogueLine[] _lines;

        [Header("Branching Choices (Optional)")]
        [Tooltip("Shown after the last line. Leave empty for linear dialogue.")]
        [SerializeField] private DialogueChoice[] _choices;

        public string DialogueId => _dialogueId;
        public DialogueLine[] Lines => _lines;
        public DialogueChoice[] Choices => _choices;
        public bool HasLines => _lines != null && _lines.Length > 0;
        public bool HasChoices => _choices != null && _choices.Length > 0;
    }
}