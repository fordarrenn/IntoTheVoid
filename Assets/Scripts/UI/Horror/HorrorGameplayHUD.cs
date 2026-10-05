using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HorrorGameplayHUD : MonoBehaviour
{
    public static HorrorGameplayHUD Instance { get; private set; }

    public bool InventoryOpen { get; private set; }

    Canvas _canvas;
    GameObject _prompt;
    TextMeshProUGUI _promptText;
    GameObject _inventory;
    Transform _slotsRoot;
    TextMeshProUGUI _detailName;
    TextMeshProUGUI _detailBody;
    TextMeshProUGUI _useLabel;
    readonly List<HorrorInventorySlot> _slots = new();
    int _selected;
    bool _usedFlash;
    float _usedUntil;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        var pause = GetComponent<PauseManager>();
        var menu = gameObject.AddComponent<HorrorMenuController>();
        menu.SetupPause(pause);
    }

    void OnEnable()
    {
        GameEvents.InteractPromptShown += ShowPrompt;
        GameEvents.InteractPromptHidden += HidePrompt;
        GameEvents.InventoryChanged += RefreshInventory;
    }

    void OnDisable()
    {
        GameEvents.InteractPromptShown -= ShowPrompt;
        GameEvents.InteractPromptHidden -= HidePrompt;
        GameEvents.InventoryChanged -= RefreshInventory;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        _canvas = HorrorUI.Overlay("HorrorHudCanvas", 40);
        BuildPrompt();
        BuildInventory();
        _prompt.SetActive(false);
        _inventory.SetActive(false);
    }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return;

        bool paused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;
        if (paused && InventoryOpen)
            SetInventory(false);

        if (paused) return;

        if (kb.iKey.wasPressedThisFrame)
            SetInventory(!InventoryOpen);
        else if (InventoryOpen && kb.escapeKey.wasPressedThisFrame)
            SetInventory(false);
        else if (InventoryOpen && kb.fKey.wasPressedThisFrame)
            UseSelected();

        if (_usedFlash && Time.unscaledTime >= _usedUntil)
        {
            _usedFlash = false;
            RefreshUseLabel();
        }
    }

    void BuildPrompt()
    {
        _prompt = new GameObject("InteractPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = _prompt.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = HorrorUI.Panel;
        img.raycastTarget = false;
        var rt = HorrorUI.Sized(_prompt, _canvas.transform, new Vector2(720, 420));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

        var border = HorrorUI.Image(_prompt.transform, "Border", Color.clear);
        border.gameObject.AddComponent<Outline>().effectColor = HorrorUI.Line;
        var borderRt = border.rectTransform;
        borderRt.offsetMin = new Vector2(10, 10);
        borderRt.offsetMax = new Vector2(-10, -10);

        var row = new GameObject("Message", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var rowRt = HorrorUI.Sized(row, _prompt.transform, new Vector2(420, 40));
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 14f;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        var key = new GameObject("Key", typeof(RectTransform));
        HorrorUI.Sized(key, row.transform, new Vector2(48, 28));
        HorrorUI.Label(key.transform, "KeyText", "[E]", 18, Color.white, TextAlignmentOptions.Center, 2f);

        var msg = new GameObject("PromptText", typeof(RectTransform));
        HorrorUI.Sized(msg, row.transform, new Vector2(280, 28));
        _promptText = HorrorUI.Label(msg.transform, "Text", "Open door", 18, Color.white, TextAlignmentOptions.Left, 4f);
    }

    void BuildInventory()
    {
        _inventory = new GameObject("Inventory", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = _inventory.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = HorrorUI.Panel;
        img.raycastTarget = true;
        var rt = HorrorUI.Sized(_inventory, _canvas.transform, new Vector2(980, 620));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

        var header = new GameObject("Header", typeof(RectTransform));
        var headerRt = HorrorUI.Stretch(header, _inventory.transform);
        headerRt.anchorMin = new Vector2(0.08f, 0.88f);
        headerRt.anchorMax = new Vector2(0.92f, 0.96f);
        HorrorUI.Label(header.transform, "Title", "INVENTORY", 16, Color.white, TextAlignmentOptions.Center, 16f);

        var body = new GameObject("Body", typeof(RectTransform));
        var bodyRt = HorrorUI.Stretch(body, _inventory.transform);
        bodyRt.anchorMin = new Vector2(0.08f, 0.16f);
        bodyRt.anchorMax = new Vector2(0.92f, 0.86f);

        var slots = new GameObject("Slots", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _slotsRoot = HorrorUI.Stretch(slots, body.transform);
        var slotsRt = (RectTransform)_slotsRoot;
        slotsRt.anchorMin = new Vector2(0f, 0f);
        slotsRt.anchorMax = new Vector2(0.52f, 1f);
        var v = slots.GetComponent<VerticalLayoutGroup>();
        v.spacing = 8f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = true;
        v.childControlHeight = false;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var detail = new GameObject("Detail", typeof(RectTransform));
        var detailRt = HorrorUI.Stretch(detail, body.transform);
        detailRt.anchorMin = new Vector2(0.56f, 0.05f);
        detailRt.anchorMax = new Vector2(1f, 0.95f);

        _detailName = HorrorUI.Label(detail.transform, "Name", "", 16, Color.white, TextAlignmentOptions.Center, 10f);
        var nameRt = _detailName.rectTransform;
        nameRt.anchorMin = new Vector2(0f, 0.62f);
        nameRt.anchorMax = new Vector2(1f, 0.78f);
        nameRt.offsetMin = nameRt.offsetMax = Vector2.zero;

        _detailBody = HorrorUI.Label(detail.transform, "Body", "", 14, HorrorUI.Dim, TextAlignmentOptions.Center, 2f);
        _detailBody.enableWordWrapping = true;
        var bodyLabelRt = _detailBody.rectTransform;
        bodyLabelRt.anchorMin = new Vector2(0.08f, 0.28f);
        bodyLabelRt.anchorMax = new Vector2(0.92f, 0.6f);
        bodyLabelRt.offsetMin = bodyLabelRt.offsetMax = Vector2.zero;

        _useLabel = HorrorUI.Label(detail.transform, "Use", "PRESS  F  TO USE", 13, HorrorUI.Muted, TextAlignmentOptions.Center, 6f);
        var useRt = _useLabel.rectTransform;
        useRt.anchorMin = new Vector2(0f, 0.08f);
        useRt.anchorMax = new Vector2(1f, 0.2f);
        useRt.offsetMin = useRt.offsetMax = Vector2.zero;

        var footer = HorrorUI.Label(_inventory.transform, "Footer", "[I]  CLOSE", 12, HorrorUI.Dim, TextAlignmentOptions.Right, 8f);
        var footerRt = footer.rectTransform;
        footerRt.anchorMin = new Vector2(0.6f, 0.04f);
        footerRt.anchorMax = new Vector2(0.94f, 0.12f);
        footerRt.offsetMin = footerRt.offsetMax = Vector2.zero;
    }

    void ShowPrompt(string text)
    {
        if (InventoryOpen) return;
        if (_promptText != null) _promptText.text = string.IsNullOrEmpty(text) ? "Interact" : text;
        if (_prompt != null) _prompt.SetActive(true);
    }

    void HidePrompt()
    {
        if (_prompt != null) _prompt.SetActive(false);
    }

    void SetInventory(bool open)
    {
        InventoryOpen = open;
        if (_inventory != null) _inventory.SetActive(open);
        if (open)
        {
            HidePrompt();
            _selected = 0;
            RefreshInventory();
        }
        GameEvents.UIBlockingInput?.Invoke(open);
    }

    void RefreshInventory()
    {
        if (_slotsRoot == null) return;

        foreach (var slot in _slots)
            Destroy(slot.gameObject);
        _slots.Clear();

        var items = PlayerInventory.Instance != null
            ? PlayerInventory.Instance.GetItems()
            : new List<InventoryItem>();

        for (int i = 0; i < 6; i++)
        {
            InventoryItem item = i < items.Count ? items[i] : null;
            var slot = HorrorInventorySlot.Create(_slotsRoot, item, this, i);
            _slots.Add(slot);
        }

        if (_selected >= _slots.Count) _selected = 0;
        Select(_selected);
    }

    public void Select(int index)
    {
        _selected = index;
        _usedFlash = false;
        for (int i = 0; i < _slots.Count; i++)
            _slots[i].SetCurrent(i == index);

        var item = _slots.Count > index ? _slots[index].Item : null;
        if (item == null)
        {
            _detailName.text = "EMPTY";
            _detailBody.text = "";
        }
        else
        {
            _detailName.text = item.displayName.ToUpper();
            _detailBody.text = item.description;
        }
        RefreshUseLabel();
    }

    void UseSelected()
    {
        if (_selected < 0 || _selected >= _slots.Count) return;
        var item = _slots[_selected].Item;
        if (item == null || PlayerInventory.Instance == null) return;

        bool usable = item.category == ItemCategory.HealthItem || item.category == ItemCategory.Consumable;
        if (!usable) return;
        if (!PlayerInventory.Instance.Remove(item.itemId)) return;

        _usedFlash = true;
        _usedUntil = Time.unscaledTime + 1.1f;
        RefreshUseLabel();
    }

    void RefreshUseLabel()
    {
        if (_useLabel == null) return;
        var item = _selected >= 0 && _selected < _slots.Count ? _slots[_selected].Item : null;
        if (_usedFlash)
            _useLabel.text = "ITEM USED";
        else if (item != null)
            _useLabel.text = "PRESS  F  TO USE";
        else
            _useLabel.text = "";
    }
}

public class HorrorInventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public InventoryItem Item { get; private set; }

    Image _frame;
    TextMeshProUGUI _label;
    HorrorGameplayHUD _hud;
    int _index;

    public static HorrorInventorySlot Create(Transform parent, InventoryItem item, HorrorGameplayHUD hud, int index)
    {
        var go = new GameObject(item == null ? "Empty" : item.itemId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorrorInventorySlot));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(0, 58);
        go.AddComponent<LayoutElement>().preferredHeight = 58;

        var slot = go.GetComponent<HorrorInventorySlot>();
        slot.Item = item;
        slot._hud = hud;
        slot._index = index;
        slot._frame = go.GetComponent<Image>();
        slot._frame.sprite = HorrorUI.WhiteSprite;
        slot._frame.color = new Color(0f, 0f, 0f, 0.64f);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.12f);
        outline.effectDistance = new Vector2(1f, -1f);

        slot._label = HorrorUI.Label(go.transform, "Label", item == null ? "" : item.displayName.ToUpper(), 13, HorrorUI.Dim, TextAlignmentOptions.Left, 6f);
        var labelRt = slot._label.rectTransform;
        labelRt.offsetMin = new Vector2(72, 0);
        labelRt.offsetMax = new Vector2(-16, 0);
        slot.SetCurrent(false);
        return slot;
    }

    public void SetCurrent(bool current)
    {
        bool empty = Item == null;
        _label.color = empty ? new Color(1f, 1f, 1f, 0.2f) : current ? Color.white : HorrorUI.Dim;
        var outline = GetComponent<Outline>();
        if (outline != null)
            outline.effectColor = current ? new Color(1f, 1f, 1f, 0.66f) : new Color(1f, 1f, 1f, 0.12f);
    }

    public void OnPointerEnter(PointerEventData eventData) => _hud.Select(_index);

    public void OnPointerClick(PointerEventData eventData) => _hud.Select(_index);
}
