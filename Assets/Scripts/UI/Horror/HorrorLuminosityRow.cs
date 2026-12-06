using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interactive HorrorUI slider row for controlling GlobalLuminosityController in Screen.Settings.
/// </summary>
public class HorrorLuminosityRow : MonoBehaviour, IPointerEnterHandler
{
    private const float RowWidth = 720f;
    private const float RowHeight = 60f;
    private const float HoverSpeed = 12f;

    private HorrorMenuController _menu;
    private TextMeshProUGUI _label;
    private TextMeshProUGUI _valueLabel;
    private Slider _slider;
    private Image _fill;
    private Image _handle;

    private bool _suppressCallback;
    private float _want;
    private float _shown;

    public static HorrorLuminosityRow Create(Transform parent, HorrorMenuController menu)
    {
        GlobalLuminosityController.EnsureInitialized();

        var go = new GameObject("Setting_Luminosity", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorrorLuminosityRow));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(RowWidth, RowHeight);

        var le = go.AddComponent<LayoutElement>();
        le.minHeight = RowHeight;
        le.preferredHeight = RowHeight;

        var hit = go.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;

        var row = go.GetComponent<HorrorLuminosityRow>();
        row._menu = menu;
        row.BuildChildren();
        row.SyncFromController(GlobalLuminosityController.NormalizedValue);
        row.SetCurrent(false);
        return row;
    }

    private void BuildChildren()
    {
        _label = HorrorUI.Label(transform, "Label", "LUMINOSITY", 24f, HorrorUI.Idle, TextAlignmentOptions.MidlineLeft, 8f, false);
        var labelRt = _label.rectTransform;
        labelRt.anchorMin = new Vector2(0.04f, 0f);
        labelRt.anchorMax = new Vector2(0.40f, 1f);
        labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;

        // Slider container
        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(SliderDragNotifier));
        var dragNotifier = sliderGo.GetComponent<SliderDragNotifier>();
        dragNotifier.Init(_menu);
        var sliderRt = sliderGo.GetComponent<RectTransform>();
        sliderRt.SetParent(transform, false);
        sliderRt.anchorMin = new Vector2(0.42f, 0.5f);
        sliderRt.anchorMax = new Vector2(0.84f, 0.5f);
        sliderRt.pivot = new Vector2(0.5f, 0.5f);
        sliderRt.sizeDelta = new Vector2(0f, 36f);
        sliderRt.offsetMin = new Vector2(0f, -18f);
        sliderRt.offsetMax = new Vector2(0f, 18f);

        _slider = sliderGo.GetComponent<Slider>();
        _slider.minValue = 0f;
        _slider.maxValue = 1f;
        _slider.wholeNumbers = false;
        _slider.navigation = new Navigation { mode = Navigation.Mode.None };

        // Thin track
        var bgImg = HorrorUI.Image(sliderRt, "Track", HorrorUI.Line, true);
        var bgRt = bgImg.rectTransform;
        bgRt.anchorMin = new Vector2(0f, 0.5f);
        bgRt.anchorMax = new Vector2(1f, 0.5f);
        bgRt.offsetMin = new Vector2(0f, -2f);
        bgRt.offsetMax = new Vector2(0f, 2f);

        // Fill Area
        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        var fillAreaRt = HorrorUI.Stretch(fillArea, sliderRt);
        fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRt.offsetMin = new Vector2(0f, -2f);
        fillAreaRt.offsetMax = new Vector2(0f, 2f);

        _fill = HorrorUI.Image(fillAreaRt, "Fill", HorrorUI.Active, false);
        _slider.fillRect = _fill.rectTransform;

        // Handle Slide Area
        var handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
        var handleAreaRt = HorrorUI.Stretch(handleArea, sliderRt);
        handleAreaRt.offsetMin = new Vector2(6f, 0f);
        handleAreaRt.offsetMax = new Vector2(-6f, 0f);

        var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var handleRt = handleGo.GetComponent<RectTransform>();
        handleRt.SetParent(handleAreaRt, false);
        handleRt.sizeDelta = new Vector2(12f, 26f);
        _handle = handleGo.GetComponent<Image>();
        _handle.sprite = HorrorUI.WhiteSprite;
        _handle.color = Color.white;
        _handle.raycastTarget = true;

        _slider.targetGraphic = _handle;
        _slider.handleRect = handleRt;
        _slider.onValueChanged.AddListener(OnSliderValueChanged);

        _valueLabel = HorrorUI.Label(transform, "Value", "50%", 22f, HorrorUI.Idle, TextAlignmentOptions.MidlineRight, 4f, false);
        var valRt = _valueLabel.rectTransform;
        valRt.anchorMin = new Vector2(0.85f, 0f);
        valRt.anchorMax = new Vector2(0.96f, 1f);
        valRt.offsetMin = valRt.offsetMax = Vector2.zero;
    }

    private void OnEnable()
    {
        GlobalLuminosityController.LuminosityChanged += SyncFromController;
        SyncFromController(GlobalLuminosityController.NormalizedValue);
    }

    private void OnDisable()
    {
        GlobalLuminosityController.LuminosityChanged -= SyncFromController;
        _menu?.SetLuminosityDragging(false);
    }

    private void Update()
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

    public void Step(float delta)
    {
        GlobalLuminosityController.Step(delta);
    }

    public bool ContainsScreen(Vector2 screen)
    {
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screen, cam);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _menu?.HoverLuminosity();
    }

    private void OnSliderValueChanged(float value)
    {
        if (_suppressCallback) return;
        GlobalLuminosityController.SetNormalized(value, true);
    }

    private void SyncFromController(float value)
    {
        _suppressCallback = true;
        if (_slider != null)
            _slider.value = value;
        if (_valueLabel != null)
            _valueLabel.text = $"{Mathf.RoundToInt(value * 100f)}%";
        _suppressCallback = false;
    }

    private void ApplyVisual()
    {
        Color textCol = Color.Lerp(HorrorUI.Idle, Color.white, _shown);
        if (_label != null) _label.color = textCol;
        if (_valueLabel != null) _valueLabel.color = Color.Lerp(HorrorUI.Muted, Color.white, _shown);
        if (_handle != null) _handle.color = Color.Lerp(HorrorUI.Muted, Color.white, _shown);
        if (_fill != null) _fill.color = Color.Lerp(HorrorUI.Muted, HorrorUI.Active, _shown);
    }

    private sealed class SliderDragNotifier : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler
    {
        private HorrorMenuController _menu;

        public void Init(HorrorMenuController menu) => _menu = menu;

        public void OnPointerDown(PointerEventData eventData) => _menu?.SetLuminosityDragging(true);
        public void OnPointerUp(PointerEventData eventData) => _menu?.SetLuminosityDragging(false);
        public void OnBeginDrag(PointerEventData eventData) => _menu?.SetLuminosityDragging(true);
        public void OnEndDrag(PointerEventData eventData) => _menu?.SetLuminosityDragging(false);
    }
}
