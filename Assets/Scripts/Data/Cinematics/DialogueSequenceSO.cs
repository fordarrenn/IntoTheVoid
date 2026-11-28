using UnityEngine;

/// <summary>
/// Data-driven dialogue sequence for level intros and scripted sequences.
/// </summary>
[CreateAssetMenu(fileName = "DialogueSequence", menuName = "Game/Cinematics/Dialogue Sequence")]
public class DialogueSequenceSO : ScriptableObject
{
    [System.Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        public string title;
        [TextArea(2, 4)]
        public string body;
        public float duration;
        public string portraitId;
    }

    public float initialDelay = 0.4f;
    public DialogueLine[] lines;
}
