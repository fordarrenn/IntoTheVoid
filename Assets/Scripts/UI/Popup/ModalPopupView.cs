using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages the dark modal popup window and its queue (SRP).
/// </summary>
public class ModalPopupView
{
    private readonly Transform _parent;
    private readonly Action _onPlayClick;

    private Canvas _canvas;
    private CanvasGroup _windowGroup;
    private RectTransform _winRt;
    private TMP_Text _titleText;
    private TMP_Text _bodyText;

    private readonly Queue<(string title, string body)> _queue = new();
    private bool _showing = false;
    private int _openFrame = -1;
    private float _openTime = 0f;

    public bool IsOpen { get; private set; }

    public ModalPopupView(Transform parent, Action onPlayClick)
    {
        _parent = parent;
        _onPlayClick = onPlayClick;
    }

    public void Build()
    {
        _canvas = HorrorUI.Overlay("DialogCanvas", 120);
        _canvas.transform.SetParent(_parent, false);

        var bg = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite = HorrorUI.WhiteSprite;
        bgImg.color = new Color(0f, 0f, 0f, 0.72f);
        bgImg.raycastTarget = true;
        HorrorUI.Stretch(bg, _canvas.transform);

        var win = new GameObject("Window", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        var winImg = win.GetComponent<Image>();
        winImg.sprite = HorrorUI.WhiteSprite;
        winImg.color = new Color(0.07f, 0.07f, 0.09f, 0.97f);
        winImg.raycastTarget = true;
        _winRt = HorrorUI.Sized(win, _canvas.transform, new Vector2(580, 320));
        _winRt.anchorMin = _winRt.anchorMax = new Vector2(0.5f, 0.5f);
        _winRt.anchoredPosition = Vector2.zero;
        _windowGroup = win.GetComponent<CanvasGroup>();

        var stripe = new GameObject("Stripe", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        stripe.GetComponent<Image>().color = new Color(0.8f, 0.8f, 1f, 0.35f);
        var sRt = stripe.GetComponent<RectTransform>();
        sRt.SetParent(win.transform, false);
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(0.5f, 1f);
        sRt.sizeDelta = new Vector2(0f, 3f);
        sRt.anchoredPosition = Vector2.zero;
        sRt.localScale = Vector3.one;

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var cRt = content.GetComponent<RectTransform>();
        cRt.SetParent(win.transform, false);
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(40f, 32f);
        cRt.offsetMax = new Vector2(-40f, -32f);
        cRt.localScale = Vector3.one;
        var vg = content.GetComponent<VerticalLayoutGroup>();
        vg.childAlignment = TextAnchor.UpperCenter;
        vg.spacing = 16f;
        vg.childForceExpandWidth = true;
        vg.childForceExpandHeight = false;
        vg.padding = new RectOffset(0, 0, 4, 0);

        _titleText = MakeLabel(content.transform, "Title", 20f, HorrorUI.Active, FontWeight.Bold, false, 5f, 34f);

        var div = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        div.transform.SetParent(content.transform, false);
        div.GetComponent<Image>().color = HorrorUI.Line;
        div.AddComponent<LayoutElement>().preferredHeight = 1f;

        _bodyText = MakeLabel(content.transform, "Body", 15f, HorrorUI.Muted, FontWeight.Light, true, 2f, 140f);

        var hint = MakeLabel(content.transform, "EscHint", 12f, HorrorUI.Dim, FontWeight.Light, false, 9f, 24f);
        hint.text = "[ E ]   Close";

        _canvas.gameObject.SetActive(false);
    }

    public void Enqueue(string title, string body)
    {
        _queue.Enqueue((title, body));
        if (!_showing) ShowNext();
    }

    private void ShowNext()
    {
        if (_queue.Count == 0)
        {
            _showing = false;
            return;
        }

        _showing = true;
        var (t, b) = _queue.Dequeue();
        Open(t, b);
    }

    private void Open(string title, string body)
    {
        _openFrame = Time.frameCount;
        _openTime = Time.unscaledTime;

        if (_canvas == null || _bodyText == null)
            Build();

        if (_titleText != null)
        {
            _titleText.text = title;
            _titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));
        }

        if (_bodyText != null)
            _bodyText.text = body;

        bool isLongText = body != null && (body.Length > 150 || body.Contains("\n"));
        if (_winRt != null)
            _winRt.sizeDelta = isLongText ? new Vector2(720f, 580f) : new Vector2(580f, 320f);
        if (_bodyText != null)
            _bodyText.alignment = isLongText ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;

        if (_windowGroup != null)
        {
            _windowGroup.alpha = 1f;
            _windowGroup.interactable = true;
            _windowGroup.blocksRaycasts = true;
        }

        if (_canvas != null)
            _canvas.gameObject.SetActive(true);

        if (_winRt != null)
            HorrorUI.TweenPopupIn(_winRt.gameObject, 0.88f, 0.24f);

        IsOpen = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        GameEvents.InteractPromptHidden?.Invoke();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void UpdateCloseInput()
    {
        if (!IsOpen) return;
        if (Time.frameCount <= _openFrame + 1 || (Time.unscaledTime - _openTime) < 0.35f) return;

        var kb = Keyboard.current;
        bool closePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                            || Input.GetKeyDown(KeyCode.E)
                            || Input.GetKeyDown(KeyCode.Escape);

        if (closePressed) Close();
    }

    public void Close()
    {
        _onPlayClick?.Invoke();
        if (_canvas != null) _canvas.gameObject.SetActive(false);
        Cleanup();
        ShowNext();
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

    private static TMP_Text MakeLabel(Transform parent, string name,
        float size, Color color, FontWeight weight,
        bool wrap, float spacing, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) t.font = HorrorUI.Font;
        t.fontSize = size;
        t.color = color;
        t.fontWeight = weight;
        t.alignment = TextAlignmentOptions.Center;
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
