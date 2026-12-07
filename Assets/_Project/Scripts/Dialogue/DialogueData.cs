using System;
using UnityEngine;

namespace OrestesGame.Dialogue
{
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

    [CreateAssetMenu(fileName = "DLG_NewDialogue", menuName = "Orestes/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [Header("Metadata")]
        [Tooltip("Unique dialogue ID matching Master_Bible (e.g., DLG_SCN01_Bed).")]
        [SerializeField] private string _dialogueId = "DLG_Test";

        [Header("Linear Lines")]
        [SerializeField] private DialogueLine[] _lines;

        public string DialogueId => _dialogueId;
        public DialogueLine[] Lines => _lines;
        public bool HasLines => _lines != null && _lines.Length > 0;
    }
}