using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reusable HorrorUI level intro sting runner (DRY/SRP).
/// Plays any LevelIntroConfigSO or inline parameters with AudioUtility,
/// and auto-initializes for Level_02 / Lobby if not placed in the scene.
/// </summary>
public class LevelIntroOverlay : MonoBehaviour
{
    [SerializeField] private LevelIntroConfigSO config;

    private static LevelIntroOverlay _activeInstance;
    private static Canvas _activeCanvas;
    private static int _activePlayId;
    private static string _pendingConfigPath;
    private static bool _suppressNextSceneIntro;
    private bool _started = false;

    public static void SetPendingConfig(string resourcePath)
    {
        _pendingConfigPath = resourcePath;
        _suppressNextSceneIntro = false;
    }

    public static void SuppressNextIntro()
    {
        _pendingConfigPath = null;
        _suppressNextSceneIntro = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsureOnSceneLoad()
    {
        EnsureForScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += (scene, mode) => EnsureForScene(scene.name);
    }

    private static void EnsureForScene(string sceneName)
    {
        if (_suppressNextSceneIntro)
        {
            _suppressNextSceneIntro = false;
            return;
        }

        string overridePath = _pendingConfigPath;
        _pendingConfigPath = null;

        string configPath = null;
        if (!string.IsNullOrEmpty(overridePath))
            configPath = overridePath;
        else if (sceneName == "Level_02") configPath = "Data/Intro_Level02";
        else if (sceneName == "Lobby") configPath = "Data/Intro_Lobby";
        else return;

        var cfg = Resources.Load<LevelIntroConfigSO>(configPath);
        if (cfg == null) return;

        var existing = FindAnyObjectByType<LevelIntroOverlay>();
        if (existing != null)
        {
            if (!string.IsNullOrEmpty(overridePath))
                existing.config = cfg;
            return;
        }

        var go = new GameObject($"LevelIntroOverlay_{sceneName}");
        var overlay = go.AddComponent<LevelIntroOverlay>();
        overlay.config = cfg;
    }

    private void Awake()
    {
        if (_activeInstance != null && _activeInstance != this)
        {
            enabled = false;
            return;
        }
        _activeInstance = this;
    }

    private void OnDestroy()
    {
        if (_activeInstance == this)
            _activeInstance = null;
    }

    private void Start()
    {
        if (_started || _activeInstance != this) return;
        _started = true;

        if (_suppressNextSceneIntro)
        {
            _suppressNextSceneIntro = false;
            return;
        }

        if (!string.IsNullOrEmpty(_pendingConfigPath))
        {
            var overrideCfg = Resources.Load<LevelIntroConfigSO>(_pendingConfigPath);
            _pendingConfigPath = null;
            if (overrideCfg != null)
                config = overrideCfg;
        }

        if (config == null)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Level_02") config = Resources.Load<LevelIntroConfigSO>("Data/Intro_Level02");
            else if (sceneName == "Lobby") config = Resources.Load<LevelIntroConfigSO>("Data/Intro_Lobby");
        }

        if (config != null)
            StartCoroutine(PlayRoutine(this, config, $"{SceneManager.GetActiveScene().name}IntroSting"));
    }

    public static IEnumerator PlayRoutine(
        MonoBehaviour host,
        LevelIntroConfigSO cfg,
        string canvasName = "LevelIntroSting")
    {
        if (cfg == null) yield break;

        AudioClip sfx = cfg.introSfx;
        if (sfx == null)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Level_02") sfx = AudioUtility.LoadClip("chain_noise");
            else if (sceneName == "Lobby") sfx = AudioUtility.LoadClip("lobby_transition_sfx");
        }

        yield return PlayRoutine(
            host,
            cfg.levelTitle,
            sfx,
            cfg.titleDisplayDuration,
            cfg.fadeInDuration,
            cfg.extraTitleDuration,
            canvasName);
    }

    public static IEnumerator PlayRoutine(
        MonoBehaviour host,
        string levelTitle,
        AudioClip introSfx,
        float titleDisplayDuration,
        float fadeInDuration,
        float extraTitleDuration,
        string canvasName = "LevelIntroSting")
    {
        int playId = ++_activePlayId;
        if (_activeCanvas != null)
        {
            Object.Destroy(_activeCanvas.gameObject);
            _activeCanvas = null;
        }

        GameEvents.IsInputBlocked = true;
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        AudioUtility.EnsureActiveListener();

        var canvas = HorrorUI.Overlay(canvasName, 320);
        _activeCanvas = canvas;
        var bg = HorrorUI.Bg;
        var ink = HorrorUI.Active;

        var black = HorrorUI.Image(canvas.transform, "Background", bg, true);
        var title = HorrorUI.Label(
            canvas.transform,
            "Title",
            levelTitle,
            30f,
            new Color(ink.r, ink.g, ink.b, 0f),
            TextAlignmentOptions.Center,
            10f);

        float t = 0f;
        const float showDur = 0.45f;
        while (t < showDur)
        {
            if (playId != _activePlayId || canvas == null) yield break;
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / showDur);
            title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }
        if (playId != _activePlayId || canvas == null) yield break;
        title.color = ink;

        if (introSfx != null && host != null)
        {
            yield return AudioUtility.LoadClipRoutine(introSfx);
            if (playId != _activePlayId || canvas == null) yield break;
            host.StartCoroutine(AudioUtility.Play2DThroughRoutine(introSfx, 1f, $"{canvasName}SFX"));
        }

        yield return new WaitForSecondsRealtime(titleDisplayDuration);
        if (playId != _activePlayId || canvas == null) yield break;

        t = 0f;
        float fadeOut = Mathf.Max(0.01f, fadeInDuration);
        while (t < fadeOut)
        {
            if (playId != _activePlayId || canvas == null) yield break;
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeOut);
            black.color = new Color(bg.r, bg.g, bg.b, bg.a * a);
            yield return null;
        }
        if (playId != _activePlayId || canvas == null) yield break;

        black.color = new Color(bg.r, bg.g, bg.b, 0f);
        black.raycastTarget = false;

        GameEvents.IsInputBlocked = false;
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = false;

        yield return new WaitForSecondsRealtime(extraTitleDuration);
        if (playId != _activePlayId || canvas == null) yield break;

        t = 0f;
        const float titleFadeOut = 0.5f;
        while (t < titleFadeOut)
        {
            if (playId != _activePlayId || canvas == null) yield break;
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / titleFadeOut);
            title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }
        if (playId != _activePlayId) yield break;

        title.color = new Color(ink.r, ink.g, ink.b, 0f);
        if (canvas != null)
            Object.Destroy(canvas.gameObject);
        if (_activeCanvas == canvas)
            _activeCanvas = null;
    }
}
