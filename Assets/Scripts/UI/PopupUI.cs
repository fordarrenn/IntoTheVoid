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

    [Header("RPG Dialogue Box Settings")]
    [SerializeField] float holdDuration = 2.5f;
    [SerializeField] float gapBetweenSubtitles = 0.15f;
    [SerializeField] string defaultSpeaker = "Altair";
    [SerializeField] string defaultPortraitId = "altair_portrait";
    [SerializeField] int dialogueFontSize = 24;
    [SerializeField] int speakerNameFontSize = 22;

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

    // ========== RPG Dialogue Box (bottom screen) ==========
    private string _currentSubtitle = "";
    private bool _showingSubtitle = false;
    private readonly Queue<(string speaker, string body, float duration, string portraitId)> _subtitleQueue = new();
    private Coroutine _subtitleCoroutine;

    // Dialogue box UI elements
    private Canvas _dialogueCanvas;
    private GameObject _dialogueRoot;
    private RawImage _portraitImage;
    private Image _portraitFrame;
    private TMP_Text _speakerNameText;
    private TMP_Text _dialogueBodyText;
    private readonly Dictionary<string, Texture2D> _portraitCache = new();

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
        GameEvents.ShowDialogueBox += OnShowDialogueBox;

        BuildModalUI();
        BuildNoteUI();
        BuildDialogueBoxUI();
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= OnShowPopup;
        GameEvents.ShowPopupWithDuration -= OnShowPopupWithDuration;
        GameEvents.ShowNote -= OnShowNote;
        GameEvents.ShowDialogueBox -= OnShowDialogueBox;

        if (IsOpen) CleanupModal();
        if (_noteOpen) CleanupNote();
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (_noteCanvas != null) Destroy(_noteCanvas.gameObject);
        if (_dialogueCanvas != null) Destroy(_dialogueCanvas.gameObject);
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
            EnqueueSubtitle(defaultSpeaker, body, holdDuration, defaultPortraitId);
        }
        else if (title.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (body != null && body.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 && title.Equals("Item Acquired", System.StringComparison.OrdinalIgnoreCase)))
        {
            EnqueueSubtitle(defaultSpeaker, "This must be the key", 2.4f, defaultPortraitId);
            EnqueueSubtitle(defaultSpeaker, "I should head back to the elevator.", 2.8f, defaultPortraitId);
        }
        else
        {
            EnqueueModal(title, body);
        }
    }

    void OnShowPopupWithDuration(string title, string body, float duration)
    {
        float dur = duration > 0f ? duration : holdDuration;
        EnqueueSubtitle(defaultSpeaker, body, dur, defaultPortraitId);
    }

    void OnShowDialogueBox(string speaker, string body, float duration, string portraitId)
    {
        float dur = duration > 0f ? duration : holdDuration;
        string spk = string.IsNullOrWhiteSpace(speaker) ? defaultSpeaker : speaker;
        string pid = string.IsNullOrWhiteSpace(portraitId) ? defaultPortraitId : portraitId;
        EnqueueSubtitle(spk, body, dur, pid);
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
    //  RPG DIALOGUE BOX (bottom-screen styled dialogue)
    // ================================================================

    void EnqueueSubtitle(string speaker, string body, float duration, string portraitId)
    {
        if (string.IsNullOrWhiteSpace(body)) return;

        if (_showingSubtitle && string.Equals(_currentSubtitle, body, System.StringComparison.Ordinal))
            return;

        foreach (var item in _subtitleQueue)
        {
            if (string.Equals(item.body, body, System.StringComparison.Ordinal))
                return;
        }

        _subtitleQueue.Enqueue((speaker, body, duration, portraitId));

        if (!_showingSubtitle && _subtitleCoroutine == null)
            _subtitleCoroutine = StartCoroutine(ShowNextSubtitleRoutine());
    }

    IEnumerator ShowNextSubtitleRoutine()
    {
        while (_subtitleQueue.Count > 0)
        {
            var (speaker, body, duration, portraitId) = _subtitleQueue.Dequeue();
            _currentSubtitle = body;
            _showingSubtitle = true;

            UpdateDialogueBoxContent(speaker, body, portraitId);
            if (_dialogueCanvas != null)
                _dialogueCanvas.gameObject.SetActive(true);

            yield return new WaitForSecondsRealtime(duration);

            if (_subtitleQueue.Count > 0 && gapBetweenSubtitles > 0f)
            {
                _showingSubtitle = false;
                if (_dialogueCanvas != null)
                    _dialogueCanvas.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(gapBetweenSubtitles);
            }
        }

        _currentSubtitle = "";
        _showingSubtitle = false;
        if (_dialogueCanvas != null)
            _dialogueCanvas.gameObject.SetActive(false);
        _subtitleCoroutine = null;

        GameEvents.PopupQueueFinished?.Invoke();
    }

    void UpdateDialogueBoxContent(string speaker, string body, string portraitId)
    {
        if (_speakerNameText != null)
            _speakerNameText.text = speaker ?? "";

        if (_dialogueBodyText != null)
            _dialogueBodyText.text = body ?? "";

        Texture2D portrait = LoadPortrait(portraitId);
        if (_portraitImage != null)
        {
            if (portrait != null)
            {
                _portraitImage.texture = portrait;
                _portraitImage.color = Color.white;
            }
            else
            {
                _portraitImage.texture = null;
                _portraitImage.color = new Color(0.12f, 0.14f, 0.20f, 0.6f);
            }
        }
    }

    Texture2D LoadPortrait(string portraitId)
    {
        if (string.IsNullOrWhiteSpace(portraitId)) return null;

        if (_portraitCache.TryGetValue(portraitId, out var cached))
            return cached;

        var tex = Resources.Load<Texture2D>("Portraits/" + portraitId);
        _portraitCache[portraitId] = tex;
        return tex;
    }

    // ================================================================
    //  BUILD UI — RPG Dialogue Box
    // ================================================================

    void BuildDialogueBoxUI()
    {
        _dialogueCanvas = HorrorUI.Overlay("DialogueBoxCanvas", 115);
        _dialogueCanvas.transform.SetParent(transform, false);

        // Root container — anchored to bottom, ~80% screen width, 160px tall
        _dialogueRoot = new GameObject("DialogueRoot", typeof(RectTransform));
        var rootRt = _dialogueRoot.GetComponent<RectTransform>();
        rootRt.SetParent(_dialogueCanvas.transform, false);
        rootRt.anchorMin = new Vector2(0.10f, 0f);
        rootRt.anchorMax = new Vector2(0.90f, 0f);
        rootRt.pivot = new Vector2(0.5f, 0f);
        rootRt.anchoredPosition = new Vector2(0f, 28f);
        rootRt.sizeDelta = new Vector2(0f, 160f);
        rootRt.localScale = Vector3.one;

        // --- Border (behind panel, 2px bigger on each side) ---
        var borderGo = new GameObject("Border",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var borderImg = borderGo.GetComponent<Image>();
        borderImg.sprite = HorrorUI.WhiteSprite;
        borderImg.color = new Color(0.30f, 0.42f, 0.52f, 0.55f);
        borderImg.raycastTarget = false;
        var borderRt = borderGo.GetComponent<RectTransform>();
        borderRt.SetParent(rootRt, false);
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = new Vector2(-2f, -2f);
        borderRt.offsetMax = new Vector2(2f, 2f);
        borderRt.localScale = Vector3.one;

        // --- Main panel background ---
        var panelGo = new GameObject("Panel",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = HorrorUI.WhiteSprite;
        panelImg.color = new Color(0.03f, 0.05f, 0.09f, 0.88f);
        panelImg.raycastTarget = false;
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.SetParent(rootRt, false);
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        panelRt.localScale = Vector3.one;

        // --- Portrait frame (border) — 128x128, left-center ---
        var portraitFrameGo = new GameObject("PortraitFrame",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _portraitFrame = portraitFrameGo.GetComponent<Image>();
        _portraitFrame.sprite = HorrorUI.WhiteSprite;
        _portraitFrame.color = new Color(0.30f, 0.42f, 0.52f, 0.55f);
        _portraitFrame.raycastTarget = false;
        var portraitFrameRt = portraitFrameGo.GetComponent<RectTransform>();
        portraitFrameRt.SetParent(panelRt, false);
        portraitFrameRt.anchorMin = new Vector2(0f, 0.5f);
        portraitFrameRt.anchorMax = new Vector2(0f, 0.5f);
        portraitFrameRt.pivot = new Vector2(0f, 0.5f);
        portraitFrameRt.anchoredPosition = new Vector2(14f, 0f);
        portraitFrameRt.sizeDelta = new Vector2(128f, 128f);
        portraitFrameRt.localScale = Vector3.one;

        // --- Portrait image (inside frame, 3px inset) ---
        var portraitGo = new GameObject("PortraitImage",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        _portraitImage = portraitGo.GetComponent<RawImage>();
        _portraitImage.color = new Color(0.12f, 0.14f, 0.20f, 0.6f);
        _portraitImage.raycastTarget = false;
        var portraitRt = portraitGo.GetComponent<RectTransform>();
        portraitRt.SetParent(portraitFrameRt, false);
        portraitRt.anchorMin = Vector2.zero;
        portraitRt.anchorMax = Vector2.one;
        portraitRt.offsetMin = new Vector2(3f, 3f);
        portraitRt.offsetMax = new Vector2(-3f, -3f);
        portraitRt.localScale = Vector3.one;

        // --- Body text (right of portrait) ---
        var bodyGo = new GameObject("BodyText",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(panelRt, false);
        _dialogueBodyText = bodyGo.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) _dialogueBodyText.font = HorrorUI.Font;
        _dialogueBodyText.fontSize = dialogueFontSize;
        _dialogueBodyText.color = new Color(0.93f, 0.93f, 0.93f, 1f);
        _dialogueBodyText.fontWeight = FontWeight.Regular;
        _dialogueBodyText.alignment = TextAlignmentOptions.MidlineLeft;
        _dialogueBodyText.textWrappingMode = TextWrappingModes.Normal;
        _dialogueBodyText.raycastTarget = false;
        _dialogueBodyText.lineSpacing = 6f;
        _dialogueBodyText.characterSpacing = 1f;
        var bodyRt = bodyGo.GetComponent<RectTransform>();
        bodyRt.SetParent(panelRt, false);
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(158f, 16f);
        bodyRt.offsetMax = new Vector2(-24f, -16f);
        bodyRt.localScale = Vector3.one;

        // --- Speaker name container (above panel, auto-sized) ---
        var nameContainerGo = new GameObject("NameContainer",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
            typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var nameContainerImg = nameContainerGo.GetComponent<Image>();
        nameContainerImg.sprite = HorrorUI.WhiteSprite;
        nameContainerImg.color = new Color(0.05f, 0.08f, 0.13f, 0.95f);
        nameContainerImg.raycastTarget = false;
        var nameContainerRt = nameContainerGo.GetComponent<RectTransform>();
        nameContainerRt.SetParent(rootRt, false);
        nameContainerRt.anchorMin = new Vector2(0f, 1f);
        nameContainerRt.anchorMax = new Vector2(0f, 1f);
        nameContainerRt.pivot = new Vector2(0f, 0f);
        nameContainerRt.anchoredPosition = new Vector2(14f, 4f);
        nameContainerRt.localScale = Vector3.one;

        var nameHlg = nameContainerGo.GetComponent<HorizontalLayoutGroup>();
        nameHlg.padding = new RectOffset(16, 16, 6, 6);
        nameHlg.childAlignment = TextAnchor.MiddleCenter;
        nameHlg.childForceExpandWidth = false;
        nameHlg.childForceExpandHeight = false;

        var nameCSF = nameContainerGo.GetComponent<ContentSizeFitter>();
        nameCSF.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        nameCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Name container border (behind name bg)
        var nameBorderGo = new GameObject("NameBorder",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var nameBorderImg = nameBorderGo.GetComponent<Image>();
        nameBorderImg.sprite = HorrorUI.WhiteSprite;
        nameBorderImg.color = new Color(0.30f, 0.42f, 0.52f, 0.55f);
        nameBorderImg.raycastTarget = false;
        var nameBorderRt = nameBorderGo.GetComponent<RectTransform>();
        nameBorderRt.SetParent(nameContainerRt, false);
        nameBorderRt.anchorMin = Vector2.zero;
        nameBorderRt.anchorMax = Vector2.one;
        nameBorderRt.offsetMin = new Vector2(-2f, -2f);
        nameBorderRt.offsetMax = new Vector2(2f, 2f);
        nameBorderRt.localScale = Vector3.one;
        nameBorderGo.transform.SetAsFirstSibling();
        var nameBorderLE = nameBorderGo.AddComponent<LayoutElement>();
        nameBorderLE.ignoreLayout = true;

        // Name text
        var nameTextGo = new GameObject("NameText",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        nameTextGo.transform.SetParent(nameContainerGo.transform, false);
        _speakerNameText = nameTextGo.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) _speakerNameText.font = HorrorUI.Font;
        _speakerNameText.fontSize = speakerNameFontSize;
        _speakerNameText.color = new Color(0.95f, 0.97f, 1f, 1f);
        _speakerNameText.fontWeight = FontWeight.Bold;
        _speakerNameText.alignment = TextAlignmentOptions.Center;
        _speakerNameText.textWrappingMode = TextWrappingModes.NoWrap;
        _speakerNameText.raycastTarget = false;
        _speakerNameText.characterSpacing = 3f;

        _dialogueCanvas.gameObject.SetActive(false);
    }
}
