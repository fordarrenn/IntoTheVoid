using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages the parchment note / letter viewer overlay (SRP).
/// </summary>
public class NoteViewerView
{
    private readonly Transform _parent;
    private readonly Action _onPlayClick;

    private Canvas _canvas;
    private CanvasGroup _group;
    private TMP_Text _titleText;
    private TMP_Text _bodyText;
    private TMP_Text _hint;
    private int _openFrame = -1;
    private float _openTime = 0f;

    public bool IsOpen { get; private set; }

    public NoteViewerView(Transform parent, Action onPlayClick)
    {
        _parent = parent;
        _onPlayClick = onPlayClick;
    }

    public void Build()
    {
        _canvas = HorrorUI.Overlay("NoteLetterCanvas", 130);
        _canvas.transform.SetParent(_parent, false);

        var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bdImg = backdrop.GetComponent<Image>();
        bdImg.sprite = HorrorUI.WhiteSprite;
        bdImg.color = new Color(0f, 0f, 0f, 0.82f);
        bdImg.raycastTarget = true;
        HorrorUI.Stretch(backdrop, _canvas.transform);

        var parchmentGo = new GameObject("Parchment", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(CanvasGroup));
        var parchmentRt = parchmentGo.GetComponent<RectTransform>();
        parchmentRt.SetParent(_canvas.transform, false);
        parchmentRt.anchorMin = new Vector2(0.15f, 0.08f);
        parchmentRt.anchorMax = new Vector2(0.85f, 0.92f);
        parchmentRt.offsetMin = Vector2.zero;
        parchmentRt.offsetMax = Vector2.zero;
        parchmentRt.localScale = Vector3.one;

        _group = parchmentGo.GetComponent<CanvasGroup>();

        var parchmentTex = Resources.Load<Texture2D>("HorrorUI/Antique Torn Parchment Texture (1)");
        var rawImg = parchmentGo.GetComponent<RawImage>();
        if (parchmentTex != null)
        {
            rawImg.texture = parchmentTex;
            rawImg.color = Color.white;
        }
        else
        {
            rawImg.texture = null;
            rawImg.color = new Color(0.72f, 0.64f, 0.52f, 1f);
            Debug.LogWarning("[PopupUI] Could not load 'Resources/HorrorUI/Antique Torn Parchment Texture (1)'. Using fallback colour.");
        }
        rawImg.raycastTarget = true;

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.SetParent(parchmentGo.transform, false);
        contentRt.anchorMin = Vector2.zero;
        contentRt.anchorMax = Vector2.one;
        contentRt.offsetMin = new Vector2(70f, 60f);
        contentRt.offsetMax = new Vector2(-70f, -60f);
        contentRt.localScale = Vector3.one;

        var vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 20f;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(0, 0, 10, 10);

        _titleText = MakeNoteLabel(content.transform, "NoteTitle",
            84f, new Color(0.22f, 0.14f, 0.08f, 0.95f),
            FontWeight.Bold, false, 2f, 110f, TextAlignmentOptions.Center);

        var divider = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(content.transform, false);
        var divImg = divider.GetComponent<Image>();
        divImg.sprite = HorrorUI.WhiteSprite;
        divImg.color = new Color(0.35f, 0.26f, 0.18f, 0.40f);
        divImg.raycastTarget = false;
        divider.AddComponent<LayoutElement>().preferredHeight = 1f;

        _bodyText = MakeNoteLabel(content.transform, "NoteBody",
            57f, new Color(0.18f, 0.12f, 0.06f, 0.92f),
            FontWeight.Regular, true, 1f, 400f, TextAlignmentOptions.Center);
        _bodyText.lineSpacing = 24f;

        var spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(content.transform, false);
        spacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

        _hint = MakeNoteLabel(content.transform, "CloseHint",
            33f, new Color(0.35f, 0.28f, 0.20f, 0.55f),
            FontWeight.Light, false, 6f, 50f, TextAlignmentOptions.Center);
        _hint.text = "[ ESC / E ]   Close";

        _canvas.gameObject.SetActive(false);
    }

    public void Open(string title, string body)
    {
        _openFrame = Time.frameCount;
        _openTime = Time.unscaledTime;

        if (_canvas == null || _bodyText == null)
            Build();

        if (_titleText != null)
        {
            _titleText.text = title ?? "";
            _titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));
        }

        if (_bodyText != null)
            _bodyText.text = body ?? "";

        if (_group != null)
        {
            _group.alpha = 1f;
            _group.interactable = true;
            _group.blocksRaycasts = true;
        }

        if (_canvas != null)
            _canvas.gameObject.SetActive(true);

        if (_group != null)
            HorrorUI.TweenPopupIn(_group.gameObject, 0.90f, 0.26f);

        IsOpen = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.InteractPromptHidden?.Invoke();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public bool UpdateCloseInput()
    {
        if (!IsOpen) return false;
        if (Time.frameCount <= _openFrame + 1 || (Time.unscaledTime - _openTime) < 0.35f) return true;

        var kb = Keyboard.current;
        bool closePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                            || Input.GetKeyDown(KeyCode.E)
                            || Input.GetKeyDown(KeyCode.Escape);

        if (closePressed) Close();
        return true;
    }

    public void Close()
    {
        _onPlayClick?.Invoke();
        if (_canvas != null) _canvas.gameObject.SetActive(false);
        Cleanup();
    }

    public void Cleanup()
    {
        IsOpen = false;
        GameEvents.UIBlockingInput?.Invoke(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Dispose()
    {
        if (IsOpen) Cleanup();
        if (_canvas != null) UnityEngine.Object.Destroy(_canvas.gameObject);
    }

    private static TMP_Text MakeNoteLabel(Transform parent, string name,
        float size, Color color, FontWeight weight,
        bool wrap, float spacing, float height, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) t.font = HorrorUI.Font;
        t.fontSize = size;
        t.color = color;
        t.fontWeight = weight;
        t.alignment = alignment;
        t.characterSpacing = spacing;
        t.lineSpacing = 14f;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.text = "";

        var el = go.AddComponent<LayoutElement>();
        el.preferredHeight = height;
        if (wrap) el.flexibleHeight = 1f;

        return t;
    }
}
