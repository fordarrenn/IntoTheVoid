using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the bottom-screen RPG dialogue box, portrait caching, and subtitle queue (SRP).
/// </summary>
public class DialogueBoxView
{
    private static readonly Color BoxBackgroundColor = new(0.06f, 0.06f, 0.06f, 0.92f);
    private static readonly Color NameBackgroundColor = new(0.08f, 0.08f, 0.08f, 0.96f);
    private static readonly Color BorderColor = new(0.22f, 0.22f, 0.22f, 0.75f);
    private static readonly Color PortraitFallbackColor = new(0.12f, 0.12f, 0.12f, 0.80f);

    private readonly MonoBehaviour _host;
    private readonly float _gapBetweenSubtitles;
    private readonly int _dialogueFontSize;
    private readonly int _speakerNameFontSize;

    private Canvas _canvas;
    private GameObject _root;
    private RawImage _portraitImage;
    private Image _portraitFrame;
    private TMP_Text _speakerNameText;
    private TMP_Text _bodyText;

    private string _currentSubtitle = "";
    private bool _showing = false;
    private Coroutine _coroutine;
    private readonly Queue<(string speaker, string body, float duration, string portraitId)> _queue = new();
    private readonly Dictionary<string, Texture2D> _portraitCache = new();

    public DialogueBoxView(MonoBehaviour host, float gapBetweenSubtitles, int dialogueFontSize, int speakerNameFontSize)
    {
        _host = host;
        _gapBetweenSubtitles = gapBetweenSubtitles;
        _dialogueFontSize = dialogueFontSize;
        _speakerNameFontSize = speakerNameFontSize;
    }

