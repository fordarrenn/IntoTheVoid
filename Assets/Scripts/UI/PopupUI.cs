using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Self-building popup banner. Listens to GameEvents.ShowPopup.
/// Attach this component to any active GameObject in the scene (e.g. LevelManager).
/// No manual UI setup required — it creates its own Canvas at runtime.
/// </summary>
public class PopupUI : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] float fadeInDuration  = 0.15f;
    [SerializeField] float holdDuration    = 2.5f;
    [SerializeField] float fadeOutDuration = 0.4f;

    // Built at runtime
    private CanvasGroup  _canvasGroup;
    private TMP_Text     _titleText;
    private TMP_Text     _bodyText;

    private Coroutine _activeCoroutine;
    private readonly Queue<(string title, string body)> _queue = new();
    private bool _showing;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake()  => BuildUI();

    void OnEnable()  => GameEvents.ShowPopup += EnqueuePopup;
    void OnDisable() => GameEvents.ShowPopup -= EnqueuePopup;

    // ── Self-building UI ──────────────────────────────────────────────────────

    void BuildUI()
    {
        // Overlay canvas (sort order 50 so it appears above HUD at 40)
        var canvas = HorrorUI.Overlay("PopupCanvas", 50);
        DontDestroyOnLoad(canvas.gameObject); // survive scene transitions

        // ── Panel ────────────────────────────────────────────────────────────
        var panel = new GameObject("PopupPanel",
            typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(CanvasGroup));

        var img = panel.GetComponent<Image>();
        img.sprite        = HorrorUI.WhiteSprite;
        img.color         = HorrorUI.Panel;
        img.raycastTarget = false;

        // Centred near top of screen
        var rt = HorrorUI.Sized(panel, canvas.transform, new Vector2(620, 108));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.87f);
        rt.anchoredPosition = Vector2.zero;

        _canvasGroup       = panel.GetComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;

        // Subtle border
        var border = HorrorUI.Image(panel.transform, "Border", Color.clear);
        border.gameObject.AddComponent<Outline>().effectColor = HorrorUI.Line;
        border.rectTransform.offsetMin = new Vector2(5, 5);
        border.rectTransform.offsetMax = new Vector2(-5, -5);

        // ── Content area ──────────────────────────────────────────────────────
        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var cRt = content.GetComponent<RectTransform>();
        cRt.SetParent(panel.transform, false);
        cRt.anchorMin  = Vector2.zero;
        cRt.anchorMax  = Vector2.one;
        cRt.offsetMin  = new Vector2(20, 8);
        cRt.offsetMax  = new Vector2(-20, -8);
        cRt.localScale = Vector3.one;

        var vg = content.GetComponent<VerticalLayoutGroup>();
        vg.childAlignment      = TextAnchor.MiddleCenter;
        vg.spacing             = 2f;
        vg.childForceExpandWidth  = true;
        vg.childForceExpandHeight = false;
        vg.padding = new RectOffset(0, 0, 6, 6);

        // ── Title text ────────────────────────────────────────────────────────
        var titleGo = new GameObject("Title",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(content.transform, false);
        _titleText = titleGo.GetComponent<TextMeshProUGUI>();
        ApplyTextStyle(_titleText, 17, HorrorUI.Active, FontWeight.Bold, false);
        var titleEl = titleGo.AddComponent<LayoutElement>();
        titleEl.preferredHeight = 26;

        // ── Body text ─────────────────────────────────────────────────────────
        var bodyGo = new GameObject("Body",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(content.transform, false);
        _bodyText = bodyGo.GetComponent<TextMeshProUGUI>();
        ApplyTextStyle(_bodyText, 14, HorrorUI.Muted, FontWeight.Light, true);
        var bodyEl = bodyGo.AddComponent<LayoutElement>();
        bodyEl.preferredHeight  = 44;
        bodyEl.flexibleHeight   = 1;
    }

    static void ApplyTextStyle(TMP_Text tmp, float size, Color color, FontWeight weight, bool wrap)
    {
        if (HorrorUI.Font != null) tmp.font = HorrorUI.Font;
        tmp.fontSize          = size;
        tmp.color             = color;
        tmp.fontWeight        = weight;
        tmp.alignment         = TextAlignmentOptions.Center;
        tmp.characterSpacing  = 4f;
        tmp.raycastTarget     = false;
        tmp.enableWordWrapping = wrap;
        tmp.text              = "";
    }

    // ── Queue / display logic ──────────────────────────────────────────────────

    void EnqueuePopup(string title, string body)
    {
        _queue.Enqueue((title, body));
        if (!_showing) StartNext();
    }

    void StartNext()
    {
        if (_queue.Count == 0) { _showing = false; return; }
        _showing = true;

        var (title, body) = _queue.Dequeue();
        if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
        _activeCoroutine = StartCoroutine(ShowRoutine(title, body));
    }

    IEnumerator ShowRoutine(string title, string body)
    {
        // Hide title row if empty
        _titleText.text                  = title;
        _titleText.transform.parent.gameObject
            .GetComponent<LayoutElement>(); // reference kept for clarity
        _titleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(title));

        _bodyText.text = body;

        yield return Fade(0f, 1f, fadeInDuration);
        yield return new WaitForSecondsRealtime(holdDuration);
        yield return Fade(1f, 0f, fadeOutDuration);

        StartNext();
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        _canvasGroup.alpha = to;
    }
}