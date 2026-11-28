using UnityEngine;

/// <summary>
/// Data-driven configuration for full-screen HorrorUI level intro overlays.
/// </summary>
[CreateAssetMenu(fileName = "LevelIntroConfig", menuName = "Game/Cinematics/Level Intro Config")]
public class LevelIntroConfigSO : ScriptableObject
{
    [TextArea(2, 4)]
    public string levelTitle = "LEVEL";
    public AudioClip introSfx;
    public float titleDisplayDuration = 3f;
    public float fadeInDuration = 2f;
    public float extraTitleDuration = 2f;
}
