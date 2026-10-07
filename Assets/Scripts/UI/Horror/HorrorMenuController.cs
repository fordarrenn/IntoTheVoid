using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HorrorMenuController : MonoBehaviour
{
    public enum Mode { MainMenu, Pause }

    public Mode mode = Mode.MainMenu;
    [SerializeField] Texture menuLogo;

    enum Screen { Main, Play, Settings, Pause }

    struct Item
    {
        public string Id;
        public string Label;
        public Action Activate;
    }

    Canvas _canvas;
    GameObject _panel;
    RectTransform _nav;
    TextMeshProUGUI _title;
    MaskableGraphic _sigil;
    GameObject _backHint;
    readonly List<HorrorMenuButton> _buttons = new();
    Screen _screen;
    int _index;
    PauseManager _pause;

    public GameObject Panel => _panel;

    public bool ConsumesEscape =>
        _panel != null && _panel.activeInHierarchy && _screen != Screen.Main && _screen != Screen.Pause;

    void OnEnable()
    {
        if (Application.isPlaying && _panel == null && mode == Mode.MainMenu)
            Build();
    }

    public void SetupPause(PauseManager pause)
    {
        mode = Mode.Pause;
        _pause = pause;
        Build();
        if (pause != null)
        {
            if (pause.pauseMenuPanel != null && pause.pauseMenuPanel != _panel)
                pause.pauseMenuPanel.SetActive(false);
            pause.pauseMenuPanel = _panel;
        }
        _panel.SetActive(false);
    }

    void Update()
    {
        if (_panel == null || !_panel.activeInHierarchy) return;

        HoverAt(HorrorUI.PointerScreen());

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return;

        if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            Move(1);
        else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            Move(-1);
        else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            Activate();
        else if (kb.escapeKey.wasPressedThisFrame)
            GoBack();
    }

    void Build()
    {
        _canvas = GetComponent<Canvas>();
        if (_canvas == null)
            _canvas = HorrorUI.Overlay("HorrorMenuCanvas", mode == Mode.Pause ? 80 : 10);
        else
            HorrorUI.FitExistingCanvas(_canvas);

        if (mode == Mode.MainMenu)
            HorrorUI.HideChildren(_canvas.transform);

        _panel = new GameObject("HorrorMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bg = _panel.GetComponent<Image>();
        bg.sprite = HorrorUI.WhiteSprite;
        bg.color = HorrorUI.Bg;
        bg.raycastTarget = true;
        HorrorUI.Stretch(_panel, _canvas.transform);

        var stack = new GameObject("Stack", typeof(RectTransform));
        var stackRt = HorrorUI.Sized(stack, _panel.transform, new Vector2(720, 620));
        stackRt.anchorMin = stackRt.anchorMax = new Vector2(0.5f, 0.5f);
        stackRt.anchoredPosition = Vector2.zero;

        var vlg = stack.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.spacing = 84f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var mark = new GameObject("Mark", typeof(RectTransform));
        var markRt = HorrorUI.Sized(mark, stack.transform, new Vector2(720, 180));
        var markLayout = mark.AddComponent<LayoutElement>();
        markLayout.preferredHeight = 180;

        var logo = menuLogo != null ? menuLogo : Resources.Load<Texture2D>("HorrorUI/LogoITVWhite");
        if (logo != null)
            _sigil = HorrorUI.Picture(mark.transform, 504, logo);
        else
            _sigil = HorrorUI.Sigil(mark.transform, 504);
        var sigilRt = _sigil.rectTransform;
        sigilRt.anchorMin = sigilRt.anchorMax = new Vector2(0.5f, 0.5f);
        sigilRt.anchoredPosition = Vector2.zero;

        float logoH = Mathf.Max(80f, sigilRt.sizeDelta.y);
        markRt.sizeDelta = new Vector2(720, logoH);
        markLayout.preferredHeight = logoH;
        stackRt.sizeDelta = new Vector2(720, logoH + 84f + 220f);

        _title = HorrorUI.Label(mark.transform, "Title", "", 18, HorrorUI.Active, TextAlignmentOptions.Center, 22f);
        var titleRt = _title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 0.28f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;

        var navGo = new GameObject("Nav", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _nav = HorrorUI.Sized(navGo, stack.transform, new Vector2(720, 220));
        navGo.AddComponent<LayoutElement>().preferredHeight = 220;
        var navLayout = navGo.GetComponent<VerticalLayoutGroup>();
        navLayout.childAlignment = TextAnchor.UpperCenter;
        navLayout.spacing = 4f;
        navLayout.childControlWidth = true;
        navLayout.childControlHeight = false;
        navLayout.childForceExpandWidth = true;
        navLayout.childForceExpandHeight = false;

        _backHint = Hint(_panel.transform, "BackHint", "Esc", "Back", true);

        Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
    }

    void Show(Screen screen)
    {
        _screen = screen;
        _index = 0;

        foreach (var button in _buttons)
            Destroy(button.gameObject);
        _buttons.Clear();

        bool showTitle = screen == Screen.Settings || screen == Screen.Pause;
        if (_title != null)
        {
            _title.gameObject.SetActive(showTitle);
            if (showTitle)
            {
                _title.text = screen == Screen.Settings ? "SETTINGS" : "PAUSED";
            }
        }

        bool showLogo = screen != Screen.Play;
        if (_sigil != null)
        {
            _sigil.gameObject.SetActive(showLogo);
            var sigilRt = _sigil.rectTransform;
            sigilRt.localScale = Vector3.one * (screen == Screen.Main ? 1.06f : 1f);
            _sigil.color = Color.white;

            var markRt = sigilRt.parent as RectTransform;
            var markLe = markRt != null ? markRt.GetComponent<LayoutElement>() : null;
            float markH = showLogo ? Mathf.Max(80f, sigilRt.sizeDelta.y) : 0f;
            if (markRt != null)
                markRt.sizeDelta = new Vector2(markRt.sizeDelta.x, markH);
            if (markLe != null)
                markLe.preferredHeight = markH;
        }

        foreach (var item in Items(screen))
        {
            var button = HorrorMenuButton.Create(_nav, item.Label, item.Activate, this);
            _buttons.Add(button);
        }

        _backHint.SetActive(screen == Screen.Play || screen == Screen.Settings);
        Refresh();
    }

    public void HoverAt(Vector2 screenPos)
    {
        int hit = -1;
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i] != null && _buttons[i].ContainsScreen(screenPos))
                hit = i;
        }
        if (hit >= 0 && hit != _index)
        {
            _index = hit;
            Refresh();
        }
    }

    List<Item> Items(Screen screen)
    {
        return screen switch
        {
            Screen.Main => new List<Item>
            {
                new() { Id = "play", Label = "Play", Activate = () => Show(Screen.Play) },
                new() { Id = "settings", Label = "Settings", Activate = () => Show(Screen.Settings) },
                new() { Id = "exit", Label = "Exit", Activate = ExitGame }
            },
            Screen.Play => new List<Item>
            {
                new() { Id = "new", Label = "New Game", Activate = StartNewGame },
                new() { Id = "continue", Label = "Continue", Activate = ContinueGame }
            },
            Screen.Settings => new List<Item>
            {
                new() { Id = "back", Label = "Back", Activate = () => Show(mode == Mode.Pause ? Screen.Pause : Screen.Main) }
            },
            _ => new List<Item>
            {
                new() { Id = "resume", Label = "Resume", Activate = () => _pause?.ResumeGame() },
                new() { Id = "restart", Label = "Restart Checkpoint", Activate = RestartCheckpoint },
                new() { Id = "settings", Label = "Settings", Activate = () => Show(Screen.Settings) },
                new() { Id = "quit", Label = "Quit to Main Menu", Activate = () => _pause?.GoToMainMenu() }
            }
        };
    }

    void Move(int dir)
    {
        if (_buttons.Count == 0) return;
        _index = (_index + dir + _buttons.Count) % _buttons.Count;
        Refresh();
    }

    void Activate()
    {
        if (_index >= 0 && _index < _buttons.Count)
            _buttons[_index].Activate();
    }

    void GoBack()
    {
        if (_screen == Screen.Play || _screen == Screen.Settings)
            Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
        else if (mode == Mode.Pause && _screen == Screen.Pause)
            _pause?.ResumeGame();
    }

    public void Hover(HorrorMenuButton button)
    {
        int i = _buttons.IndexOf(button);
        if (i < 0) return;
        _index = i;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].SetCurrent(i == _index);
    }

    void StartNewGame()
    {
        var menu = GetComponent<MainMenuManager>();
        if (menu != null) menu.LoadSettings();
        else SceneManager.LoadScene("LoadingScene");
    }

    void ContinueGame()
    {
        SceneManager.LoadScene("Level_01");
    }

    void RestartCheckpoint()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static GameObject Hint(Transform parent, string name, string key, string label, bool left)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.pivot = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.anchoredPosition = left ? new Vector2(56, 48) : new Vector2(-56, 48);
        rt.sizeDelta = new Vector2(220, 40);

        var row = go.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 12f;
        row.childAlignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.reverseArrangement = !left;

        var keyGo = new GameObject("Key", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var keyImg = keyGo.GetComponent<Image>();
        keyImg.sprite = HorrorUI.WhiteSprite;
        keyImg.color = Color.clear;
        var outline = keyGo.AddComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.914f, 0.922f, 0.66f);
        outline.effectDistance = new Vector2(1f, -1f);
        var keyRt = HorrorUI.Sized(keyGo, go.transform, key.Length > 1 ? new Vector2(52, 34) : new Vector2(34, 34));
        keyRt.anchorMin = keyRt.anchorMax = new Vector2(0.5f, 0.5f);

        HorrorUI.Label(keyGo.transform, "KeyLabel", key, 14, HorrorUI.Active, TextAlignmentOptions.Center, 0f);

        var textGo = new GameObject("HintLabel", typeof(RectTransform));
        HorrorUI.Sized(textGo, go.transform, new Vector2(120, 34));
        HorrorUI.Label(textGo.transform, "Text", label.ToUpper(), 13, HorrorUI.Muted, TextAlignmentOptions.Center, 8f);
        return go;
    }
}

