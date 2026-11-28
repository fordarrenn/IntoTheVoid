using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interactive menu button item used by HorrorMenuController (SRP).
/// </summary>
public class HorrorMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    const float ButtonHeight = 60f;
    const float FontSize = 30f;
    const float HoverScale = 1.08f;
    const float HoverSpeed = 12f;

    string _text;
    TextMeshProUGUI _label;
    Action _onClick;
    HorrorMenuController _menu;
    float _want;
    float _shown;

    public static HorrorMenuButton Create(Transform parent, string text, Action onClick, HorrorMenuController menu)
    {
        var go = new GameObject("Action_" + text, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorrorMenuButton));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(720, ButtonHeight);
        var rootLe = go.AddComponent<LayoutElement>();
        rootLe.minHeight = ButtonHeight;
        rootLe.preferredHeight = ButtonHeight;

        var hit = go.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;

        var button = go.GetComponent<HorrorMenuButton>();
        button._menu = menu;
        button._onClick = onClick;
        button._text = text;
        button._label = HorrorUI.Label(go.transform, "Label", text, FontSize, HorrorUI.Idle, TextAlignmentOptions.Center, 10f, false);
        button._label.richText = true;
        var labelRt = button._label.rectTransform;
        labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0.5f);
        labelRt.pivot = new Vector2(0.5f, 0.5f);
        labelRt.anchoredPosition = Vector2.zero;
        labelRt.sizeDelta = new Vector2(720, ButtonHeight);
        button.SetCurrent(false);
        return button;
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        _shown = Mathf.Lerp(_shown, _want, 1f - Mathf.Exp(-HoverSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(_shown - _want) < 0.002f) _shown = _want;
        ApplyVisual();
    }

    public void SetCurrent(bool current)
    {
        _want = current ? 1f : 0f;
        if (!Application.isPlaying)
        {
            _shown = _want;
            ApplyVisual();
        }
    }

    void ApplyVisual()
    {
        if (_label == null) return;

        int dashAlpha = Mathf.RoundToInt(90f * _shown);
        string dash = $"<color=#FFFFFF{dashAlpha:X2}>-</color>";
        _label.text = $"{dash}   {_text}   {dash}";
        _label.fontSize = FontSize;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        _label.raycastTarget = false;
        _label.color = Color.Lerp(HorrorUI.Idle, Color.white, _shown);
        _label.ForceMeshUpdate();

        var rt = _label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(Mathf.Max(220f, _label.preferredWidth + 16f), ButtonHeight);

        float s = Mathf.Lerp(1f, HoverScale, _shown);
        transform.localScale = new Vector3(s, s, 1f);
    }

    public bool ContainsScreen(Vector2 screen)
    {
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screen, cam))
            return true;
        return _label != null && RectTransformUtility.RectangleContainsScreenPoint(_label.rectTransform, screen, cam);
    }

    public void Activate()
    {
        _menu?.PlayClick();
        _onClick?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData) => _menu?.Hover(this);

    public void OnPointerClick(PointerEventData eventData) => Activate();
}
