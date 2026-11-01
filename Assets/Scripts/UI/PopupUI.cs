using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Modal dialog window. Subscribes to GameEvents.ShowPopup.
/// Displays a centered window; press ESC to dismiss.
/// Attach to any active GameObject in the scene (e.g. LevelManager).
/// No manual Inspector setup needed — builds its own Canvas at runtime.
/// </summary>
public class PopupUI : MonoBehaviour
{
    /// <summary>True while the dialog window is visible.</summary>
    public static bool IsOpen { get; private set; }

    [Header("Timing")]
    [SerializeField] float fadeDuration = 0.12f;

    private Canvas      _canvas;
    private CanvasGroup _windowGroup;
    private TMP_Text    _titleText;
    private TMP_Text    _bodyText;

    private readonly Queue<(string title, string body)> _queue = new();
    private bool _showing;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        // Always reset static state when this component initialises.
        // Handles the case where the scene reloads (additive or otherwise)
        // and IsOpen was left true by a previous session.
        IsOpen = false;

        GameEvents.ShowPopup += Enqueue;
        BuildUI();
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= Enqueue;

        // Release blocking so PlayerInteractor doesn't stay frozen
        // if the scene unloads while the popup is open.
        if (IsOpen) Cleanup();
    }

    void Update()
    {
        if (!IsOpen) return;

        bool esc = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                   || Input.GetKeyDown(KeyCode.Escape);
        if (esc) CloseWindow();
    }

    // ── Queue ─────────────────────────────────────────────────────────────────

    void Enqueue(string title, string body)
    {
        _queue.Enqueue((title, body));
        if (!_showing) ShowNext();
    }

    void ShowNext()
    {
        if (_queue.Count == 0) { _showing = false; return; }
        _showing = true;
        var (t, b) = _queue.Dequeue();
        OpenWindow(t, b);
    }

    // ── Window control ────────────────────────────────────────────────────────

    void OpenWindow(string title, string body)
    {
        _titleText.text = title;
        _bodyText.text  = body;
        _titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));

        _windowGroup.alpha          = 1f;
        _windowGroup.interactable   = true;
        _windowGroup.blocksRaycasts = true;
        _canvas.gameObject.SetActive(true);

        IsOpen = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.InteractPromptHidden?.Invoke();

        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseWindow()
    {
        _canvas.gameObject.SetActive(false);
        Cleanup();
        ShowNext();
    }

    void Cleanup()
    {
        IsOpen = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    // ── Build UI ──────────────────────────────────────────────────────────────

    void BuildUI()
    {
        // Root canvas — high sort order so it sits above everything
        _canvas = HorrorUI.Overlay("DialogCanvas", 120);

        // ── Backdrop (full screen dim) ────────────────────────────────────────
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
        var winRt = HorrorUI.Sized(win, _canvas.transform, new Vector2(580, 320));
        winRt.anchorMin        = winRt.anchorMax = new Vector2(0.5f, 0.5f);
        winRt.anchoredPosition = Vector2.zero;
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

        // ESC hint at bottom
        var hint = MakeLabel(content.transform, "EscHint",
            12f, HorrorUI.Dim, FontWeight.Light, false, 9f, 24f);
        hint.text = "[ ESC ]   Close";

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
        t.enableWordWrapping = wrap;
        t.raycastTarget     = false;
        t.text              = "";

        var el = go.AddComponent<LayoutElement>();
        el.preferredHeight = height;
        if (wrap) el.flexibleHeight = 1f;

        return t;
    }
}
