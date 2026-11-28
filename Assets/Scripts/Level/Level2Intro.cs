using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// This component shows the level title UI when Level_02 loads using HorrorUI (same as ElevatorInteractable).
public class Level2Intro : MonoBehaviour
{
    [Header("Level Sting")]
    [SerializeField] private AudioClip chainNoise;
    [SerializeField] private string levelTitle = "LEVEL 2\nTHE CHAIN";
    [SerializeField] private float titleDisplayDuration = 3f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float extraTitleDuration = 2f;

    private Canvas _stingCanvas;
    private Image _black;
    private TextMeshProUGUI _title;

    private void Start()
    {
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

        // Play chain noise in parallel while UI is shown for titleDisplayDuration (3s)
        yield return LoadClip(chainNoise);
        StartCoroutine(PlayThrough(chainNoise, 1f));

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

        _stingCanvas = HorrorUI.Overlay("Level2IntroSting", 320);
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
        if (chainNoise == null)
            chainNoise = Resources.Load<AudioClip>("Audio/SFX/chain_noise") ?? Resources.Load<AudioClip>("Audio/chain_noise");

#if UNITY_EDITOR
        if (chainNoise == null)
            chainNoise = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/chain_noise.MP3")
                         ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/chain_noise.MP3");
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

        var go = new GameObject("Level2IntroSFX");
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
