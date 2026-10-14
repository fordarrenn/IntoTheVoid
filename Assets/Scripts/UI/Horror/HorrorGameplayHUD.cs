using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HorrorGameplayHUD : MonoBehaviour
{
    public static HorrorGameplayHUD Instance { get; private set; }

    public bool InventoryOpen => HorrorInventoryUI.Instance != null && HorrorInventoryUI.Instance.IsOpen;

    Canvas _canvas;
    GameObject _prompt;
    TextMeshProUGUI _promptText;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        var pause = GetComponent<PauseManager>();
        if (GetComponent<HorrorMenuController>() == null)
        {
            var menu = gameObject.AddComponent<HorrorMenuController>();
            menu.SetupPause(pause);
        }

        if (GetComponent<HorrorInventoryUI>() == null)
            gameObject.AddComponent<HorrorInventoryUI>();
    }

    void OnEnable()
    {
        GameEvents.InteractPromptShown += ShowPrompt;
        GameEvents.InteractPromptHidden += HidePrompt;
        GameEvents.UIBlockingInput += OnUiBlock;
    }

    void OnDisable()
    {
        GameEvents.InteractPromptShown -= ShowPrompt;
        GameEvents.InteractPromptHidden -= HidePrompt;
        GameEvents.UIBlockingInput -= OnUiBlock;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        _canvas = HorrorUI.Overlay("HorrorHudCanvas", 40);
        BuildPrompt();
        _prompt.SetActive(false);
    }

    void BuildPrompt()
    {
        // Outer pill — tight around the text
        _prompt = new GameObject("InteractPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = _prompt.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = HorrorUI.Panel;
        img.raycastTarget = false;

        // Size: just wide enough for [E] + text, short enough to look clean
        var rt = HorrorUI.Sized(_prompt, _canvas.transform, new Vector2(320, 52));
        // Bottom-center of screen
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.18f);
        rt.anchoredPosition = Vector2.zero;

        var border = HorrorUI.Image(_prompt.transform, "Border", Color.clear);
        border.gameObject.AddComponent<Outline>().effectColor = HorrorUI.Line;
        var borderRt = border.rectTransform;
        borderRt.offsetMin = new Vector2(6, 6);
        borderRt.offsetMax = new Vector2(-6, -6);

        // Horizontal row: [E] label + action text
        var row = new GameObject("Message", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var rowRt = HorrorUI.Sized(row, _prompt.transform, new Vector2(300, 36));
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = Vector2.zero;
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 10f;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.padding = new RectOffset(8, 8, 0, 0);

        // [E] badge
        var key = new GameObject("Key", typeof(RectTransform));
        HorrorUI.Sized(key, row.transform, new Vector2(36, 28));
        var keyLbl = HorrorUI.Label(key.transform, "KeyText", "[E]", 15, HorrorUI.Active, TextAlignmentOptions.Center, 1f);

        // Action description
        var msg = new GameObject("PromptText", typeof(RectTransform));
        HorrorUI.Sized(msg, row.transform, new Vector2(230, 28));
        _promptText = HorrorUI.Label(msg.transform, "Text", "Interact", 15, HorrorUI.Muted, TextAlignmentOptions.Left, 2f);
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

    void OnUiBlock(bool blocking)
    {
        if (blocking) HidePrompt();
    }
}
