using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HorrorLoadingUI : MonoBehaviour
{
    LoadingManager _loader;
    Image _fill;
    TextMeshProUGUI _ready;
    float _shown;

    void Start()
    {
        _loader = GetComponent<LoadingManager>();

        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            HorrorUI.HideChildren(canvas.transform);

        var overlay = HorrorUI.Overlay("HorrorLoadingCanvas", 40);
        var bg = HorrorUI.Image(overlay.transform, "Background", HorrorUI.Bg, true);

        var stack = new GameObject("Loading", typeof(RectTransform));
        var stackRt = HorrorUI.Sized(stack, overlay.transform, new Vector2(560, 420));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);

        var logo = Resources.Load<Texture2D>("HorrorUI/LogoLoading");
        MaskableGraphic mark = logo != null
            ? HorrorUI.Picture(stack.transform, 240, logo)
            : HorrorUI.Sigil(stack.transform, 148);
        var markRt = mark.rectTransform;
        markRt.anchorMin = markRt.anchorMax = new Vector2(0.5f, 0.72f);
        markRt.anchoredPosition = Vector2.zero;

        var bar = new GameObject("Progress", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var barRt = HorrorUI.Sized(bar, stack.transform, new Vector2(360, 4));
        barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0.22f);
        barRt.anchoredPosition = Vector2.zero;
        var barImg = bar.GetComponent<Image>();
        barImg.sprite = HorrorUI.WhiteSprite;
        barImg.color = new Color(0.72f, 0.79f, 0.82f, 0.18f);
        barImg.raycastTarget = false;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _fill = fillGo.GetComponent<Image>();
        _fill.sprite = HorrorUI.WhiteSprite;
        _fill.color = new Color(0.886f, 0.918f, 0.922f, 0.9f);
        _fill.raycastTarget = false;
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Horizontal;
        _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        _fill.fillAmount = 0f;
        HorrorUI.Stretch(fillGo, bar.transform);

        _ready = HorrorUI.Label(stack.transform, "Ready", "READY", 12, HorrorUI.Dim, TextAlignmentOptions.Center, 14f);
        var readyRt = _ready.rectTransform;
        readyRt.anchorMin = new Vector2(0f, 0f);
        readyRt.anchorMax = new Vector2(1f, 0.14f);
        readyRt.offsetMin = readyRt.offsetMax = Vector2.zero;
        _ready.alpha = 0f;

        bg.transform.SetAsFirstSibling();
    }

    void Update()
    {
        float progress = _loader != null ? _loader.Progress : 0f;
        _shown = Mathf.MoveTowards(_shown, Mathf.Clamp01(progress), Time.unscaledDeltaTime * 0.8f);

        if (_fill != null)
            _fill.fillAmount = _shown;

        if (_ready != null)
            _ready.alpha = _shown >= 0.999f ? 1f : 0f;
    }
}
