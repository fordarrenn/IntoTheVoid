using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays the RooftopNight HorrorUI intro sequence:
/// 1. Shows "You're being dragged by #####" over a black screen while playing drag SFX.
/// 2. Plays the door-opening SFX at the end of the drag.
/// 3. Slowly fades in looping rain ambience and fades out the black overlay to reveal RooftopNight.
/// </summary>
[DisallowMultipleComponent]
public class RooftopIntroSequence : MonoBehaviour
{
    private const string RooftopSceneName = "RooftopNight";

    public static bool IsIntroPlaying { get; private set; }
    public static bool HasCompletedInCurrentScene { get; private set; }
    public static bool ShouldWaitForIntro =>
        SceneManager.GetActiveScene().name == RooftopSceneName && !HasCompletedInCurrentScene;
    public static event Action IntroFinished;

    [Header("Intro Text")]
    [TextArea(2, 4)]
    [SerializeField] private string introText = "You're being dragged by #####";
    [SerializeField] private float textFontSize = 28f;
    [SerializeField] private float characterSpacing = 4f;

    [Header("Audio Clips (auto-loaded from Resources if empty)")]
    [SerializeField] private AudioClip dragSfx;
    [SerializeField] private AudioClip doorSfx;
    [SerializeField] private AudioClip rainSfx;

    [Header("Audio Volumes")]
    [Range(0f, 2f)]
    [SerializeField] private float dragVolume = 1.8f;
    [SerializeField] private float doorVolume = 0.95f;
    [SerializeField] private float rainTargetVolume = 0.44f;

    [Header("Timings (seconds)")]
    [SerializeField] private float textFadeInDuration = 0.55f;
    [SerializeField] private float dragDuration = 7.5f;
    [SerializeField] private float doorLeadInSeconds = 0.35f;
    [SerializeField] private float rainDelayAfterDoor = 0.35f;
    [SerializeField] private float rainFadeInDuration = 3.5f;
    [SerializeField] private float revealFadeDuration = 2.5f;
    [SerializeField] private float extraTextDuration = 1.2f;
    [SerializeField] private float textFadeOutDuration = 0.6f;

    private static RooftopIntroSequence _activeInstance;
    private bool _started = false;
    private AudioSource _rainSource;
    private Coroutine _rainFadeCoroutine;
    private bool _rainMuted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsureOnSceneLoad()
    {
        EnsureForScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += (scene, _) => EnsureForScene(scene.name);
    }

    private static void EnsureForScene(string sceneName)
    {
        if (sceneName != RooftopSceneName)
        {
            HasCompletedInCurrentScene = false;
            return;
        }

        HasCompletedInCurrentScene = false;
        if (FindAnyObjectByType<RooftopIntroSequence>() != null) return;

        var go = new GameObject("RooftopIntro");
        go.AddComponent<RooftopIntroSequence>();
    }

    private void Awake()
    {
        if (_activeInstance != null && _activeInstance != this)
        {
            enabled = false;
            return;
        }
        _activeInstance = this;
        _rainMuted = false;
        HasCompletedInCurrentScene = false;
    }

    private void OnDestroy()
    {
        if (_activeInstance == this)
        {
            _activeInstance = null;
            IsIntroPlaying = false;
            HasCompletedInCurrentScene = true;
        }
    }

    private void Start()
    {
        if (_started || _activeInstance != this) return;
        _started = true;
        StartCoroutine(PlayIntroRoutine());
    }

