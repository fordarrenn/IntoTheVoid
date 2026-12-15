using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Two-option HorrorUI decision overlay for the Rooftop finale ("Hold Architect's Hand" vs "Jump").
/// Matches HorrorMenuButton styling with a transparent background so the RooftopNight scene remains visible.
/// </summary>
public class EndingChoiceUI : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    private sealed class ChoiceButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        private const float ButtonHeight = 60f;
        private const float FontSize = 30f;
        private const float HoverScale = 1.08f;
        private const float HoverSpeed = 12f;

        public int Index;
        public string Text;
        public TextMeshProUGUI Label;
        public EndingChoiceUI Owner;

        private float _want;
        private float _shown;

        public void SetSelected(bool selected)
        {
            _want = selected ? 1f : 0f;
            if (!Application.isPlaying)
            {
                _shown = _want;
                ApplyVisual();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            _shown = Mathf.Lerp(_shown, _want, 1f - Mathf.Exp(-HoverSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(_shown - _want) < 0.002f) _shown = _want;
            ApplyVisual();
        }

        public void ApplyVisual()
        {
            if (Label == null) return;

            int dashAlpha = Mathf.RoundToInt(90f * _shown);
            string dash = $"<color=#FFFFFF{dashAlpha:X2}>-</color>";
            Label.text = $"{dash}   {Text}   {dash}";
            Label.fontSize = FontSize;
            Label.textWrappingMode = TextWrappingModes.NoWrap;
            Label.raycastTarget = false;
            Label.color = Color.Lerp(HorrorUI.Idle, Color.white, _shown);
            Label.ForceMeshUpdate();

            var rt = Label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(Mathf.Max(220f, Label.preferredWidth + 16f), ButtonHeight);

            float s = Mathf.Lerp(1f, HoverScale, _shown);
            transform.localScale = new Vector3(s, s, 1f);
        }

        public void OnPointerEnter(PointerEventData eventData) => Owner?.Select(Index, playSound: true);
        public void OnPointerClick(PointerEventData eventData) => Owner?.Confirm(Index);
    }

    private Canvas _canvas;
    private GameObject _rootPanel;
    private readonly List<ChoiceButton> _buttons = new();
    private int _selectedIndex;
    private Action<int> _onChosen;

    public void ShowChoices(string promptTitle, string optionALabel, string optionBLabel, Action<int> onChosen)
    {
        _onChosen = onChosen;
        IsActive = true;

        GameEvents.IsInputBlocked = true;
        GameEvents.UIBlockingInput?.Invoke(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildUI(promptTitle, optionALabel, optionBLabel);
        Select(0, playSound: false);
    }

    private void OnDestroy()
    {
        IsActive = false;
    }

    private void Update()
    {
        if (!IsActive || _rootPanel == null || !_rootPanel.activeInHierarchy) return;

        var kb = Keyboard.current;
        bool up = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
                  || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        bool down = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        bool submit = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                      || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);

        if (up)
            Select((_selectedIndex - 1 + _buttons.Count) % _buttons.Count, playSound: true);
        else if (down)
            Select((_selectedIndex + 1) % _buttons.Count, playSound: true);
        else if (submit)
            Confirm(_selectedIndex);
    }

    private void BuildUI(string promptTitle, string optionALabel, string optionBLabel)
    {
        if (_canvas != null)
            Destroy(_canvas.gameObject);

        _buttons.Clear();

        _canvas = HorrorUI.Overlay("EndingChoiceCanvas", 340);
        _rootPanel = new GameObject("ChoicePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bg = _rootPanel.GetComponent<Image>();
        bg.sprite = HorrorUI.WhiteSprite;
        bg.color = new Color(0f, 0f, 0f, 0.2f);
        bg.raycastTarget = true;
        HorrorUI.Stretch(_rootPanel, _canvas.transform);

        var stack = new GameObject("Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var stackRt = HorrorUI.Sized(stack, _rootPanel.transform, new Vector2(860f, 320f));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);
        stackRt.anchoredPosition = Vector2.zero;

        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 16f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        if (!string.IsNullOrWhiteSpace(promptTitle))
        {
            var titleGo = new GameObject("PromptTitle", typeof(RectTransform), typeof(LayoutElement));
            titleGo.transform.SetParent(stack.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.sizeDelta = new Vector2(860f, 48f);
            var le = titleGo.GetComponent<LayoutElement>();
            le.preferredWidth = 860f;
            le.preferredHeight = 48f;

            var titleTmp = HorrorUI.Label(titleGo.transform, "Title", promptTitle, 18f, HorrorUI.Muted, TextAlignmentOptions.Center, 14f);
            titleTmp.raycastTarget = false;
            titleTmp.enableWordWrapping = true;
        }

        _buttons.Add(CreateOptionButton(stack.transform, 0, optionALabel));
        _buttons.Add(CreateOptionButton(stack.transform, 1, optionBLabel));

        LayoutRebuilder.ForceRebuildLayoutImmediate(stackRt);
        HorrorUI.TweenPopupIn(stack, 0.90f, 0.28f);
    }

    private ChoiceButton CreateOptionButton(Transform parent, int index, string labelText)
    {
        var row = new GameObject($"Choice_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        var rt = row.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(720f, 60f);

        var le = row.GetComponent<LayoutElement>();
        le.minHeight = 60f;
        le.preferredHeight = 60f;
        le.preferredWidth = 720f;

        var hit = row.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;

        var label = HorrorUI.Label(row.transform, "Label", labelText, 30f, HorrorUI.Idle, TextAlignmentOptions.Center, 10f, false);
        label.richText = true;
        var labelRt = label.rectTransform;
        labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0.5f);
        labelRt.pivot = new Vector2(0.5f, 0.5f);
        labelRt.anchoredPosition = Vector2.zero;
        labelRt.sizeDelta = new Vector2(720f, 60f);

        var btn = row.AddComponent<ChoiceButton>();
        btn.Index = index;
        btn.Text = labelText;
        btn.Label = label;
        btn.Owner = this;
        btn.ApplyVisual();
        return btn;
    }

    private void Select(int index, bool playSound)
    {
        if (index < 0 || index >= _buttons.Count) return;

        bool changed = _selectedIndex != index;
        _selectedIndex = index;

        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].SetSelected(i == _selectedIndex);

        if (playSound && changed)
            MenuButtonAudio.PlaySelect(_buttons[_selectedIndex].gameObject);
    }

    private void Confirm(int index)
    {
        if (!IsActive) return;

        MenuButtonAudio.PlayClick();
        IsActive = false;

        var callback = _onChosen;
        _onChosen = null;

        if (_canvas != null)
            Destroy(_canvas.gameObject);

        callback?.Invoke(index);
    }
}
