using System;
using UnityEngine;

namespace Orestes.Dialogue
{
    [CreateAssetMenu(fileName = "DLG_NewDialogue", menuName = "Orestes/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [Header("Dialogue Flow")]
        [Tooltip("Ordered list of nodes. Node 0 is always the entry point.")]
        [SerializeField] private DialogueNode[] _nodes;

        public int NodeCount => _nodes != null ? _nodes.Length : 0;

        public bool TryGetNode(int index, out DialogueNode node)
        {
            if (_nodes == null || index < 0 || index >= _nodes.Length)
            {
                node = null;
                return false;
            }

            node = _nodes[index];
            return node != null;
        }
    }

    [Serializable]
    public class DialogueNode
    {
        [Header("Content")]
        [Tooltip("Leave empty for narration / inner monologue without a name label.")]
        [SerializeField] private string _speakerName;

        [TextArea(2, 5)]
        [SerializeField] private string _content;

        [Header("Flow & State")]
        [Tooltip("Optional StoryStateManager flag set when advancing past this node.")]
        [SerializeField] private string _setFlag;

        [Tooltip("Next node index when Choices is empty. Set -1 to end dialogue.")]
        [SerializeField] private int _nextNodeIndex = -1;

        [Tooltip("If populated, overrides Next Node Index and displays choice buttons.")]
        [SerializeField] private DialogueChoice[] _choices;

        public string SpeakerName => _speakerName;
        public string Content => _content;
        public string SetFlag => _setFlag;
        public int NextNodeIndex => _nextNodeIndex;
        public DialogueChoice[] Choices => _choices;
        public bool HasChoices => _choices != null && _choices.Length > 0;
    }

    [Serializable]
    public class DialogueChoice
    {
        [Header("Display & Hub Tracking")]
        [SerializeField] private string _choiceText;

        [Tooltip("Unique ID to grey out this option after reading (e.g. scn01_bed_sleep). Leave empty for repeatable/exit options.")]
        [SerializeField] private string _choiceId;

        [Header("Conditions & Flags")]
        [Tooltip("Optional flag required in StoryStateManager for this choice to appear.")]
        [SerializeField] private string _requiredFlag;

        [Tooltip("Optional flag to set in StoryStateManager when this choice is picked.")]
        [SerializeField] private string _setFlag;

        [Header("Hidden Stats (Master Bible)")]
        [Tooltip("Delta applied to STAT_COMPASSION (Goodness).")]
        [SerializeField] private int _compassionDelta;

        [Tooltip("Delta applied to STAT_APATHY (Apathy).")]
        [SerializeField] private int _apathyDelta;

        [Header("Navigation")]
        [Tooltip("Target node index (>= 0) or -1 to end dialogue.")]
        [SerializeField] private int _nextNodeIndex = -1;

        public string ChoiceText => _choiceText;
        public string ChoiceId => _choiceId;
        public string RequiredFlag => _requiredFlag;
        public string SetFlag => _setFlag;
        public int CompassionDelta => _compassionDelta;
        public int ApathyDelta => _apathyDelta;
        public int NextNodeIndex => _nextNodeIndex;
    }
}
