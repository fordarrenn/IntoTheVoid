using System.Collections;
using UnityEngine;

/// <summary>
/// Shows the Level 2 title UI on load, delegating rendering & audio to LevelIntroOverlay.
/// Preserves class name and serialized fields for Level_02.unity compatibility.
/// </summary>
public class Level2Intro : MonoBehaviour
{
    [Header("Optional ScriptableObject Config")]
    [SerializeField] private LevelIntroConfigSO config;

    [Header("Level Sting (fallback if Config is empty)")]
    [SerializeField] private AudioClip chainNoise;
    [SerializeField] private string levelTitle = "LEVEL 2\nTHE CHAIN";
    [SerializeField] private float titleDisplayDuration = 3f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float extraTitleDuration = 2f;

    private IEnumerator Start()
    {
        if (config != null)
        {
            yield return LevelIntroOverlay.PlayRoutine(this, config, "Level2IntroSting");
            yield break;
        }

        ResolveClips();
        yield return LevelIntroOverlay.PlayRoutine(
            this,
            levelTitle,
            chainNoise,
            titleDisplayDuration,
            fadeInDuration,
            extraTitleDuration,
            "Level2IntroSting");
    }

    private void ResolveClips()
    {
        if (chainNoise != null) return;
        chainNoise = Resources.Load<AudioClip>("Audio/SFX/chain_noise") ?? Resources.Load<AudioClip>("Audio/chain_noise");
#if UNITY_EDITOR
        if (chainNoise == null)
            chainNoise = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/chain_noise.MP3")
                         ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/chain_noise.MP3");
#endif
    }
}
