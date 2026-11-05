using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PopupUI : MonoBehaviour
{
    public static PopupUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Inner Dialogue / Subtitle Settings")]
    [SerializeField] float holdDuration = 2.5f;
    [SerializeField] float gapBetweenSubtitles = 0.15f;
    [SerializeField] float bottomMargin = 30f;
    [SerializeField] float horizontalPadding = 48f;
    [SerializeField] int fontSize = 24;
    [SerializeField] bool enableTextOutline = true;
    [SerializeField] float outlineThickness = 2f;
    [SerializeField] Color outlineColor = Color.black;
    [SerializeField] bool enableTextShadow = false;

    // ========== Modal (existing dark popup) ==========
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

    // ========== Subtitle (bottom text) ==========
    private string _currentSubtitle = "";
    private bool _showingSubtitle = false;
    private readonly Queue<(string body, float duration)> _subtitleQueue = new();
    private Coroutine _subtitleCoroutine;

    // ========== Note / Letter UI (parchment) ==========
    private Canvas _noteCanvas;
    private CanvasGroup _noteGroup;
    private TMP_Text _noteTitleText;
    private TMP_Text _noteBodyText;
    private TMP_Text _noteHint;
    private bool _noteOpen = false;
    private int _noteOpenFrame = -1;
    private float _noteOpenTime = 0f;

    // ================================================================
    //  AUTO-BOOTSTRAP: Ensures PopupUI exists in any scene
    // ================================================================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        // If an instance already exists from the scene, do nothing
        if (Instance != null) return;

        // Create a persistent PopupUI manager
        var go = new GameObject("[PopupUI]");
        go.AddComponent<PopupUI>();
        DontDestroyOnLoad(go);
    }

    // ================================================================
    //  LIFECYCLE
    // ================================================================

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsOpen = false;

        // Make sure we survive scene loads
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);

        GameEvents.ShowPopup += OnShowPopup;
        GameEvents.ShowPopupWithDuration += OnShowPopupWithDuration;
        GameEvents.ShowNote += OnShowNote;

        BuildModalUI();
        BuildNoteUI();
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= OnShowPopup;
        GameEvents.ShowPopupWithDuration -= OnShowPopupWithDuration;
        GameEvents.ShowNote -= OnShowNote;

        if (IsOpen) CleanupModal();
        if (_noteOpen) CleanupNote();
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (_noteCanvas != null) Destroy(_noteCanvas.gameObject);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // --- Note / Letter UI close ---
        if (_noteOpen)
        {
            if (Time.frameCount <= _noteOpenFrame + 1 || (Time.unscaledTime - _noteOpenTime) < 0.35f) return;

            var kb = Keyboard.current;
            bool closePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                                || Input.GetKeyDown(KeyCode.E)
                                || Input.GetKeyDown(KeyCode.Escape);

            if (closePressed) CloseNoteWindow();
            return;
        }

        // --- Modal popup close ---
        if (!IsOpen) return;

        if (Time.frameCount <= _openFrame + 1 || (Time.unscaledTime - _openTime) < 0.35f) return;

        {
            var kb = Keyboard.current;
            bool closePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                                || Input.GetKeyDown(KeyCode.E)
                                || Input.GetKeyDown(KeyCode.Escape);

            if (closePressed) CloseModalWindow();
        }
    }

    // ================================================================
    //  POPUP EVENTS
    // ================================================================

    void OnShowPopup(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Equals("Locked", System.StringComparison.OrdinalIgnoreCase))
        {
            EnqueueSubtitle(body, holdDuration);
        }
        else if (title.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (body != null && body.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 && title.Equals("Item Acquired", System.StringComparison.OrdinalIgnoreCase)))
        {
            EnqueueSubtitle("This must be the key", 2.4f);
            EnqueueSubtitle("I should head back to the elevator.", 2.8f);
        }
        else
        {
            EnqueueModal(title, body);
        }
    }

    void OnShowPopupWithDuration(string title, string body, float duration)
    {
        float dur = duration > 0f ? duration : holdDuration;
        string text = string.IsNullOrWhiteSpace(title) ? body : title + "\n" + body;
        EnqueueSubtitle(text, dur);
    }

    void OnShowNote(string title, string body)
    {
        OpenNoteWindow(title, body);
    }

    // ================================================================
    //  MODAL POPUP (existing dark window)
    // ================================================================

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

    // ================================================================
    //  NOTE / LETTER UI  (parchment background)
    // ================================================================

    void OpenNoteWindow(string title, string body)
    {
        _noteOpenFrame = Time.frameCount;
        _noteOpenTime  = Time.unscaledTime;

        if (_noteCanvas == null || _noteBodyText == null)
            BuildNoteUI();

        if (_noteTitleText != null)
        {
            _noteTitleText.text = title ?? "";
            _noteTitleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));
        }

        if (_noteBodyText != null)
            _noteBodyText.text = body ?? "";

        if (_noteGroup != null)
        {
            _noteGroup.alpha          = 1f;
            _noteGroup.interactable   = true;
            _noteGroup.blocksRaycasts = true;
        }

        if (_noteCanvas != null)
            _noteCanvas.gameObject.SetActive(true);

        _noteOpen = true;
        IsOpen    = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.InteractPromptHidden?.Invoke();

        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void CloseNoteWindow()
    {
        PlayClickSfx();
        if (_noteCanvas != null) _noteCanvas.gameObject.SetActive(false);
        CleanupNote();
    }

    void CleanupNote()
    {
        _noteOpen = false;
        IsOpen    = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    // ================================================================
    //  BUILD UI — Modal (dark window)
    // ================================================================

    void BuildModalUI()
    {
        _canvas = HorrorUI.Overlay("DialogCanvas", 120);
        _canvas.transform.SetParent(transform, false);

        var bg = new GameObject("Backdrop",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite        = HorrorUI.WhiteSprite;
        bgImg.color         = new Color(0f, 0f, 0f, 0.72f);
        bgImg.raycastTarget = true;
        HorrorUI.Stretch(bg, _canvas.transform);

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

        _titleText = MakeLabel(content.transform, "Title",
            20f, HorrorUI.Active, FontWeight.Bold, false, 5f, 34f);

        var div = new GameObject("Divider",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        div.transform.SetParent(content.transform, false);
        div.GetComponent<Image>().color = HorrorUI.Line;
        var divEl = div.AddComponent<LayoutElement>();
        divEl.preferredHeight = 1f;

        _bodyText = MakeLabel(content.transform, "Body",
            15f, HorrorUI.Muted, FontWeight.Light, true, 2f, 140f);
        _bodyTextLayout = _bodyText.GetComponent<LayoutElement>();

        var hint = MakeLabel(content.transform, "EscHint",
            12f, HorrorUI.Dim, FontWeight.Light, false, 9f, 24f);
        hint.text = "[ E ]   Close";

        _canvas.gameObject.SetActive(false);
    }

    // ================================================================
    //  BUILD UI — Note / Letter (parchment background)
    // ================================================================

    void BuildNoteUI()
    {
        _noteCanvas = HorrorUI.Overlay("NoteLetterCanvas", 130);
        _noteCanvas.transform.SetParent(transform, false);

        // --- Full-screen dark backdrop ---
        var backdrop = new GameObject("Backdrop",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bdImg = backdrop.GetComponent<Image>();
        bdImg.sprite        = HorrorUI.WhiteSprite;
        bdImg.color         = new Color(0f, 0f, 0f, 0.82f);
        bdImg.raycastTarget = true;
        HorrorUI.Stretch(backdrop, _noteCanvas.transform);

        // --- Parchment container (sized to ~70% of screen, centred) ---
        var parchmentGo = new GameObject("Parchment",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(CanvasGroup));
        var parchmentRt = parchmentGo.GetComponent<RectTransform>();
        parchmentRt.SetParent(_noteCanvas.transform, false);
        parchmentRt.anchorMin        = new Vector2(0.15f, 0.08f);
        parchmentRt.anchorMax        = new Vector2(0.85f, 0.92f);
        parchmentRt.offsetMin        = Vector2.zero;
        parchmentRt.offsetMax        = Vector2.zero;
        parchmentRt.localScale       = Vector3.one;

        _noteGroup = parchmentGo.GetComponent<CanvasGroup>();

        // Load parchment texture from Resources
        var parchmentTex = Resources.Load<Texture2D>("HorrorUI/parchment_background");
        var rawImg = parchmentGo.GetComponent<RawImage>();
        if (parchmentTex != null)
        {
            rawImg.texture = parchmentTex;
            rawImg.color   = Color.white;
        }
        else
        {
            // Fallback: sepia-toned panel if texture not found
            rawImg.texture = null;
            rawImg.color   = new Color(0.72f, 0.64f, 0.52f, 1f);
            Debug.LogWarning("[PopupUI] Could not load 'Resources/HorrorUI/parchment_background'. Using fallback colour.");
        }
        rawImg.raycastTarget = true;

        // --- Content area inside the parchment (with generous margins) ---
        var content = new GameObject("Content",
            typeof(RectTransform), typeof(VerticalLayoutGroup));
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.SetParent(parchmentGo.transform, false);
        contentRt.anchorMin  = Vector2.zero;
        contentRt.anchorMax  = Vector2.one;
        contentRt.offsetMin  = new Vector2(70f, 60f);   // left / bottom padding
        contentRt.offsetMax  = new Vector2(-70f, -60f);  // right / top padding
        contentRt.localScale = Vector3.one;

        var vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.UpperCenter;
        vlg.spacing               = 20f;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(0, 0, 10, 10);

        // --- Note Title ---
        _noteTitleText = MakeNoteLabel(content.transform, "NoteTitle",
            84f, new Color(0.22f, 0.14f, 0.08f, 0.95f),
            FontWeight.Bold, false, 2f, 110f,
            TextAlignmentOptions.Center);

        // --- Decorative divider line ---
        var divider = new GameObject("Divider",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(content.transform, false);
        var divImg = divider.GetComponent<Image>();
        divImg.sprite = HorrorUI.WhiteSprite;
        divImg.color  = new Color(0.35f, 0.26f, 0.18f, 0.40f);
        divImg.raycastTarget = false;
        var divLayout = divider.AddComponent<LayoutElement>();
        divLayout.preferredHeight = 1f;

        // --- Note Body (the actual letter text) ---
        _noteBodyText = MakeNoteLabel(content.transform, "NoteBody",
            57f, new Color(0.18f, 0.12f, 0.06f, 0.92f),
            FontWeight.Regular, true, 1f, 400f,
            TextAlignmentOptions.Center);
        _noteBodyText.lineSpacing = 24f;

        // --- Spacer (pushes hint to bottom) ---
        var spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(content.transform, false);
        var spacerLayout = spacer.AddComponent<LayoutElement>();
        spacerLayout.flexibleHeight = 1f;

        // --- Close hint at bottom ---
        _noteHint = MakeNoteLabel(content.transform, "CloseHint",
            33f, new Color(0.35f, 0.28f, 0.20f, 0.55f),
            FontWeight.Light, false, 6f, 50f,
            TextAlignmentOptions.Center);
        _noteHint.text = "[ ESC / E ]   Close";

        _noteCanvas.gameObject.SetActive(false);
    }

    // ================================================================
    //  HELPER — Label for dark modal
    // ================================================================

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

    // ================================================================
    //  HELPER — Label for parchment note (dark ink on parchment)
    // ================================================================

    static TMP_Text MakeNoteLabel(Transform parent, string name,
        float size, Color color, FontWeight weight,
        bool wrap, float spacing, float height,
        TextAlignmentOptions alignment)
    {
        var go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) t.font = HorrorUI.Font;
        t.fontSize          = size;
        t.color             = color;
        t.fontWeight        = weight;
        t.alignment         = alignment;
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

    // ================================================================
    //  SUBTITLES (bottom-screen text, unchanged)
    // ================================================================

    void EnqueueSubtitle(string body, float duration)
    {
        if (string.IsNullOrWhiteSpace(body)) return;

        if (_showingSubtitle && string.Equals(_currentSubtitle, body, System.StringComparison.Ordinal))
        {
            return;
        }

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
