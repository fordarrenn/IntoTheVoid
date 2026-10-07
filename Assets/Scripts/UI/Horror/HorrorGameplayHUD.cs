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
