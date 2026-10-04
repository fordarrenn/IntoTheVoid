using System.Collections;
using TMPro;
using UnityEngine;

public class PopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] CanvasGroup popupCanvas;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;

    // BETA TEST WITH TIME
    [Header("Timing")]
    [SerializeField] float fadeInDuration = 0.15f;
    [SerializeField] float holdDuration = 2.2f;
    [SerializeField] float fadeOutDuration = 0.4f;

    private Coroutine _activeCoroutine;
    private readonly System.Collections.Generic.Queue<(string title, string body)> _queue = new();
    private bool _showing = false;

    void OnEnable()
    {
        GameEvents.ShowPopup += EnqueuePopup;
    }

    void OnDisable()
    {
        GameEvents.ShowPopup -= EnqueuePopup;
    }

    void Awake()
    {
        if (popupCanvas != null) popupCanvas.alpha = 0f;
    }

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
        titleText.text = title;
        bodyText.text = body;

        // Fade in
        yield return Fade(0f, 1f, fadeInDuration);

        // Hold
        yield return new WaitForSecondsRealtime(holdDuration);

        // Fade out
        yield return Fade(1f, 0f, fadeOutDuration);

        StartNext();
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;      // unscaled → works while paused
            popupCanvas.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        popupCanvas.alpha = to;
    }
}