using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Handles both:
/// 1) Modal document/letter dialogs (centered HorrorUI window, [E] or ESC to close, unlocks mouse)
/// 2) Subtitle-style inner monologue (bottom 24px text, no background, timed auto-advance)
/// </summary>
public class PopupUI : MonoBehaviour
{
    public static PopupUI Instance { get; private set; }

    /// <summary>True while the centered modal document/letter window is actively open.</summary>
    public static bool IsOpen { get; private set; }

    [Header("Inner Dialogue / Subtitle Settings")]
    [Tooltip("Default duration to show subtitles when no duration is specified.")]
    [SerializeField] float holdDuration = 2.5f;

    [Tooltip("Small gap between consecutive subtitles in a queue.")]
    [SerializeField] float gapBetweenSubtitles = 0.15f;

    [Tooltip("Distance from the bottom of the subtitle text to the bottom edge of the screen (in pixels).")]
    [SerializeField] float bottomMargin = 30f;

    [Tooltip("Horizontal padding from left/right screen edges for subtitle wrapping.")]
    [SerializeField] float horizontalPadding = 48f;

    [SerializeField] int fontSize = 24;

    [Tooltip("Draw a solid outline around dialog text.")]
    [SerializeField] bool enableTextOutline = true;

    [Tooltip("Thickness of the text outline in pixels.")]
    [SerializeField] float outlineThickness = 2f;

    [Tooltip("Color of the text outline.")]
    [SerializeField] Color outlineColor = Color.black;

    [Tooltip("Subtle drop shadow for legibility without a background bar.")]
    [SerializeField] bool enableTextShadow = false;

    // ── Modal UI Components (Letter / Document Window) ──
    private Canvas _canvas;
    private CanvasGroup _windowGroup;
    private RectTransform _winRt;
    private TMP_Text _titleText;
    private TMP_Text _bodyText;
    private LayoutElement _bodyTextLayout;

    private readonly Queue<(string title, string body)> _modalQueue = new();
    private bool _showingModal = false;
    private int _openFrame = -1;
    private float _openTime = 0f;

    // ── Subtitle / Inner Dialogue Queue ──
    private string _currentSubtitle = "";
    private bool _showingSubtitle = false;
    private readonly Queue<(string body, float duration)> _subtitleQueue = new();
    private Coroutine _subtitleCoroutine;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsOpen = false;

        GameEvents.ShowPopup += OnShowPopup;
        GameEvents.ShowPopupWithDuration += OnShowPopupWithDuration;

        BuildModalUI();
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= OnShowPopup;
        GameEvents.ShowPopupWithDuration -= OnShowPopupWithDuration;

        if (IsOpen) CleanupModal();
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;

        // Prevent closing on the exact frame it was opened by the player pressing [E] or during grace period
        if (Time.frameCount <= _openFrame + 1 || (Time.unscaledTime - _openTime) < 0.35f) return;

        var kb = Keyboard.current;
        bool closePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                            || Input.GetKeyDown(KeyCode.E)
                            || Input.GetKeyDown(KeyCode.Escape);

