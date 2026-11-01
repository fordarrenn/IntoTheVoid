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

    [Header("Menu SFX")]
    [SerializeField] AudioClip selectSfx;
    [SerializeField] AudioClip clickSfx;

    enum Screen { Main, Play, Settings, Pause }

    struct Item
    {
        public string Id;
        public string Label;
        public Action Activate;
    }

    Canvas _canvas;
    GameObject _panel;
    Image _bg;
    RectTransform _stackRt;
    VerticalLayoutGroup _stackLayout;
    LayoutElement _markLayout;
    LayoutElement _navLayout;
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
        if (!Application.isPlaying || _panel != null) return;
        if (GetComponent<PauseManager>() != null) return;
        if (mode == Mode.MainMenu)
            Build();
    }

    public void SetupPause(PauseManager pause)
    {
        mode = Mode.Pause;
        _pause = pause;
        if (_panel == null)
            Build();
        if (pause != null)
        {
            if (pause.pauseMenuPanel != null && pause.pauseMenuPanel != _panel)
                pause.pauseMenuPanel.SetActive(false);
            pause.pauseMenuPanel = _panel;
        }
        _panel.SetActive(false);
    }

    public void OpenPause()
    {
        if (_panel == null)
        {
            ClearButtons();
            SetupPause(_pause);
        }
        if (_panel == null) return;
        Show(Screen.Pause);
        _panel.SetActive(true);
    }

    Vector2 _lastMousePos;

    void Update()
    {
        if (_panel == null || !_panel.activeInHierarchy) return;

        Vector2 mousePos = HorrorUI.PointerScreen();
        if ((mousePos - _lastMousePos).sqrMagnitude > 4f)
        {
            _lastMousePos = mousePos;
            HoverAt(mousePos);
        }

        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool down = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        bool up = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
                  || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        bool enter = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                     || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        bool back = (kb != null && kb.escapeKey.wasPressedThisFrame)
                    || Input.GetKeyDown(KeyCode.Escape);

        if (down)
            Move(1);
        else if (up)
            Move(-1);
        else if (enter)
            Activate();
        else if (back)
            GoBack();
    }

    void Build()
    {
        if (_panel != null) return;

        if (_canvas == null)
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null)
                _canvas = HorrorUI.Overlay("HorrorMenuCanvas", mode == Mode.Pause ? 80 : 10);
            else
                HorrorUI.FitExistingCanvas(_canvas);
        }

        if (mode == Mode.MainMenu)
            HorrorUI.HideChildren(_canvas.transform);

        _panel = new GameObject("HorrorMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _bg = _panel.GetComponent<Image>();
        _bg.sprite = HorrorUI.WhiteSprite;
        _bg.color = mode == Mode.Pause ? new Color(0f, 0f, 0f, 0.7f) : HorrorUI.Bg;
        _bg.raycastTarget = true;
        HorrorUI.Stretch(_panel, _canvas.transform);

        var stack = new GameObject("Stack", typeof(RectTransform));
        _stackRt = HorrorUI.Sized(stack, _panel.transform, new Vector2(720, 620));
        _stackRt.anchorMin = _stackRt.anchorMax = new Vector2(0.5f, 0.5f);
        _stackRt.anchoredPosition = Vector2.zero;

        _stackLayout = stack.AddComponent<VerticalLayoutGroup>();
        _stackLayout.childAlignment = TextAnchor.MiddleCenter;
        _stackLayout.spacing = 84f;
        _stackLayout.childControlWidth = true;
        _stackLayout.childControlHeight = false;
        _stackLayout.childForceExpandWidth = true;
        _stackLayout.childForceExpandHeight = false;

        var mark = new GameObject("Mark", typeof(RectTransform));
        var markRt = HorrorUI.Sized(mark, stack.transform, new Vector2(720, 180));
        _markLayout = mark.AddComponent<LayoutElement>();
        _markLayout.preferredHeight = 180;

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
        _markLayout.preferredHeight = logoH;
        _stackRt.sizeDelta = new Vector2(720, logoH + 84f + 220f);

        _title = HorrorUI.Label(mark.transform, "Title", "", 18, HorrorUI.Active, TextAlignmentOptions.Center, 22f);
        var titleRt = _title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 0.28f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;

        var navGo = new GameObject("Nav", typeof(RectTransform), typeof(VerticalLayoutGroup));
        _nav = HorrorUI.Sized(navGo, stack.transform, new Vector2(720, 280));
        _navLayout = navGo.AddComponent<LayoutElement>();
        _navLayout.preferredHeight = 280;
        var navLayout = navGo.GetComponent<VerticalLayoutGroup>();
        navLayout.childAlignment = TextAnchor.UpperCenter;
        navLayout.spacing = 4f;
        navLayout.childControlWidth = false;
        navLayout.childControlHeight = false;
        navLayout.childForceExpandWidth = false;
        navLayout.childForceExpandHeight = false;

        _backHint = Hint(_panel.transform, "BackHint", "Esc", "Back", true);

        Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
    }

    void Show(Screen screen)
    {
        _screen = screen;
        _index = 0;

        ClearButtons();

        bool showTitle = screen == Screen.Settings;
        if (_title != null)
        {
            _title.gameObject.SetActive(showTitle);
            if (showTitle)
                _title.text = "SETTINGS";
        }

        bool showLogo = mode == Mode.MainMenu && screen != Screen.Play;
        if (_bg != null)
            _bg.color = mode == Mode.Pause ? new Color(0f, 0f, 0f, 0.7f) : HorrorUI.Bg;

        float markH = 0f;
        if (_sigil != null)
        {
            _sigil.gameObject.SetActive(showLogo);
            var sigilRt = _sigil.rectTransform;
            sigilRt.localScale = Vector3.one * (screen == Screen.Main ? 1.06f : 1f);
            _sigil.color = Color.white;

            var markRt = sigilRt.parent as RectTransform;
            markH = showLogo ? Mathf.Max(80f, sigilRt.sizeDelta.y) : showTitle ? 72f : 0f;
            if (markRt != null)
            {
                markRt.sizeDelta = new Vector2(markRt.sizeDelta.x, markH);
                markRt.gameObject.SetActive(showLogo || showTitle);
            }
            if (_markLayout != null)
                _markLayout.preferredHeight = markH;
        }

        foreach (var item in Items(screen))
        {
            var button = HorrorMenuButton.Create(_nav, item.Label, item.Activate, this);
            _buttons.Add(button);
        }

        float navH = Mathf.Max(180f, _buttons.Count * 64f);
        if (_navLayout != null)
            _navLayout.preferredHeight = navH;
        if (_nav != null)
            _nav.sizeDelta = new Vector2(720, navH);

        if (_markLayout != null)
            markH = _markLayout.preferredHeight;
        float gap = showLogo ? 84f : 16f;
        if (_stackLayout != null)
            _stackLayout.spacing = gap;
        if (_stackRt != null)
            _stackRt.sizeDelta = new Vector2(720, markH + gap + navH);

        if (_backHint != null)
            _backHint.SetActive(screen == Screen.Play || screen == Screen.Settings);
        Refresh();
    }

    void ClearButtons()
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i] == null) continue;
            Destroy(_buttons[i].gameObject);
        }
        _buttons.Clear();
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
            PlaySelect();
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
                new() { Id = "restart", Label = "Restart", Activate = RestartCheckpoint },
                new() { Id = "settings", Label = "Settings", Activate = () => Show(Screen.Settings) },
                new() { Id = "exit", Label = "Exit", Activate = () => _pause?.GoToMainMenu() }
            }
        };
    }

    void ResolveAudio()
    {
        if (selectSfx == null)
            selectSfx = Resources.Load<AudioClip>("Audio/SFX/menu_select_sfx") ?? Resources.Load<AudioClip>("Audio/menu_select_sfx");
        if (clickSfx == null)
            clickSfx = Resources.Load<AudioClip>("Audio/SFX/menu_click_sfx") ?? Resources.Load<AudioClip>("Audio/menu_click_sfx");

#if UNITY_EDITOR
        if (selectSfx == null)
            selectSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/menu_select_sfx.wav")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/menu_select_sfx.wav");
        if (clickSfx == null)
            clickSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/menu_click_sfx.mp3")
                       ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/menu_click_sfx.mp3");
