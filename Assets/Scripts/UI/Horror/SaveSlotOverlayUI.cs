using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// In-game HorrorUI overlay opened by Vending Machines to let the player
/// choose a save slot (Slot 1-3) before consuming a Coin and saving.
/// </summary>
public class SaveSlotOverlayUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private sealed class SlotButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public int Index;
        public TextMeshProUGUI Label;
        public Image LeftLine;
        public Image RightLine;
        public SaveSlotOverlayUI Owner;

        public void SetSelected(bool selected)
        {
            if (Label != null)
            {
                Label.color = selected ? HorrorUI.Active : HorrorUI.Idle;
                Label.characterSpacing = selected ? 6f : 3f;
            }
            if (LeftLine != null) LeftLine.enabled = selected;
            if (RightLine != null) RightLine.enabled = selected;
        }

        public void OnPointerEnter(PointerEventData eventData) => Owner?.Select(Index, playSound: true);
        public void OnPointerClick(PointerEventData eventData) => Owner?.Activate(Index);
    }

    private static SaveSlotOverlayUI _instance;

    private Canvas _canvas;
    private readonly List<SlotButton> _buttons = new();
    private int _selectedIndex;
    private Action<string> _onSlotConfirmed;
    private Action _onCancelled;
    private bool _prevInputBlocked;
    private CursorLockMode _prevLockMode;
    private bool _prevCursorVisible;

    public static void OpenSaveOverlay(Action<string> onSlotConfirmed, Action onCancelled = null)
    {
        if (_instance == null)
        {
            var go = new GameObject("[SaveSlotOverlayUI]");
            _instance = go.AddComponent<SaveSlotOverlayUI>();
        }

        _instance.Open(onSlotConfirmed, onCancelled);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        IsOpen = false;
    }

    private void Open(Action<string> onSlotConfirmed, Action onCancelled)
    {
        _onSlotConfirmed = onSlotConfirmed;
        _onCancelled = onCancelled;

        if (!IsOpen)
        {
            _prevInputBlocked = GameEvents.IsInputBlocked;
            _prevLockMode = Cursor.lockState;
            _prevCursorVisible = Cursor.visible;
        }

        IsOpen = true;
        GameEvents.IsInputBlocked = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildUI();
        Select(0, playSound: false);
    }

    private void Update()
    {
        if (!IsOpen || _canvas == null) return;

        var kb = Keyboard.current;
        bool up = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
                  || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        bool down = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        bool submit = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                      || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        bool cancel = (kb != null && kb.escapeKey.wasPressedThisFrame)
                      || Input.GetKeyDown(KeyCode.Escape);

        if (up)
            Select((_selectedIndex - 1 + _buttons.Count) % _buttons.Count, playSound: true);
        else if (down)
            Select((_selectedIndex + 1) % _buttons.Count, playSound: true);
        else if (submit)
            Activate(_selectedIndex);
        else if (cancel)
            CloseAndCancel();
    }

    private void BuildUI()
    {
        if (_canvas != null)
            Destroy(_canvas.gameObject);

        _buttons.Clear();

        _canvas = HorrorUI.Overlay("SaveSlotOverlayCanvas", 330);
        var panel = new GameObject("SavePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bg = panel.GetComponent<Image>();
        bg.sprite = HorrorUI.WhiteSprite;
        bg.color = HorrorUI.Panel;
        bg.raycastTarget = true;
        HorrorUI.Stretch(panel, _canvas.transform);

        var stack = new GameObject("Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var stackRt = HorrorUI.Sized(stack, panel.transform, new Vector2(920f, 440f));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);
        stackRt.anchoredPosition = Vector2.zero;

        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 22f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var titleGo = new GameObject("Title", typeof(RectTransform), typeof(LayoutElement));
        titleGo.transform.SetParent(stack.transform, false);
        titleGo.GetComponent<LayoutElement>().preferredHeight = 46f;
        HorrorUI.Label(titleGo.transform, "TitleText", "SAVE GAME", 30f, HorrorUI.Active, TextAlignmentOptions.Center, 12f);

        var subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(LayoutElement));
        subGo.transform.SetParent(stack.transform, false);
        subGo.GetComponent<LayoutElement>().preferredHeight = 28f;
        HorrorUI.Label(subGo.transform, "SubtitleText", "INSERT 1 COIN TO SAVE", 16f, HorrorUI.Muted, TextAlignmentOptions.Center, 6f);

        var saveMgr = SaveManager.EnsureInstance();
        string[] slots = SaveManager.DefaultSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            var info = saveMgr.GetSlotInfo(slots[i]);
            string displayArea = !string.IsNullOrEmpty(info.areaId) ? info.areaId : info.sceneName;
            string label = info.exists
                ? $"SLOT {i + 1}  —  {SaveManager.FormatSceneDisplayName(displayArea)} ({info.saveTimestamp})"
                : $"SLOT {i + 1}  —  EMPTY";
            CreateButton(stack.transform, i, label);
        }

        CreateButton(stack.transform, slots.Length, "CANCEL");
        LayoutRebuilder.ForceRebuildLayoutImmediate(stackRt);
        HorrorUI.TweenPopupIn(stack, 0.92f, 0.24f);
    }

    private void CreateButton(Transform parent, int index, string text)
    {
        var row = new GameObject($"Button_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 54f;

        var hit = row.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = Color.clear;
        hit.raycastTarget = true;

        var label = HorrorUI.Label(row.transform, "Label", text, 21f, HorrorUI.Idle, TextAlignmentOptions.Center, 3f);
        label.enableWordWrapping = false;

        var leftLine = CreateHairline(row.transform, "LeftLine", new Vector2(0f, 0.5f), new Vector2(48f, 0f));
        var rightLine = CreateHairline(row.transform, "RightLine", new Vector2(1f, 0.5f), new Vector2(-48f, 0f));

        var btn = row.AddComponent<SlotButton>();
        btn.Index = index;
        btn.Label = label;
        btn.LeftLine = leftLine;
        btn.RightLine = rightLine;
        btn.Owner = this;
        _buttons.Add(btn);
    }

    private static Image CreateHairline(Transform parent, string name, Vector2 anchor, Vector2 offset)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = new Color(HorrorUI.Active.r, HorrorUI.Active.g, HorrorUI.Active.b, 0.72f);
        img.raycastTarget = false;
        img.enabled = false;

        var rt = HorrorUI.Sized(go, parent, new Vector2(56f, 1.5f));
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = offset;
        return img;
    }

    private void Select(int index, bool playSound)
    {
        if (_buttons.Count == 0) return;
        _selectedIndex = Mathf.Clamp(index, 0, _buttons.Count - 1);

        if (playSound)
            AudioUtility.PlaySFX(AudioUtility.LoadClip("menu_select_sfx"), Vector3.zero);

        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].SetSelected(i == _selectedIndex);
    }

    private void Activate(int index)
    {
        AudioUtility.PlaySFX(AudioUtility.LoadClip("menu_click_sfx"), Vector3.zero);

        if (index >= 0 && index < SaveManager.DefaultSlots.Length)
        {
            string slot = SaveManager.DefaultSlots[index];
            var callback = _onSlotConfirmed;
            CloseInternal();
            callback?.Invoke(slot);
        }
        else
        {
            CloseAndCancel();
        }
    }

    private void CloseAndCancel()
    {
        var cancelCb = _onCancelled;
        CloseInternal();
        cancelCb?.Invoke();
    }

    private void CloseInternal()
    {
        IsOpen = false;
        _onSlotConfirmed = null;
        _onCancelled = null;

        if (_canvas != null)
        {
            Destroy(_canvas.gameObject);
            _canvas = null;
        }
        _buttons.Clear();

        GameEvents.IsInputBlocked = _prevInputBlocked;
        Cursor.lockState = _prevLockMode;
        Cursor.visible = _prevCursorVisible;
    }
}
