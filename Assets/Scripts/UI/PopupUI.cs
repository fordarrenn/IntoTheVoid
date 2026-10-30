using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PopupUI : MonoBehaviour
{
    [SerializeField] float holdDuration = 3f;

    private string _currentMessage = "";
    private bool _showing = false;
    private readonly Queue<(string title, string body)> _queue = new();

    void Awake()
    {
        GameEvents.ShowPopup += Show;
        Debug.Log("[PopupUI] Ready - subscribed to ShowPopup");
    }

    void OnDestroy()
    {
        GameEvents.ShowPopup -= Show;
    }

    void Show(string title, string body)
    {
        Debug.Log("[PopupUI] Show called: " + title + " / " + body);
        _queue.Enqueue((title, body));
        if (!_showing)
            StartCoroutine(ShowNext());
    }

    IEnumerator ShowNext()
    {
        while (_queue.Count > 0)
        {
            var (title, body) = _queue.Dequeue();
            _currentMessage = string.IsNullOrEmpty(title) ? body : title + "\n" + body;
            _showing = true;
            yield return new WaitForSecondsRealtime(holdDuration);
        }
        _currentMessage = "";
        _showing = false;
    }

    void OnGUI()
    {
        if (!_showing || string.IsNullOrEmpty(_currentMessage)) return;

        float w = 520;
        float h = 90;
        float x = (Screen.width - w) / 2f;
        float y = Screen.height * 0.10f;

        // Dark background box
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Message text
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 18;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        style.wordWrap = true;

        GUI.Label(new Rect(x + 10, y, w - 20, h), _currentMessage, style);
    }
}