        if (closePressed) CloseModalWindow();
    }

    // ── Routing ───────────────────────────────────────────────────────────────

    void OnShowPopup(string title, string body)
    {
        // 1. If title is blank, or is "Locked", treat as player inner dialogue
        if (string.IsNullOrWhiteSpace(title) || title.Equals("Locked", System.StringComparison.OrdinalIgnoreCase))
        {
            EnqueueSubtitle(body, holdDuration);
        }
        // 2. If item is a key, show inner dialogue as requested:
        else if (title.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (body != null && body.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 && title.Equals("Item Acquired", System.StringComparison.OrdinalIgnoreCase)))
        {
            EnqueueSubtitle("This must be the key", 2.4f);
            EnqueueSubtitle("I should head back to the elevator.", 2.8f);
        }
        else
        {
            // Titled popups (e.g. "Letter", "Document") open the centered modal window
            EnqueueModal(title, body);
        }
    }

    void OnShowPopupWithDuration(string title, string body, float duration)
    {
        float dur = duration > 0f ? duration : holdDuration;
        string text = string.IsNullOrWhiteSpace(title) ? body : title + "\n" + body;
        EnqueueSubtitle(text, dur);
    }

    // ── Modal Window Control (Letter) ─────────────────────────────────────────

    void EnqueueModal(string title, string body)
    {
        _modalQueue.Enqueue((title, body));
        if (!_showingModal) ShowNextModal();
    }

    void ShowNextModal()
    {
        if (_modalQueue.Count == 0)
        {
            _showingModal = false;
            return;
        }

        _showingModal = true;
        var (t, b) = _modalQueue.Dequeue();
        OpenModalWindow(t, b);
    }

    void OpenModalWindow(string title, string body)
    {
        _openFrame = Time.frameCount;
        _openTime  = Time.unscaledTime;

        if (_canvas == null || _bodyText == null)
        {
            BuildModalUI();
        }

        if (_titleText != null)
        {
            _titleText.text = title;
            _titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));
        }

        if (_bodyText != null)
        {
            _bodyText.text = body;
        }

        bool isLongText = body != null && (body.Length > 150 || body.Contains("\n"));
        if (_winRt != null)
        {
            _winRt.sizeDelta = isLongText ? new Vector2(720f, 580f) : new Vector2(580f, 320f);
        }
        if (_bodyText != null)
        {
            _bodyText.alignment = isLongText ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
        }

        if (_windowGroup != null)
        {
            _windowGroup.alpha          = 1f;
            _windowGroup.interactable   = true;
            _windowGroup.blocksRaycasts = true;
        }

        if (_canvas != null)
        {
            _canvas.gameObject.SetActive(true);
        }

        IsOpen = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.InteractPromptHidden?.Invoke();

        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void CloseModalWindow()
    {
        PlayClickSfx();
        if (_canvas != null) _canvas.gameObject.SetActive(false);
        CleanupModal();
        ShowNextModal();
    }

    void PlayClickSfx()
    {
        var clip = Resources.Load<AudioClip>("Audio/SFX/click_sfx");
#if UNITY_EDITOR
        if (clip == null)
            clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/click_sfx.MP3");
#endif
        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip);
    }

    void CleanupModal()
    {
        IsOpen = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    void BuildModalUI()
    {
        _canvas = HorrorUI.Overlay("DialogCanvas", 120);
        _canvas.transform.SetParent(transform, false);

        // ── Backdrop (dim screen) ─────────────────────────────────────────────
        var bg = new GameObject("Backdrop",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite        = HorrorUI.WhiteSprite;
        bgImg.color         = new Color(0f, 0f, 0f, 0.72f);
        bgImg.raycastTarget = true;
        HorrorUI.Stretch(bg, _canvas.transform);

        // ── Window panel (centered) ───────────────────────────────────────────
        var win = new GameObject("Window",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        var winImg = win.GetComponent<Image>();
        winImg.sprite        = HorrorUI.WhiteSprite;
        winImg.color         = new Color(0.07f, 0.07f, 0.09f, 0.97f);
        winImg.raycastTarget = true;
        _winRt = HorrorUI.Sized(win, _canvas.transform, new Vector2(580, 320));
        _winRt.anchorMin        = _winRt.anchorMax = new Vector2(0.5f, 0.5f);
        _winRt.anchoredPosition = Vector2.zero;
        _windowGroup = win.GetComponent<CanvasGroup>();

        // Top accent stripe
        var stripe = new GameObject("Stripe",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        stripe.GetComponent<Image>().color = new Color(0.8f, 0.8f, 1f, 0.35f);
        var sRt = stripe.GetComponent<RectTransform>();
        sRt.SetParent(win.transform, false);
        sRt.anchorMin        = new Vector2(0f, 1f);
        sRt.anchorMax        = new Vector2(1f, 1f);
        sRt.pivot            = new Vector2(0.5f, 1f);
        sRt.sizeDelta        = new Vector2(0f, 3f);
        sRt.anchoredPosition = Vector2.zero;
        sRt.localScale       = Vector3.one;

        // ── Content layout ────────────────────────────────────────────────────
        var content = new GameObject("Content",
            typeof(RectTransform), typeof(VerticalLayoutGroup));
        var cRt = content.GetComponent<RectTransform>();
        cRt.SetParent(win.transform, false);
        cRt.anchorMin  = Vector2.zero;
        cRt.anchorMax  = Vector2.one;
        cRt.offsetMin  = new Vector2(40f, 32f);
        cRt.offsetMax  = new Vector2(-40f, -32f);
        cRt.localScale = Vector3.one;
        var vg = content.GetComponent<VerticalLayoutGroup>();
        vg.childAlignment       = TextAnchor.UpperCenter;
        vg.spacing              = 16f;
        vg.childForceExpandWidth  = true;
        vg.childForceExpandHeight = false;
        vg.padding = new RectOffset(0, 0, 4, 0);

        // Title
        _titleText = MakeLabel(content.transform, "Title",
            20f, HorrorUI.Active, FontWeight.Bold, false, 5f, 34f);

        // Divider
        var div = new GameObject("Divider",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        div.transform.SetParent(content.transform, false);
        div.GetComponent<Image>().color = HorrorUI.Line;
        var divEl = div.AddComponent<LayoutElement>();
        divEl.preferredHeight = 1f;

        // Body
        _bodyText = MakeLabel(content.transform, "Body",
            15f, HorrorUI.Muted, FontWeight.Light, true, 2f, 140f);
        _bodyTextLayout = _bodyText.GetComponent<LayoutElement>();

        // ESC / [E] hint at bottom
        var hint = MakeLabel(content.transform, "EscHint",
            12f, HorrorUI.Dim, FontWeight.Light, false, 9f, 24f);
        hint.text = "[ E ]   Close";

        // Start hidden
        _canvas.gameObject.SetActive(false);
    }

    static TMP_Text MakeLabel(Transform parent, string name,
        float size, Color color, FontWeight weight,
        bool wrap, float spacing, float height)
    {
        var go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) t.font = HorrorUI.Font;
        t.fontSize          = size;
        t.color             = color;
        t.fontWeight        = weight;
        t.alignment         = TextAlignmentOptions.Center;
        t.characterSpacing  = spacing;
        t.lineSpacing       = 14f;
        t.textWrappingMode  = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget     = false;
        t.text              = "";

        var el = go.AddComponent<LayoutElement>();
        el.preferredHeight = height;
        if (wrap) el.flexibleHeight = 1f;

        return t;
    }

    // ── Subtitle / Inner Dialogue Control ─────────────────────────────────────

    void EnqueueSubtitle(string body, float duration)
    {
        if (string.IsNullOrWhiteSpace(body)) return;

        // Prevent duplicate / looping subtitles:
        // 1. If the exact same message is currently active on screen, ignore duplicate requests
        if (_showingSubtitle && string.Equals(_currentSubtitle, body, System.StringComparison.Ordinal))
        {
            return;
        }

        // 2. If the exact same message is already queued up, ignore duplicate requests
        foreach (var item in _subtitleQueue)
        {
            if (string.Equals(item.body, body, System.StringComparison.Ordinal))
            {
                return;
            }
        }

        _subtitleQueue.Enqueue((body, duration));

        if (!_showingSubtitle && _subtitleCoroutine == null)
        {
            _subtitleCoroutine = StartCoroutine(ShowNextSubtitleRoutine());
        }
    }

    IEnumerator ShowNextSubtitleRoutine()
    {
        while (_subtitleQueue.Count > 0)
        {
            var (body, duration) = _subtitleQueue.Dequeue();
            _currentSubtitle = body;
            _showingSubtitle = true;

            yield return new WaitForSecondsRealtime(duration);

            if (_subtitleQueue.Count > 0 && gapBetweenSubtitles > 0f)
            {
                _showingSubtitle = false;
                yield return new WaitForSecondsRealtime(gapBetweenSubtitles);
            }
        }

        _currentSubtitle = "";
        _showingSubtitle = false;
        _subtitleCoroutine = null;

        GameEvents.PopupQueueFinished?.Invoke();
    }

    void OnGUI()
    {
        if (!_showingSubtitle || string.IsNullOrEmpty(_currentSubtitle)) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = fontSize;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        style.wordWrap = true;

        GUIContent content = new GUIContent(_currentSubtitle);
        float maxAllowedWidth = Mathf.Max(100f, Screen.width - (horizontalPadding * 2f));
        Vector2 unconstrained = style.CalcSize(content);

        float textWidth = Mathf.Min(unconstrained.x, maxAllowedWidth);
        float textHeight = style.CalcHeight(content, textWidth);
        textHeight = Mathf.Max(textHeight, fontSize + 4f);

        float textX = (Screen.width - textWidth) * 0.5f;
        float textY = Screen.height - bottomMargin - textHeight;
        Rect textRect = new Rect(textX, textY, textWidth, textHeight);

        if (enableTextOutline && outlineThickness > 0f)
        {
            GUIStyle outlineStyle = new GUIStyle(style);
            outlineStyle.normal.textColor = outlineColor;

            float t = outlineThickness;
            float diag = t * 0.7071f;

            // 8-directional offsets for a crisp, even 2px outline
            GUI.Label(new Rect(textRect.x - t, textRect.y, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x + t, textRect.y, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x, textRect.y - t, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x, textRect.y + t, textRect.width, textRect.height), content, outlineStyle);

            GUI.Label(new Rect(textRect.x - diag, textRect.y - diag, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x + diag, textRect.y - diag, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x - diag, textRect.y + diag, textRect.width, textRect.height), content, outlineStyle);
            GUI.Label(new Rect(textRect.x + diag, textRect.y + diag, textRect.width, textRect.height), content, outlineStyle);
        }
        else if (enableTextShadow)
        {
            GUIStyle shadowStyle = new GUIStyle(style);
            shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            Rect shadowRect = new Rect(textRect.x + 1.5f, textRect.y + 1.5f, textRect.width, textRect.height);
            GUI.Label(shadowRect, content, shadowStyle);
        }

        GUI.Label(textRect, content, style);
    }
}