#endif
    }

    public void PlaySelect()
    {
        ResolveAudio();
        if (selectSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(selectSfx);
    }

    public void PlayClick()
    {
        ResolveAudio();
        if (clickSfx != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clickSfx);
    }

    void Move(int dir)
    {
        if (_buttons.Count == 0) return;
        _index = (_index + dir + _buttons.Count) % _buttons.Count;
        PlaySelect();
        Refresh();
    }

    void Activate()
    {
        if (_index >= 0 && _index < _buttons.Count && _buttons[_index] != null)
            _buttons[_index].Activate();
    }

    void GoBack()
    {
        if (_screen == Screen.Play || _screen == Screen.Settings)
        {
            PlayClick();
            Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
        }
    }

    public void Hover(HorrorMenuButton button)
    {
        int i = _buttons.IndexOf(button);
        if (i < 0 || i == _index) return;
        _index = i;
        PlaySelect();
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i] != null)
                _buttons[i].SetCurrent(i == _index);
        }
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

    public static GameObject Hint(Transform parent, string name, string key, string label, bool left, float labelWidth = 120f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.pivot = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.anchoredPosition = left ? new Vector2(56, 48) : new Vector2(-56, 48);
        float keyWidth = key.Length > 1 ? 52f : 34f;
        rt.sizeDelta = new Vector2(keyWidth + 28f + labelWidth, 40);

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
        HorrorUI.Sized(textGo, go.transform, new Vector2(labelWidth, 34));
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

    public void Activate()
    {
        _menu?.PlayClick();
        _onClick?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData) => _menu?.Hover(this);

    public void OnPointerClick(PointerEventData eventData) => Activate();
}