    public void Build()
    {
        _canvas = HorrorUI.Overlay("DialogueBoxCanvas", 115);
        _canvas.transform.SetParent(_host.transform, false);

        _root = new GameObject("DialogueRoot", typeof(RectTransform));
        var rootRt = _root.GetComponent<RectTransform>();
        rootRt.SetParent(_canvas.transform, false);
        rootRt.anchorMin = new Vector2(0.10f, 0f);
        rootRt.anchorMax = new Vector2(0.90f, 0f);
        rootRt.pivot = new Vector2(0.5f, 0f);
        rootRt.anchoredPosition = new Vector2(0f, 28f);
        rootRt.sizeDelta = new Vector2(0f, 160f);
        rootRt.localScale = Vector3.one;

        var borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var borderImg = borderGo.GetComponent<Image>();
        borderImg.sprite = HorrorUI.WhiteSprite;
        borderImg.color = BorderColor;
        borderImg.raycastTarget = false;
        var borderRt = borderGo.GetComponent<RectTransform>();
        borderRt.SetParent(rootRt, false);
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = new Vector2(-2f, -2f);
        borderRt.offsetMax = new Vector2(2f, 2f);
        borderRt.localScale = Vector3.one;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = HorrorUI.WhiteSprite;
        panelImg.color = BoxBackgroundColor;
        panelImg.raycastTarget = false;
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.SetParent(rootRt, false);
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        panelRt.localScale = Vector3.one;

        var portraitFrameGo = new GameObject("PortraitFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _portraitFrame = portraitFrameGo.GetComponent<Image>();
        _portraitFrame.sprite = HorrorUI.WhiteSprite;
        _portraitFrame.color = BorderColor;
        _portraitFrame.raycastTarget = false;
        var portraitFrameRt = portraitFrameGo.GetComponent<RectTransform>();
        portraitFrameRt.SetParent(panelRt, false);
        portraitFrameRt.anchorMin = new Vector2(0f, 0.5f);
        portraitFrameRt.anchorMax = new Vector2(0f, 0.5f);
        portraitFrameRt.pivot = new Vector2(0f, 0.5f);
        portraitFrameRt.anchoredPosition = new Vector2(14f, 0f);
        portraitFrameRt.sizeDelta = new Vector2(128f, 128f);
        portraitFrameRt.localScale = Vector3.one;

        var portraitGo = new GameObject("PortraitImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        _portraitImage = portraitGo.GetComponent<RawImage>();
        _portraitImage.color = PortraitFallbackColor;
        _portraitImage.raycastTarget = false;
        var portraitRt = portraitGo.GetComponent<RectTransform>();
        portraitRt.SetParent(portraitFrameRt, false);
        portraitRt.anchorMin = Vector2.zero;
        portraitRt.anchorMax = Vector2.one;
        portraitRt.offsetMin = new Vector2(3f, 3f);
        portraitRt.offsetMax = new Vector2(-3f, -3f);
        portraitRt.localScale = Vector3.one;

        var bodyGo = new GameObject("BodyText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(panelRt, false);
        _bodyText = bodyGo.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) _bodyText.font = HorrorUI.Font;
        _bodyText.fontSize = _dialogueFontSize;
        _bodyText.color = new Color(0.93f, 0.93f, 0.93f, 1f);
        _bodyText.fontWeight = FontWeight.Regular;
        _bodyText.alignment = TextAlignmentOptions.MidlineLeft;
        _bodyText.textWrappingMode = TextWrappingModes.Normal;
        _bodyText.raycastTarget = false;
        _bodyText.lineSpacing = 6f;
        _bodyText.characterSpacing = 1f;
        var bodyRt = bodyGo.GetComponent<RectTransform>();
        bodyRt.SetParent(panelRt, false);
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(158f, 16f);
        bodyRt.offsetMax = new Vector2(-24f, -16f);
        bodyRt.localScale = Vector3.one;

        var nameContainerGo = new GameObject("NameContainer",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
            typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var nameContainerImg = nameContainerGo.GetComponent<Image>();
        nameContainerImg.sprite = HorrorUI.WhiteSprite;
        nameContainerImg.color = NameBackgroundColor;
        nameContainerImg.raycastTarget = false;
        var nameContainerRt = nameContainerGo.GetComponent<RectTransform>();
        nameContainerRt.SetParent(rootRt, false);
        nameContainerRt.anchorMin = new Vector2(0f, 1f);
        nameContainerRt.anchorMax = new Vector2(0f, 1f);
        nameContainerRt.pivot = new Vector2(0f, 0f);
        nameContainerRt.anchoredPosition = new Vector2(14f, 4f);
        nameContainerRt.localScale = Vector3.one;

        var nameHlg = nameContainerGo.GetComponent<HorizontalLayoutGroup>();
        nameHlg.padding = new RectOffset(16, 16, 6, 6);
        nameHlg.childAlignment = TextAnchor.MiddleCenter;
        nameHlg.childForceExpandWidth = false;
        nameHlg.childForceExpandHeight = false;

        var nameCSF = nameContainerGo.GetComponent<ContentSizeFitter>();
        nameCSF.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        nameCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var nameBorderGo = new GameObject("NameBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var nameBorderImg = nameBorderGo.GetComponent<Image>();
        nameBorderImg.sprite = HorrorUI.WhiteSprite;
        nameBorderImg.color = BorderColor;
        nameBorderImg.raycastTarget = false;
        var nameBorderRt = nameBorderGo.GetComponent<RectTransform>();
        nameBorderRt.SetParent(nameContainerRt, false);
        nameBorderRt.anchorMin = Vector2.zero;
        nameBorderRt.anchorMax = Vector2.one;
        nameBorderRt.offsetMin = new Vector2(-2f, -2f);
        nameBorderRt.offsetMax = new Vector2(2f, 2f);
        nameBorderRt.localScale = Vector3.one;
        nameBorderGo.transform.SetAsFirstSibling();
        nameBorderGo.AddComponent<LayoutElement>().ignoreLayout = true;

        var nameTextGo = new GameObject("NameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        nameTextGo.transform.SetParent(nameContainerGo.transform, false);
        _speakerNameText = nameTextGo.GetComponent<TextMeshProUGUI>();
        if (HorrorUI.Font != null) _speakerNameText.font = HorrorUI.Font;
        _speakerNameText.fontSize = _speakerNameFontSize;
        _speakerNameText.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        _speakerNameText.fontWeight = FontWeight.Bold;
        _speakerNameText.alignment = TextAlignmentOptions.Center;
        _speakerNameText.textWrappingMode = TextWrappingModes.NoWrap;
        _speakerNameText.raycastTarget = false;
        _speakerNameText.characterSpacing = 3f;

        _canvas.gameObject.SetActive(false);
    }

    public void Enqueue(string speaker, string body, float duration, string portraitId)
    {
        if (string.IsNullOrWhiteSpace(body)) return;

        if (_showing && string.Equals(_currentSubtitle, body, StringComparison.Ordinal))
            return;

        foreach (var item in _queue)
        {
            if (string.Equals(item.body, body, StringComparison.Ordinal))
                return;
        }

        _queue.Enqueue((speaker, body, duration, portraitId));

        if (!_showing && _coroutine == null && _host != null)
            _coroutine = _host.StartCoroutine(ShowNextRoutine());
    }

    private IEnumerator ShowNextRoutine()
    {
        while (_queue.Count > 0)
        {
            var (speaker, body, duration, portraitId) = _queue.Dequeue();
            _currentSubtitle = body;
            _showing = true;

            UpdateContent(speaker, body, portraitId);
            if (_canvas != null)
                _canvas.gameObject.SetActive(true);
            HorrorUI.TweenSlideUp(_root, new Vector2(0f, 28f), -26f, 0.24f);

            yield return new WaitForSecondsRealtime(duration);

            if (_queue.Count > 0 && _gapBetweenSubtitles > 0f)
            {
                _showing = false;
                if (_canvas != null)
                    _canvas.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(_gapBetweenSubtitles);
            }
        }

        _currentSubtitle = "";
        _showing = false;
        if (_canvas != null)
            _canvas.gameObject.SetActive(false);
        _coroutine = null;

        GameEvents.PopupQueueFinished?.Invoke();
    }

    private void UpdateContent(string speaker, string body, string portraitId)
    {
        if (_speakerNameText != null)
            _speakerNameText.text = speaker ?? "";

        if (_bodyText != null)
            _bodyText.text = body ?? "";

        Texture2D portrait = LoadPortrait(portraitId);
        if (_portraitImage != null)
        {
            if (portrait != null)
            {
                _portraitImage.texture = portrait;
                _portraitImage.color = Color.white;
            }
            else
            {
                _portraitImage.texture = null;
                _portraitImage.color = PortraitFallbackColor;
            }
        }
    }

    private Texture2D LoadPortrait(string portraitId)
    {
        if (string.IsNullOrWhiteSpace(portraitId)) return null;
        if (_portraitCache.TryGetValue(portraitId, out var cached)) return cached;

        var tex = Resources.Load<Texture2D>("Portraits/" + portraitId);
        _portraitCache[portraitId] = tex;
        return tex;
    }

    public void Dispose()
    {
        if (_canvas != null) UnityEngine.Object.Destroy(_canvas.gameObject);
    }
}
