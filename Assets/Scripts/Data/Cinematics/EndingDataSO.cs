using UnityEngine;

/// <summary>
/// Data-driven ScriptableObject holding an ending's title, per-screen paragraphs, and final end card.
/// </summary>
[CreateAssetMenu(fileName = "EndingData", menuName = "Game/Cinematics/Ending Data")]
public class EndingDataSO : ScriptableObject
{
    [TextArea(2, 3)]
    public string endingTitle = "THE END";

    [TextArea(2, 5)]
    public string[] paragraphs;

    public string finalEndCardText = "THE END.";
    public float finalEndCardDuration = 3.0f;

    [Header("Audio")]
    public AudioClip endingMusic;
    [Range(0f, 1f)]
    public float endingMusicVolume = 0.7f;
}