public class HorrorMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    const float ButtonHeight = 60f;
    const float FontSize = 30f;
    const float HoverScale = 1.08f;
    const float HoverSpeed = 12f;

    string _text;
    TextMeshProUGUI _label;
    Action _onClick;
    HorrorMenuController _menu;
    float _want;
    float _shown;

    public static HorrorMenuButton Create(Transform parent, string text, Action onClick, HorrorMenuController menu)
    {
        var go = new GameObject("Action_" + text, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorrorMenuButton));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(720, ButtonHeight);
        var rootLe = go.AddComponent<LayoutElement>();
        rootLe.minHeight = ButtonHeight;
        rootLe.preferredHeight = ButtonHeight;

        var hit = go.GetComponent<Image>();
        hit.sprite = HorrorUI.WhiteSprite;
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;

        var button = go.GetComponent<HorrorMenuButton>();
        button._menu = menu;
        button._onClick = onClick;
        button._text = text;
        button._label = HorrorUI.Label(go.transform, "Label", text, FontSize, HorrorUI.Idle, TextAlignmentOptions.Center, 10f, false);
        button._label.richText = true;
        var labelRt = button._label.rectTransform;
        labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0.5f);
        labelRt.pivot = new Vector2(0.5f, 0.5f);
        labelRt.anchoredPosition = Vector2.zero;
        labelRt.sizeDelta = new Vector2(720, ButtonHeight);
        button.SetCurrent(false);
        return button;
    }

    void Update()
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

    void ApplyVisual()
    {
        if (_label == null) return;

        int dashAlpha = Mathf.RoundToInt(90f * _shown);
        string dash = $"<color=#FFFFFF{dashAlpha:X2}>-</color>";
        _label.text = $"{dash}   {_text}   {dash}";
        _label.fontSize = FontSize;
        _label.enableWordWrapping = false;
        _label.raycastTarget = false;
        _label.color = Color.Lerp(HorrorUI.Idle, Color.white, _shown);
        _label.ForceMeshUpdate();

        var rt = _label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(Mathf.Max(220f, _label.preferredWidth + 16f), ButtonHeight);

        float s = Mathf.Lerp(1f, HoverScale, _shown);
        transform.localScale = new Vector3(s, s, 1f);
    }

    public bool ContainsScreen(Vector2 screen)
    {
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screen, cam))
            return true;
        return _label != null && RectTransformUtility.RectangleContainsScreenPoint(_label.rectTransform, screen, cam);
    }

    public void Activate() => _onClick?.Invoke();

    public void OnPointerEnter(PointerEventData eventData) => _menu?.Hover(this);

    public void OnPointerClick(PointerEventData eventData) => Activate();
}
