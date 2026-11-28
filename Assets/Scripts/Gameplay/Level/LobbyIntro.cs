using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Shows the Lobby title UI when Lobby loads, delegating rendering & audio to LevelIntroOverlay.
/// Preserves class name and auto-initialization behavior.
/// </summary>
public class LobbyIntro : MonoBehaviour
{
    [Header("Optional ScriptableObject Config")]
    [SerializeField] private LevelIntroConfigSO config;

    [Header("Level Sting (fallback if Config is empty)")]
    [SerializeField] private AudioClip introSfx;
    [SerializeField] private string levelTitle = "LOBBY";
    [SerializeField] private float titleDisplayDuration = 3f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float extraTitleDuration = 2f;

    private static LobbyIntro _instance;
    private bool _started = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name == "Lobby")
            EnsureInScene();

        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name == "Lobby")
                EnsureInScene();
        };
    }

    private static void EnsureInScene()
    {
        if (FindAnyObjectByType<LobbyIntro>() == null)
        {
            var go = new GameObject("LobbyIntro");
            go.AddComponent<LobbyIntro>();
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private IEnumerator Start()
    {
        if (_instance != this || _started) yield break;
        _started = true;

        if (config != null)
        {
            yield return LevelIntroOverlay.PlayRoutine(this, config, "LobbyIntroSting");
            yield break;
        }

        ResolveClips();
        yield return LevelIntroOverlay.PlayRoutine(
            this,
            levelTitle,
            introSfx,
            titleDisplayDuration,
            fadeInDuration,
            extraTitleDuration,
            "LobbyIntroSting");
    }

    private void ResolveClips()
    {
        if (introSfx != null) return;
        introSfx = Resources.Load<AudioClip>("Audio/SFX/lobby_transition_sfx")
                   ?? Resources.Load<AudioClip>("Audio/lobby_transition_sfx");
#if UNITY_EDITOR
        if (introSfx == null)
            introSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/lobby_transition_sfx.mp3")
                       ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/SFX/lobby_transition_sfx.mp3");
#endif
    }
}
