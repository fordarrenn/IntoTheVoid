using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HorrorLoadingUI : MonoBehaviour
{
    LoadingManager _loader;
    Image _fill;
    TextMeshProUGUI _ready;

    void Start()
    {
        _loader = GetComponent<LoadingManager>();

        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            HorrorUI.HideChildren(canvas.transform);

        var overlay = HorrorUI.Overlay("HorrorLoadingCanvas", 40);
        var bg = HorrorUI.Image(overlay.transform, "Background", HorrorUI.Bg, true);

        var stack = new GameObject("Loading", typeof(RectTransform));
        var stackRt = HorrorUI.Sized(stack, overlay.transform, new Vector2(480, 280));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);

        var sigil = HorrorUI.Sigil(stack.transform, 148);
        var sigilRt = sigil.rectTransform;
        sigilRt.anchorMin = sigilRt.anchorMax = new Vector2(0.5f, 0.78f);
        sigilRt.anchoredPosition = Vector2.zero;

        var copy = HorrorUI.Label(stack.transform, "Copy", "LOADING", 16, HorrorUI.Dim, TextAlignmentOptions.Center, 18f);
        var copyRt = copy.rectTransform;
        copyRt.anchorMin = new Vector2(0f, 0.38f);
        copyRt.anchorMax = new Vector2(1f, 0.52f);
        copyRt.offsetMin = copyRt.offsetMax = Vector2.zero;

        var bar = new GameObject("Progress", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var barRt = HorrorUI.Sized(bar, stack.transform, new Vector2(320, 2));
        barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0.22f);
        barRt.anchoredPosition = Vector2.zero;
        var barImg = bar.GetComponent<Image>();
        barImg.sprite = HorrorUI.WhiteSprite;
        barImg.color = new Color(0.72f, 0.79f, 0.82f, 0.12f);
        barImg.raycastTarget = false;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _fill = fillGo.GetComponent<Image>();
        _fill.sprite = HorrorUI.WhiteSprite;
        _fill.color = new Color(0.886f, 0.918f, 0.922f, 0.78f);
        _fill.raycastTarget = false;
        var fillRt = HorrorUI.Stretch(fillGo, bar.transform);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0f, 1f);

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
        float progress = 0f;
        if (_loader != null)
            progress = _loader.Progress;
        else
        {
            var slider = FindFirstObjectByType<Slider>();
            if (slider != null) progress = slider.value;
        }

        if (_fill != null)
        {
            var rt = _fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        if (_ready != null)
            _ready.alpha = progress >= 0.999f ? 1f : 0f;
    }
}
