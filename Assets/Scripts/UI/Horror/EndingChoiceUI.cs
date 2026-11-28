using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Two-option HorrorUI decision overlay for the Rooftop finale ("Hold Architect's Hand" vs "Jump").
/// Supports both mouse hover/click and keyboard (W/S/Up/Down + Enter/Space).
/// </summary>
public class EndingChoiceUI : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    private sealed class ChoiceButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public int Index;
        public TextMeshProUGUI Label;
        public Image LeftLine;
        public Image RightLine;
        public EndingChoiceUI Owner;

        public void SetSelected(bool selected)
        {
            if (Label != null)
            {
                Label.color = selected ? HorrorUI.Active : HorrorUI.Idle;
                Label.characterSpacing = selected ? 14f : 8f;
            }
            if (LeftLine != null) LeftLine.enabled = selected;
            if (RightLine != null) RightLine.enabled = selected;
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
        bg.color = HorrorUI.Panel;
        bg.raycastTarget = true;
        HorrorUI.Stretch(_rootPanel, _canvas.transform);

        var stack = new GameObject("Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var stackRt = HorrorUI.Sized(stack, _rootPanel.transform, new Vector2(760f, 360f));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);
        stackRt.anchoredPosition = Vector2.zero;

        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 28f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        if (!string.IsNullOrWhiteSpace(promptTitle))
        {
            var titleGo = new GameObject("PromptTitle", typeof(RectTransform), typeof(LayoutElement));
            titleGo.transform.SetParent(stack.transform, false);
            titleGo.GetComponent<LayoutElement>().preferredHeight = 64f;
            var titleTmp = HorrorUI.Label(titleGo.transform, "Title", promptTitle, 24f, HorrorUI.Muted, TextAlignmentOptions.Center, 10f);
            titleTmp.enableWordWrapping = true;
        }

        _buttons.Add(CreateOptionButton(stack.transform, 0, optionALabel));
        _buttons.Add(CreateOptionButton(stack.transform, 1, optionBLabel));
    }

    private ChoiceButton CreateOptionButton(Transform parent, int index, string labelText)
    {
        var row = new GameObject($"Choice_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 64f;

        var hit = row.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        var label = HorrorUI.Label(row.transform, "Label", labelText, 24f, HorrorUI.Idle, TextAlignmentOptions.Center, 8f);
        var left = CreateNeedle(row.transform, "LeftLine", -260f);
        var right = CreateNeedle(row.transform, "RightLine", 260f);

        var btn = row.AddComponent<ChoiceButton>();
        btn.Index = index;
        btn.Label = label;
        btn.LeftLine = left;
        btn.RightLine = right;
        btn.Owner = this;
        return btn;
    }

    private static Image CreateNeedle(Transform parent, string name, float offsetX)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = HorrorUI.NeedleSprite;
        img.color = HorrorUI.Line;
        img.raycastTarget = false;
        var rt = HorrorUI.Sized(go, parent, new Vector2(88f, 10f));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(offsetX, 0f);
        return img;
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
