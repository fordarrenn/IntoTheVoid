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
        // Outer pill — dynamic background that wraps its content
        _prompt = new GameObject("InteractPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = _prompt.GetComponent<Image>();
        img.sprite = HorrorUI.WhiteSprite;
        img.color = HorrorUI.Panel;
        img.raycastTarget = false;

        var rt = _prompt.GetComponent<RectTransform>();
        rt.SetParent(_canvas.transform, false);
        // Centered horizontally, lower portion of the screen
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.18f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0, 46);

        // Content size fitter so width follows text
        var csf = _prompt.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        var hlg = _prompt.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 10f;
        hlg.padding = new RectOffset(20, 20, 0, 0);
        hlg.childControlWidth = true;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Inset border
        var border = HorrorUI.Image(_prompt.transform, "Border", Color.clear);
        var borderLe = border.gameObject.AddComponent<LayoutElement>();
        borderLe.ignoreLayout = true;
        var outline = border.gameObject.AddComponent<Outline>();
        outline.effectColor = HorrorUI.Line;
        outline.effectDistance = new Vector2(1, -1);
        var borderRt = border.rectTransform;
        borderRt.offsetMin = new Vector2(4, 4);
        borderRt.offsetMax = new Vector2(-4, -4);

        // [E] badge
        var key = new GameObject("Key", typeof(RectTransform));
        key.transform.SetParent(_prompt.transform, false);
        var keyLe = key.AddComponent<LayoutElement>();
        keyLe.preferredWidth = 34f;
        keyLe.preferredHeight = 28f;
        HorrorUI.Label(key.transform, "KeyText", "[E]", 15, HorrorUI.Active, TextAlignmentOptions.Center, 1f, stretch: true);

        // Action description
        var textObj = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(_prompt.transform, false);
        _promptText = textObj.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) _promptText.font = HorrorUI.Font;
        _promptText.text = "Interact";
        _promptText.fontSize = 15;
        _promptText.fontWeight = FontWeight.Light;
        _promptText.color = HorrorUI.Muted;
        _promptText.alignment = TextAlignmentOptions.MidlineLeft;
        _promptText.characterSpacing = 2f;
        _promptText.raycastTarget = false;
        _promptText.textWrappingMode = TextWrappingModes.NoWrap;
        _promptText.rectTransform.sizeDelta = new Vector2(0, 28);
    }

    void ShowPrompt(string text)
    {
        if (InventoryOpen) return;

        string cleanText = text;
        if (!string.IsNullOrEmpty(cleanText))
        {
            if (cleanText.Equals("Clicked E to open", System.StringComparison.OrdinalIgnoreCase))
                cleanText = "Read Letter";
            else
                cleanText = cleanText.Replace("[E]", "").Replace("[e]", "").Trim();
        }

        if (string.IsNullOrEmpty(cleanText)) cleanText = "Interact";

        if (_promptText != null)
        {
            _promptText.text = cleanText;
            _promptText.ForceMeshUpdate();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_promptText.rectTransform);
        }

        if (_prompt != null)
        {
            _prompt.SetActive(true);
            var rt = _prompt.GetComponent<RectTransform>();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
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
