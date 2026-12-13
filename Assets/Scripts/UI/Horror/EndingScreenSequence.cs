using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Full-screen HorrorUI epilogue sequence: fades to black, displays one paragraph per screen
/// with a crisp mechanical "tack" SFX on each screen, shows the ending title card,
/// rolls the credits + UMN logo, then returns to Main_menu.
/// </summary>
public class EndingScreenSequence : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    [Header("Audio ('Tack' / Keyboard Click)")]
    [SerializeField] private AudioClip tackSfx;
    [Range(0f, 1f)][SerializeField] private float tackVolume = 0.9f;

    [Header("Timing")]
    [SerializeField] private float fadeToBlackDuration = 1.2f;
    [SerializeField] private float paragraphFadeIn = 0f;
    [SerializeField] private float paragraphDisplayDuration = 4.0f;
    [SerializeField] private bool autoScaleDuration = true;
    [SerializeField] private float baseParagraphSeconds = 2.2f;
    [SerializeField] private float secondsPerWord = 0.16f;
    [SerializeField] private float minParagraphSeconds = 3.5f;
    [SerializeField] private float maxParagraphSeconds = 7.5f;
    [SerializeField] private float minHoldDuration = 0.55f;
    [SerializeField] private float paragraphFadeOut = 0f;
    [SerializeField] private float betweenParagraphDelay = 0.12f;
    [SerializeField] private float titleHoldDuration = 3.5f;

    [Header("Final End Card")]
    [SerializeField] private string finalEndCardText = "THE END.";
    [SerializeField] private float finalEndCardDuration = 3.0f;

    [Header("Credits")]
    [SerializeField] private bool showCredits = true;
    [SerializeField] private string creditsHeaderText = "CREDITS";
    [SerializeField] private Texture2D creditsLogo;
    [SerializeField] private float creditsScrollSpeed = 115f;
    [SerializeField] private float creditsLogoDuration = 3.5f;
    [SerializeField] private HorrorCreditsView.CreditEntry[] creditEntries = HorrorCreditsView.CreateDefaultEntries();
    [SerializeField] private AudioClip creditsMusic;
    [Range(0f, 1f)]
    [SerializeField] private float creditsMusicVolume = 0.7f;
    [SerializeField] private float creditsMusicFadeOut = 0.8f;

    [Header("Navigation")]
    [SerializeField] private string mainMenuSceneName = "Main_menu";

    [Header("Preview / Standalone Test")]
    [SerializeField] private bool playOnStart = false;
    [SerializeField] private string previewTitle = "THE END";
    [TextArea(2, 4)]
    [SerializeField] private string[] previewParagraphs = new[]
    {
        "You took a step forward, and the cold night air swallowed the sound of your breathing.",
        "Behind you, the stairwell door clicked shut one last time."
    };

    private Canvas _canvas;
    private Image _black;
    private TextMeshProUGUI _bodyText;
    private TextMeshProUGUI _titleText;
    private TextMeshProUGUI _hintText;
    private AudioSource _sfxSource;
    private AudioSource _creditsMusicSource;
    private AudioClip _proceduralTack;
    private Coroutine _activeRoutine;

    private void Start()
    {
        if (playOnStart)
            PlayEnding(previewTitle, previewParagraphs);
    }

    private void OnDestroy()
    {
        if (_activeRoutine != null)
        {
            IsActive = false;
            GameEvents.IsInputBlocked = false;
            GameEvents.UIBlockingInput?.Invoke(false);
        }

        StopCreditsMusicImmediate();

        if (_proceduralTack != null)
            Destroy(_proceduralTack);
    }

    [ContextMenu("Preview Ending Sequence")]
    public void PreviewFromContextMenu()
    {
        if (Application.isPlaying)
            PlayEnding(previewTitle, previewParagraphs);
    }

    public void PlayEnding(EndingDataSO data, Action onComplete = null, AudioClip fallbackMusic = null)
    {
        if (data == null) return;
        if (!string.IsNullOrWhiteSpace(data.finalEndCardText))
            finalEndCardText = data.finalEndCardText;
        if (data.finalEndCardDuration > 0f)
            finalEndCardDuration = data.finalEndCardDuration;

        AudioClip music = data.endingMusic != null ? data.endingMusic : fallbackMusic;
        float vol = music != null ? data.endingMusicVolume : -1f;
        PlayEnding(data.endingTitle, data.paragraphs, onComplete, music, vol);
    }

    public void PlayEnding(string endingTitle, string[] paragraphs, Action onComplete = null)
    {
        PlayEnding(endingTitle, paragraphs, onComplete, null, -1f);
    }

    public void PlayEnding(string endingTitle, string[] paragraphs, Action onComplete, AudioClip endingMusicOverride, float musicVolumeOverride = -1f)
    {
        if (_activeRoutine != null)
            StopCoroutine(_activeRoutine);

        StopCreditsMusicImmediate();
        _activeRoutine = StartCoroutine(SequenceRoutine(endingTitle, paragraphs, onComplete, endingMusicOverride, musicVolumeOverride));
    }

    private IEnumerator SequenceRoutine(string endingTitle, string[] paragraphs, Action onComplete, AudioClip endingMusicOverride, float musicVolumeOverride)
    {
        IsActive = true;
        GameEvents.IsInputBlocked = true;
        GameEvents.UIBlockingInput?.Invoke(true);

        if (PlayerDeath.Instance != null)
            PlayerDeath.Instance.IsInvulnerable = true;

        ResolveTackClip();
        AudioUtility.EnsureActiveListener();
        EnsureAudioSource();
        EnsureUI();

        var bg = HorrorUI.Bg;
        var ink = HorrorUI.Active;
        var dim = HorrorUI.Dim;

        _black.color = new Color(bg.r, bg.g, bg.b, 0f);
        _black.raycastTarget = true;
        _bodyText.color = new Color(ink.r, ink.g, ink.b, 0f);
        _titleText.color = new Color(ink.r, ink.g, ink.b, 0f);
        _hintText.text = "SPACE / CLICK";
        _hintText.color = new Color(dim.r, dim.g, dim.b, 0f);

        // Start ending song right away and mute rooftop rain as soon as it plays
        yield return StartEndingMusicRoutine(endingMusicOverride, musicVolumeOverride);

        // 1. Fade to black
        yield return FadeImage(_black, 0f, bg.a, fadeToBlackDuration, bg);

        // 2. Show each paragraph on its own screen with a crisp "tack" SFX
        if (paragraphs != null)
        {
            _hintText.color = dim;
            for (int i = 0; i < paragraphs.Length; i++)
            {
                string line = paragraphs[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                _bodyText.text = line;
                PlayTack();

                float holdDur = ComputeParagraphDuration(line);
                if (paragraphFadeIn <= 0.01f)
                    _bodyText.color = ink;
                else
                    yield return FadeText(_bodyText, 0f, ink.a, paragraphFadeIn, ink);

                yield return WaitForAdvance(holdDur, minHoldDuration);
                if (paragraphFadeOut <= 0.01f)
                    _bodyText.color = new Color(ink.r, ink.g, ink.b, 0f);
                else
                    yield return FadeText(_bodyText, ink.a, 0f, paragraphFadeOut, ink);

                if (betweenParagraphDelay > 0f)
                    yield return new WaitForSecondsRealtime(betweenParagraphDelay);
            }
        }

        // 3. Ending title card
        _hintText.color = new Color(dim.r, dim.g, dim.b, 0f);
        if (!string.IsNullOrWhiteSpace(endingTitle))
        {
            _titleText.text = endingTitle;
            PlayTack();
            if (paragraphFadeIn <= 0.01f)
                _titleText.color = ink;
            else
                yield return FadeText(_titleText, 0f, ink.a, paragraphFadeIn, ink);

            yield return WaitForAdvance(titleHoldDuration, minHoldDuration);
            if (paragraphFadeOut <= 0.01f)
                _titleText.color = new Color(ink.r, ink.g, ink.b, 0f);
            else
                yield return FadeText(_titleText, ink.a, 0f, paragraphFadeOut, ink);

            if (betweenParagraphDelay > 0f)
                yield return new WaitForSecondsRealtime(betweenParagraphDelay);
        }

        // 4. Final "THE END." card
        if (!string.IsNullOrWhiteSpace(finalEndCardText))
        {
            _titleText.text = finalEndCardText;
            PlayTack();
            if (paragraphFadeIn <= 0.01f)
                _titleText.color = ink;
            else
                yield return FadeText(_titleText, 0f, ink.a, paragraphFadeIn, ink);

            yield return WaitForAdvance(finalEndCardDuration, minHoldDuration);
            if (paragraphFadeOut <= 0.01f)
                _titleText.color = new Color(ink.r, ink.g, ink.b, 0f);
            else
                yield return FadeText(_titleText, ink.a, 0f, 0.55f, ink);
        }

        // 5. Credits roll + UMN logo
        if (showCredits)
            yield return PlayCreditsRoutine();
        else
            yield return FadeOutCreditsMusicRoutine();

        // 6. Clean up & return to Main_menu (or invoke callback)
        IsActive = false;
        GameEvents.IsInputBlocked = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (_canvas != null)
            Destroy(_canvas.gameObject);

        _activeRoutine = null;

        if (onComplete != null)
            onComplete.Invoke();
        else if (!string.IsNullOrEmpty(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
    }

    private void EnsureUI()
    {
        if (_canvas != null) return;

        _canvas = HorrorUI.Overlay("EndingScreenCanvas", 360);
        var bg = HorrorUI.Bg;
        _black = HorrorUI.Image(_canvas.transform, "Background", new Color(bg.r, bg.g, bg.b, 0f), true);

        // Wrapped paragraph container (centered, clean reading width)
        var bodyGo = new GameObject("ParagraphContainer", typeof(RectTransform));
        var bodyRt = HorrorUI.Sized(bodyGo, _canvas.transform, new Vector2(1160f, 420f));
        bodyRt.anchorMin = bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRt.anchoredPosition = new Vector2(0f, 16f);

        _bodyText = HorrorUI.Label(
            bodyGo.transform,
            "Paragraph",
            "",
            28f,
            new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0f),
            TextAlignmentOptions.Center,
            3f);
        _bodyText.enableWordWrapping = true;
        _bodyText.lineSpacing = 14f;

        _titleText = HorrorUI.Label(
            _canvas.transform,
            "EndingTitle",
            "",
            34f,
            new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0f),
            TextAlignmentOptions.Center,
            12f);

        _hintText = HorrorUI.Label(
            _canvas.transform,
            "AdvanceHint",
            "SPACE / CLICK",
            14f,
            new Color(HorrorUI.Dim.r, HorrorUI.Dim.g, HorrorUI.Dim.b, 0f),
            TextAlignmentOptions.Center,
            6f,
            stretch: false);
        var hintRt = _hintText.rectTransform;
        hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0.08f);
        hintRt.sizeDelta = new Vector2(680f, 36f);
        hintRt.anchoredPosition = Vector2.zero;
    }

    private float ComputeParagraphDuration(string line)
    {
        if (!autoScaleDuration || string.IsNullOrWhiteSpace(line))
            return paragraphDisplayDuration;

        int words = line.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
        return Mathf.Clamp(baseParagraphSeconds + words * secondsPerWord, minParagraphSeconds, maxParagraphSeconds);
    }

    private IEnumerator WaitForAdvance(float maxDuration, float minHold)
    {
        float elapsed = 0f;
        while (elapsed < maxDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= minHold && AdvancePressed())
                yield break;
            yield return null;
        }
    }

    private static bool AdvancePressed()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            return true;

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            return true;

        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
    }

    private static bool SkipCreditsPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame)
            return true;

        return Input.GetKeyDown(KeyCode.Space);
    }

    private IEnumerator PlayCreditsRoutine()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        if (_creditsMusicSource == null || !_creditsMusicSource.isPlaying)
            yield return StartEndingMusicRoutine();

        var entries = (creditEntries != null && creditEntries.Length > 0)
            ? creditEntries
            : HorrorCreditsView.CreateDefaultEntries();

        var dim = HorrorUI.Dim;
        _hintText.text = "PRESS SPACE TO SKIP";
        _hintText.color = dim;
        PlayTack();

        var viewportGo = new GameObject("CreditsViewport", typeof(RectTransform), typeof(RectMask2D));
        var viewportRt = viewportGo.GetComponent<RectTransform>();
        viewportRt.SetParent(_canvas.transform, false);
        viewportRt.anchorMin = new Vector2(0.10f, 0.14f);
        viewportRt.anchorMax = new Vector2(0.90f, 0.92f);
        viewportRt.offsetMin = Vector2.zero;
        viewportRt.offsetMax = Vector2.zero;
        viewportRt.localScale = Vector3.one;

        RectTransform contentRt = BuildCreditsStack(viewportRt, entries);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(viewportRt);
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);

        float viewportHeight = viewportRt.rect.height > 1f ? viewportRt.rect.height : 840f;
        float contentHeight = contentRt.rect.height > 1f ? contentRt.rect.height : 900f;
        float startY = -viewportHeight * 0.5f;
        float endY = viewportHeight * 0.5f + contentHeight;
        float speed = Mathf.Max(20f, creditsScrollSpeed);

        contentRt.anchoredPosition = new Vector2(0f, startY);

        bool skipped = false;
        float elapsed = 0f;
        float y = startY;
        while (y < endY)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            y += speed * dt;
            contentRt.anchoredPosition = new Vector2(0f, y);

            if (elapsed >= minHoldDuration && SkipCreditsPressed())
            {
                skipped = true;
                break;
            }

            yield return null;
        }

        Destroy(viewportGo);
        if (!skipped)
            yield return ShowCreditsLogoRoutine();
        _hintText.color = new Color(dim.r, dim.g, dim.b, 0f);
        yield return FadeOutCreditsMusicRoutine();
    }

    private RectTransform BuildCreditsStack(RectTransform viewportRt, HorrorCreditsView.CreditEntry[] entries)
    {
        var contentGo = new GameObject("CreditsContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.SetParent(viewportRt, false);
        contentRt.anchorMin = new Vector2(0.5f, 0.5f);
        contentRt.anchorMax = new Vector2(0.5f, 0.5f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = new Vector2(1100f, 0f);
        contentRt.localScale = Vector3.one;

        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 46f;
        vlg.padding = new RectOffset(20, 20, 20, 40);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (!string.IsNullOrWhiteSpace(creditsHeaderText))
        {
            var header = HorrorUI.Label(
                contentRt,
                "CreditsHeader",
                creditsHeaderText,
                38f,
                HorrorUI.Active,
                TextAlignmentOptions.Center,
                14f,
                stretch: false);
            header.fontWeight = FontWeight.SemiBold;
            header.textWrappingMode = TextWrappingModes.Normal;
            header.margin = new Vector4(0f, 0f, 0f, 18f);
        }

        for (int i = 0; i < entries.Length; i++)
            AddCreditsEntryBlock(contentRt, entries[i], i);

        return contentRt;
    }

    private static void AddCreditsEntryBlock(RectTransform parent, HorrorCreditsView.CreditEntry entry, int index)
    {
        var blockGo = new GameObject($"CreditEntry_{index}", typeof(RectTransform), typeof(VerticalLayoutGroup));
        blockGo.transform.SetParent(parent, false);

        var vlg = blockGo.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        if (!string.IsNullOrWhiteSpace(entry.memberName))
        {
            var nameTmp = HorrorUI.Label(
                blockGo.transform,
                "MemberName",
                entry.memberName,
                30f,
                HorrorUI.Active,
                TextAlignmentOptions.Center,
                4f,
                stretch: false);
            nameTmp.fontWeight = FontWeight.SemiBold;
            nameTmp.textWrappingMode = TextWrappingModes.Normal;
        }

        if (!string.IsNullOrWhiteSpace(entry.roles))
        {
            var rolesTmp = HorrorUI.Label(
                blockGo.transform,
                "Roles",
                entry.roles,
                22f,
                HorrorUI.Muted,
                TextAlignmentOptions.Center,
                2f,
                stretch: false);
            rolesTmp.textWrappingMode = TextWrappingModes.Normal;
            rolesTmp.lineSpacing = 10f;
        }
    }

    private IEnumerator ShowCreditsLogoRoutine()
    {
        Texture2D logo = HorrorCreditsView.LoadUmnLogo(creditsLogo);
        GameObject rootGo = HorrorCreditsView.CreateLogoCard(_canvas.transform, logo, 320f, 28f);
        CanvasGroup group = null;

        if (rootGo != null)
        {
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchoredPosition = new Vector2(0f, 16f);

            group = rootGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            PlayTack();
            yield return FadeCanvasGroup(group, 0f, 1f, 0.55f);
        }

        // Keep credits screen active until the ending song finishes playing, or Space is pressed to skip.
        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= minHoldDuration && SkipCreditsPressed())
                break;

            bool songPlaying = _creditsMusicSource != null && _creditsMusicSource.isPlaying;
            if (!songPlaying && elapsed >= creditsLogoDuration)
                break;

            yield return null;
        }

        if (rootGo != null)
        {
            yield return FadeCanvasGroup(group, 1f, 0f, 0.55f);
            Destroy(rootGo);
        }
    }

    private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        float t = 0f;
        float safe = Mathf.Max(0.01f, duration);
        while (t < safe)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / safe));
            yield return null;
        }
        group.alpha = to;
    }

    private static IEnumerator FadeImage(Image img, float from, float to, float duration, Color baseColor)
    {
        float t = 0f;
        float safe = Mathf.Max(0.01f, duration);
        while (t < safe)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / safe));
            img.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
            yield return null;
        }
        img.color = new Color(baseColor.r, baseColor.g, baseColor.b, to);
    }

    private static IEnumerator FadeText(TextMeshProUGUI tmp, float from, float to, float duration, Color baseColor)
    {
        float t = 0f;
        float safe = Mathf.Max(0.01f, duration);
        while (t < safe)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / safe));
            tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
            yield return null;
        }
        tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, to);
    }

    private void ResolveTackClip()
    {
        if (tackSfx != null) return;

        tackSfx = AudioUtility.LoadClip("ending_tack_sfx")
                  ?? AudioUtility.LoadClip("click_sfx")
                  ?? AudioUtility.LoadClip("menu_click_sfx");

        if (tackSfx == null)
        {
            _proceduralTack = CreateProceduralTackClip();
            tackSfx = _proceduralTack;
        }
        else if (tackSfx.loadState != AudioDataLoadState.Loaded)
        {
            tackSfx.LoadAudioData();
        }
    }

    private void EnsureAudioSource()
    {
        if (_sfxSource != null) return;

        var go = new GameObject("EndingTackAudio");
        go.transform.SetParent(transform, false);
        _sfxSource = go.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.ignoreListenerPause = true;
        _sfxSource.loop = false;
        _sfxSource.spatialBlend = 0f;
        _sfxSource.dopplerLevel = 0f;
    }

    private void PlayTack()
    {
        if (tackSfx == null || _sfxSource == null) return;
        _sfxSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
        _sfxSource.PlayOneShot(tackSfx, tackVolume);
    }

    private IEnumerator StartEndingMusicRoutine(AudioClip endingMusicOverride = null, float musicVolumeOverride = -1f)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopMusic();

        AudioClip clip = endingMusicOverride != null
            ? endingMusicOverride
            : (creditsMusic != null ? creditsMusic : AudioUtility.LoadClip("Distorted Hotel"));
        if (clip == null)
            yield break;

        yield return AudioUtility.LoadClipRoutine(clip);
        if (clip.loadState != AudioDataLoadState.Loaded)
            yield break;

        EnsureCreditsMusicSource();
        _creditsMusicSource.loop = false;
        _creditsMusicSource.clip = clip;
        _creditsMusicSource.volume = musicVolumeOverride >= 0f ? musicVolumeOverride : creditsMusicVolume;
        RooftopIntroSequence.MuteRainAmbience();
        _creditsMusicSource.Play();
    }

    private IEnumerator FadeOutCreditsMusicRoutine()
    {
        if (_creditsMusicSource == null || !_creditsMusicSource.isPlaying)
        {
            StopCreditsMusicImmediate();
            yield break;
        }

        float startVol = _creditsMusicSource.volume;
        float duration = Mathf.Max(0.05f, creditsMusicFadeOut);
        float t = 0f;
        while (t < duration && _creditsMusicSource != null)
        {
            t += Time.unscaledDeltaTime;
            _creditsMusicSource.volume = Mathf.Lerp(startVol, 0f, Mathf.Clamp01(t / duration));
            yield return null;
        }

        StopCreditsMusicImmediate();
    }

    private void EnsureCreditsMusicSource()
    {
        if (_creditsMusicSource != null) return;

        var go = new GameObject("CreditsMusicAudio");
        go.transform.SetParent(transform, false);
        _creditsMusicSource = go.AddComponent<AudioSource>();
        _creditsMusicSource.playOnAwake = false;
        _creditsMusicSource.ignoreListenerPause = true;
        _creditsMusicSource.loop = false;
        _creditsMusicSource.spatialBlend = 0f;
        _creditsMusicSource.dopplerLevel = 0f;
    }

    private void StopCreditsMusicImmediate()
    {
        if (_creditsMusicSource == null) return;
        _creditsMusicSource.Stop();
        Destroy(_creditsMusicSource.gameObject);
        _creditsMusicSource = null;
    }

    private static AudioClip CreateProceduralTackClip()
    {
        const int sampleRate = 44100;
        const int length = 1100; // ~25ms crisp mechanical click
        var samples = new float[length];
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 210f);
            float body = Mathf.Sin(2f * Mathf.PI * 1350f * t) * 0.55f;
            float snap = Mathf.Sin(2f * Mathf.PI * 3100f * t) * 0.45f;
            samples[i] = (body + snap) * env;
        }

        var clip = AudioClip.Create("ProceduralTack", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