    private IEnumerator PlayIntroRoutine()
    {
        IsIntroPlaying = true;
        GameEvents.IsInputBlocked = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        AudioUtility.EnsureActiveListener();

        if (dragSfx == null) dragSfx = AudioUtility.LoadClip("rooftop_drag_sfx");
        if (doorSfx == null) doorSfx = AudioUtility.LoadClip("door_sfx");
        if (rainSfx == null) rainSfx = AudioUtility.LoadClip("rooftop_rain_sfx");

        var canvas = HorrorUI.Overlay("RooftopIntroSting", 320);
        Color bg = HorrorUI.Bg;
        Color ink = HorrorUI.Active;

        Image black = HorrorUI.Image(canvas.transform, "Background", bg, true);
        TMP_Text title = HorrorUI.Label(
            canvas.transform,
            "Title",
            introText,
            textFontSize,
            new Color(ink.r, ink.g, ink.b, 0f),
            TextAlignmentOptions.Center,
            characterSpacing);

        yield return FadeText(title, ink, 0f, ink.a, textFadeInDuration);

        if (dragSfx != null) yield return AudioUtility.LoadClipRoutine(dragSfx);
        if (doorSfx != null) yield return AudioUtility.LoadClipRoutine(doorSfx);
        if (rainSfx != null) yield return AudioUtility.LoadClipRoutine(rainSfx);

        AudioSource dragPrimary = null;
        AudioSource dragBoost = null;
        if (dragSfx != null)
        {
            dragPrimary = CreateLooping2DSource("RooftopDragSFX", dragSfx, Mathf.Clamp01(dragVolume));
            if (dragVolume > 1f)
                dragBoost = CreateLooping2DSource("RooftopDragSFX_Boost", dragSfx, Mathf.Clamp01(dragVolume - 1f));
        }

        float dragWait = Mathf.Max(0.5f, dragDuration - doorLeadInSeconds);
        yield return new WaitForSecondsRealtime(dragWait);

        if (doorSfx != null)
            StartCoroutine(AudioUtility.Play2DThroughRoutine(doorSfx, doorVolume, "RooftopDoorSFX"));

        if (dragPrimary != null)
            StartCoroutine(FadeOutAndDestroySource(dragPrimary, 0.4f));
        if (dragBoost != null)
            StartCoroutine(FadeOutAndDestroySource(dragBoost, 0.4f));

        if (rainDelayAfterDoor > 0f)
            yield return new WaitForSecondsRealtime(rainDelayAfterDoor);

        if (rainSfx != null)
            StartRainAmbienceLoop();

        float fadeOut = Mathf.Max(0.01f, revealFadeDuration);
        float t = 0f;
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeOut);
            black.color = new Color(bg.r, bg.g, bg.b, bg.a * a);
            title.color = new Color(ink.r, ink.g, ink.b, ink.a * a);
            yield return null;
        }

        black.color = new Color(bg.r, bg.g, bg.b, 0f);
        title.color = new Color(ink.r, ink.g, ink.b, 0f);
        black.raycastTarget = false;

        if (canvas != null)
            Destroy(canvas.gameObject);

        GameEvents.IsInputBlocked = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = false;

        IsIntroPlaying = false;
        HasCompletedInCurrentScene = true;
        IntroFinished?.Invoke();
    }

    public static void MuteRainAmbience()
    {
        if (_activeInstance != null)
        {
            _activeInstance.MuteRain();
            return;
        }

        var existing = FindAnyObjectByType<RooftopIntroSequence>();
        if (existing != null)
        {
            existing.MuteRain();
            return;
        }

        var rainGo = GameObject.Find("RooftopRainAmbience");
        if (rainGo != null && rainGo.TryGetComponent<AudioSource>(out var src))
        {
            src.mute = true;
            src.volume = 0f;
            src.Stop();
        }
    }

    public void MuteRain()
    {
        _rainMuted = true;

        if (_rainFadeCoroutine != null)
        {
            StopCoroutine(_rainFadeCoroutine);
            _rainFadeCoroutine = null;
        }

        if (_rainSource != null)
        {
            _rainSource.mute = true;
            _rainSource.volume = 0f;
            _rainSource.Stop();
        }
    }

    private void StartRainAmbienceLoop()
    {
        if (_rainMuted || rainSfx == null) return;

        if (_rainSource == null)
        {
            var ambienceGo = new GameObject("RooftopRainAmbience");
            ambienceGo.transform.SetParent(transform, false);
            _rainSource = ambienceGo.AddComponent<AudioSource>();
        }

        _rainSource.playOnAwake = false;
        _rainSource.ignoreListenerPause = true;
        _rainSource.loop = true;
        _rainSource.spatialBlend = 0f;
        _rainSource.dopplerLevel = 0f;
        _rainSource.mute = false;
        _rainSource.clip = rainSfx;
        _rainSource.volume = 0f;
        _rainSource.Play();

        if (_rainFadeCoroutine != null)
            StopCoroutine(_rainFadeCoroutine);
        _rainFadeCoroutine = StartCoroutine(FadeInRainVolume());
    }

    private IEnumerator FadeInRainVolume()
    {
        float dur = Mathf.Max(0.01f, rainFadeInDuration);
        float t = 0f;
        while (t < dur && _rainSource != null && !_rainMuted)
        {
            t += Time.unscaledDeltaTime;
            _rainSource.volume = Mathf.Lerp(0f, rainTargetVolume, Mathf.Clamp01(t / dur));
            yield return null;
        }

        if (_rainSource != null && !_rainMuted)
            _rainSource.volume = rainTargetVolume;

        _rainFadeCoroutine = null;
    }

    private static IEnumerator FadeText(TMP_Text label, Color baseColor, float fromAlpha, float toAlpha, float duration)
    {
        if (label == null) yield break;
        float dur = Mathf.Max(0.01f, duration);
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(t / dur));
            label.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
            yield return null;
        }
        label.color = new Color(baseColor.r, baseColor.g, baseColor.b, toAlpha);
    }

    private AudioSource CreateLooping2DSource(string objectName, AudioClip clip, float volume)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.ignoreListenerPause = true;
        src.loop = true;
        src.spatialBlend = 0f;
        src.dopplerLevel = 0f;
        src.clip = clip;
        src.volume = volume;
        src.Play();
        return src;
    }

    private static IEnumerator FadeOutAndDestroySource(AudioSource src, float duration)
    {
        if (src == null) yield break;
        float startVol = src.volume;
        float dur = Mathf.Max(0.01f, duration);
        float t = 0f;
        while (t < dur && src != null)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(startVol, 0f, Mathf.Clamp01(t / dur));
            yield return null;
        }
        if (src != null)
            Destroy(src.gameObject);
    }
}
