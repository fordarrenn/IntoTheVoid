using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shows the level/area title UI when Lobby loads using HorrorUI (matching Level2Intro exactly).
public class LobbyIntro : MonoBehaviour
{
    [Header("Level Sting")]
    [SerializeField] private AudioClip introSfx;
    [SerializeField] private string levelTitle = "LOBBY";
    [SerializeField] private float titleDisplayDuration = 3f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float extraTitleDuration = 2f;

    private static LobbyIntro _instance;

    private Canvas _stingCanvas;
    private Image _black;
    private TextMeshProUGUI _title;
    private bool _started = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoInit()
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

    static void EnsureInScene()
    {
        if (Object.FindAnyObjectByType<LobbyIntro>() == null)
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
        EnsureStingUi();
        if (_black != null)
            _black.color = HorrorUI.Bg;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void Start()
    {
        if (_instance != this || _started) return;
        _started = true;
        StartCoroutine(IntroRoutine());
    }

    private IEnumerator IntroRoutine()
    {
        GameEvents.UIBlockingInput?.Invoke(true);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        ResolveClips();
        EnsureListener();

        EnsureStingUi();
        var bg = HorrorUI.Bg;
        var ink = HorrorUI.Active;

        // Start fully black with title shown immediately (or fade in title quickly)
        _black.color = bg;
        _title.text = levelTitle;

        float t = 0f;
        float showDur = 0.45f;
        while (t < showDur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / showDur);
            _title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }
        _title.color = ink;

        // Play intro SFX if available while UI is shown for titleDisplayDuration (3s)
        if (introSfx != null)
        {
            yield return LoadClip(introSfx);
            StartCoroutine(PlayThrough(introSfx, 1f));
        }

        yield return new WaitForSecondsRealtime(titleDisplayDuration);

        // Fade out black background into the scene (2s), while keeping title visible
        t = 0f;
        float fadeOut = Mathf.Max(0.01f, fadeInDuration);
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeOut);
            _black.color = new Color(bg.r, bg.g, bg.b, bg.a * a);
            yield return null;
        }

        _black.color = new Color(bg.r, bg.g, bg.b, 0f);
        _black.raycastTarget = false;

        // Unblock player input once the black screen has faded out
        GameEvents.UIBlockingInput?.Invoke(false);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = false;

        // Keep the level title text visible for extraTitleDuration (2 seconds) longer
        yield return new WaitForSecondsRealtime(extraTitleDuration);

        // Smoothly fade out the title text
        t = 0f;
        float titleFadeOut = 0.5f;
        while (t < titleFadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / titleFadeOut);
            _title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }

        _title.color = new Color(ink.r, ink.g, ink.b, 0f);

        if (_stingCanvas != null)
            Destroy(_stingCanvas.gameObject);
    }

    void EnsureStingUi()
    {
        if (_stingCanvas != null) return;

        _stingCanvas = HorrorUI.Overlay("LobbyIntroSting", 320);
        var bg = HorrorUI.Bg;
        _black = HorrorUI.Image(_stingCanvas.transform, "Background", bg, true);
        _title = HorrorUI.Label(
            _stingCanvas.transform,
            "Title",
            levelTitle,
            30f,
            new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0f),
            TextAlignmentOptions.Center,
            10f);
    }

    void ResolveClips()
    {
        if (introSfx == null)
            introSfx = Resources.Load<AudioClip>("Audio/SFX/lobby_transition_sfx") ?? Resources.Load<AudioClip>("Audio/lobby_transition_sfx");

#if UNITY_EDITOR
        if (introSfx == null)
            introSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/lobby_transition_sfx.mp3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/SFX/lobby_transition_sfx.mp3");
#endif
    }

    static IEnumerator LoadClip(AudioClip clip)
    {
        if (clip == null || clip.loadState == AudioDataLoadState.Loaded) yield break;
        clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading)
            yield return null;
    }

    IEnumerator PlayThrough(AudioClip clip, float volume)
    {
        if (clip == null) yield break;

        var go = new GameObject("LobbyIntroSFX");
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.ignoreListenerPause = true;
        src.loop = false;
        src.volume = volume;
        src.clip = clip;
        src.spatialBlend = 0f;
        src.dopplerLevel = 0f;
        src.Play();

        bool started = false;
        float silent = 0f;
        while (src != null)
        {
            if (src.isPlaying)
                started = true;
            else if (started)
                break;
            else
            {
                silent += Time.unscaledDeltaTime;
                if (silent > 1.5f)
                    break;
            }
            yield return null;
        }

        if (src != null)
            Destroy(src.gameObject);
    }

    static void EnsureListener()
    {
        Camera cam = CameraSwitcher.Current;
        if (cam == null || !cam.isActiveAndEnabled)
            cam = Camera.main;

        if (cam == null || !cam.isActiveAndEnabled)
        {
            var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].enabled)
                {
                    cam = cams[i];
                    break;
                }
            }
        }

        if (cam == null) return;

        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var keep = cam.GetComponent<AudioListener>();
        if (keep == null)
            keep = cam.gameObject.AddComponent<AudioListener>();

        for (int i = 0; i < listeners.Length; i++)
        {
            if (listeners[i] != null && listeners[i] != keep)
                listeners[i].enabled = false;
        }

        keep.enabled = true;
    }
}
