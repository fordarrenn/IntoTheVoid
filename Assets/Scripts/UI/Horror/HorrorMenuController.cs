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

    enum Screen { Main, Play, LevelSelect, ConfirmNewGame, LoadGame, Settings, Display, Controls, Credits, Pause }

    struct Item
    {
        public string Id;
        public string Label;
        public Action Activate;
        public bool Disabled;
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
    GameObject _controlsView;
    GameObject _creditsView;
    HorrorLuminosityRow _luminosityRow;
    readonly List<HorrorMenuButton> _buttons = new();

    bool HasLuminosityRow => _screen == Screen.Display && _luminosityRow != null;
    int NavCount => _buttons.Count + (HasLuminosityRow ? 1 : 0);
    Screen _screen;
    int _index;
    int _lastBackFrame = -1;
    PauseManager _pause;
    bool _luminosityDragging;
    float _luminosityPreviewUntil = -999f;
    float _baseBgAlpha = 1f;

    public void SetLuminosityDragging(bool dragging)
    {
        _luminosityDragging = dragging;
    }

    public GameObject Panel => _panel;

    public bool ConsumesEscape =>
        _panel != null && _panel.activeInHierarchy &&
        (_screen != Screen.Main && _screen != Screen.Pause || _lastBackFrame == Time.frameCount);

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
        _panel.SetActive(true);
        Show(Screen.Pause);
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

        bool left = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
        bool right = (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame))
                     || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);

        if (down)
            Move(1);
        else if (up)
            Move(-1);
        else if (left && HasLuminosityRow && _index == 0)
        {
            _luminosityRow.Step(-0.05f);
            _luminosityPreviewUntil = Time.unscaledTime + 1.0f;
            PlaySelect();
        }
        else if (right && HasLuminosityRow && _index == 0)
        {
            _luminosityRow.Step(0.05f);
            _luminosityPreviewUntil = Time.unscaledTime + 1.0f;
            PlaySelect();
        }
        else if (enter)
            Activate();
        else if (back)
            GoBack();

        UpdateBackdropAlpha();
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
        _title.raycastTarget = false;
        var titleRt = _title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 1f);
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
        _controlsView = HorrorControlsView.Build(_panel.transform);
        _creditsView = HorrorCreditsView.Build(_panel.transform);

        Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
    }

    void Show(Screen screen)
    {
        _screen = screen;
        _index = 0;

        ClearButtons();

        _luminosityDragging = false;
        _luminosityPreviewUntil = -999f;

        bool isControls = screen == Screen.Controls;
        bool isCredits = screen == Screen.Credits;
        bool isFullPage = isControls || isCredits;
        if (_controlsView != null)
            _controlsView.SetActive(isControls);
        if (_creditsView != null)
            _creditsView.SetActive(isCredits);
        if (_stackRt != null)
            _stackRt.gameObject.SetActive(!isFullPage);

        _baseBgAlpha = mode == Mode.Pause
            ? (isControls ? 0.94f : 0.85f)
            : HorrorUI.Bg.a;

        if (_bg != null)
        {
            var c = HorrorUI.Bg;
            _bg.color = new Color(c.r, c.g, c.b, _baseBgAlpha);
        }

        if (isFullPage)
        {
            if (_backHint != null)
            {
                _backHint.SetActive(true);
                _backHint.transform.SetAsLastSibling();
            }
            HorrorUI.TweenPopupIn(isControls ? _controlsView : _creditsView, 0.95f, 0.22f);
            return;
        }

        bool showTitle = screen == Screen.LoadGame || screen == Screen.ConfirmNewGame;
        if (_title != null)
        {
            _title.gameObject.SetActive(showTitle);
            if (showTitle)
            {
                _title.text = screen == Screen.LoadGame
                    ? "LOAD GAME"
                    : "ERASE ALL PROGRESS?";
                _title.fontSize = 30f;
                _title.characterSpacing = 12f;
                _title.color = HorrorUI.Active;
            }
        }

        bool showLogo = mode == Mode.MainMenu && screen == Screen.Main;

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

        if (screen == Screen.Display)
            _luminosityRow = HorrorLuminosityRow.Create(_nav, this);

        foreach (var item in Items(screen))
        {
            var button = HorrorMenuButton.Create(_nav, item.Label, item.Activate, this);
            button.SetInteractable(!item.Disabled);
            _buttons.Add(button);
        }

        _index = FirstInteractableIndex();

        float stackWidth = screen == Screen.LoadGame ? 920f : 720f;
        float navH = Mathf.Max(180f, NavCount * 64f);
        if (_navLayout != null)
            _navLayout.preferredHeight = navH;
        if (_nav != null)
            _nav.sizeDelta = new Vector2(stackWidth, navH);

        if (_markLayout != null)
            markH = _markLayout.preferredHeight;
        float gap = showLogo ? 84f : 16f;
        if (_stackLayout != null)
            _stackLayout.spacing = gap;
        if (_stackRt != null)
            _stackRt.sizeDelta = new Vector2(stackWidth, markH + gap + navH);

        if (_backHint != null)
            _backHint.SetActive(screen == Screen.Play || screen == Screen.LoadGame || screen == Screen.LevelSelect || screen == Screen.ConfirmNewGame || screen == Screen.Settings || screen == Screen.Display);

        if (_nav != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(_nav);
        if (_stackRt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(_stackRt);

        Refresh();

        if (_panel != null && _panel.activeInHierarchy && _stackRt != null)
            HorrorUI.TweenPopupIn(_stackRt.gameObject, 0.94f, 0.20f);
    }

    void ClearButtons()
    {
        if (_luminosityRow != null)
        {
            _luminosityRow.gameObject.SetActive(false);
            _luminosityRow.transform.SetParent(null, false);
            Destroy(_luminosityRow.gameObject);
            _luminosityRow = null;
        }
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i] == null) continue;
            _buttons[i].gameObject.SetActive(false);
            _buttons[i].transform.SetParent(null, false);
            Destroy(_buttons[i].gameObject);
        }
        _buttons.Clear();
    }

    public void HoverAt(Vector2 screenPos)
    {
        int hit = -1;
        if (HasLuminosityRow && _luminosityRow.ContainsScreen(screenPos))
            hit = 0;
        else
        {
            int offset = HasLuminosityRow ? 1 : 0;
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i] != null && _buttons[i].IsInteractable && _buttons[i].ContainsScreen(screenPos))
                    hit = i + offset;
            }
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
                new() { Id = "credits", Label = "Credits", Activate = () => Show(Screen.Credits) },
                new() { Id = "exit", Label = "Exit", Activate = ExitGame }
            },
            Screen.Play => new List<Item>
            {
                new() { Id = "continue", Label = "Continue", Activate = () => Show(Screen.LevelSelect) },
                new() { Id = "new", Label = "New Game", Activate = () => Show(Screen.ConfirmNewGame) }
            },
            Screen.ConfirmNewGame => new List<Item>
            {
                new() { Id = "yes", Label = "Yes", Activate = ConfirmEraseAndStartNewGame },
                new() { Id = "no", Label = "No", Activate = () => Show(Screen.Play) }
            },
            Screen.LoadGame => BuildLoadGameItems(),
            Screen.LevelSelect => BuildLevelSelectItems(),
            Screen.Settings => new List<Item>
            {
                new() { Id = "display", Label = "Display", Activate = () => Show(Screen.Display) },
                new() { Id = "controls", Label = "Controls", Activate = () => Show(Screen.Controls) }
            },
            Screen.Display => new List<Item>(),
            Screen.Controls => new List<Item>(),
            Screen.Credits => new List<Item>(),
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
        if (selectSfx == null) selectSfx = AudioUtility.LoadClip("menu_select_sfx");
        if (clickSfx == null) clickSfx = AudioUtility.LoadClip("menu_click_sfx");
    }

    public void PlaySelect()
    {
        ResolveAudio();
        AudioUtility.PlaySFX(selectSfx, Vector3.zero);
    }

    public void PlayClick()
    {
        ResolveAudio();
        AudioUtility.PlaySFX(clickSfx, Vector3.zero);
    }

    bool IsNavInteractable(int navIndex)
    {
        if (HasLuminosityRow && navIndex == 0)
            return true;
        int bi = HasLuminosityRow ? navIndex - 1 : navIndex;
        return bi >= 0 && bi < _buttons.Count && _buttons[bi] != null && _buttons[bi].IsInteractable;
    }

    void Move(int dir)
    {
        int count = NavCount;
        if (count == 0) return;
        int next = _index;
        for (int step = 0; step < count; step++)
        {
            next = (next + dir + count) % count;
            if (IsNavInteractable(next))
            {
                if (next != _index)
                {
                    _index = next;
                    PlaySelect();
                    Refresh();
                }
                return;
            }
        }
    }

    int FirstInteractableIndex()
    {
        int count = NavCount;
        for (int i = 0; i < count; i++)
        {
            if (IsNavInteractable(i))
                return i;
        }
        return -1;
    }

    void Activate()
    {
        if (HasLuminosityRow && _index == 0) return;
        int bi = HasLuminosityRow ? _index - 1 : _index;
        if (bi >= 0 && bi < _buttons.Count && _buttons[bi] != null && _buttons[bi].IsInteractable)
            _buttons[bi].Activate();
    }

    void UpdateBackdropAlpha()
    {
        if (_bg == null) return;
        bool previewing = _screen == Screen.Display && (_luminosityDragging || Time.unscaledTime < _luminosityPreviewUntil);
        float targetAlpha = previewing ? 0f : _baseBgAlpha;
        Color c = _bg.color;
        float nextAlpha = Mathf.Lerp(c.a, targetAlpha, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        if (Mathf.Abs(nextAlpha - targetAlpha) < 0.005f) nextAlpha = targetAlpha;
        _bg.color = new Color(c.r, c.g, c.b, nextAlpha);
    }

    void GoBack()
    {
        if (_screen == Screen.Controls || _screen == Screen.Display)
        {
            _lastBackFrame = Time.frameCount;
            PlayClick();
            Show(Screen.Settings);
        }
        else if (_screen == Screen.ConfirmNewGame || _screen == Screen.LevelSelect)
        {
            _lastBackFrame = Time.frameCount;
            PlayClick();
            Show(Screen.Play);
        }
        else if (_screen == Screen.LoadGame)
        {
            _lastBackFrame = Time.frameCount;
            PlayClick();
            Show(mode == Mode.Pause ? Screen.Pause : Screen.Play);
        }
        else if (_screen == Screen.Play || _screen == Screen.Settings || _screen == Screen.Credits)
        {
            _lastBackFrame = Time.frameCount;
            PlayClick();
            Show(mode == Mode.Pause ? Screen.Pause : Screen.Main);
        }
    }

    public void HoverLuminosity()
    {
        if (!HasLuminosityRow || _index == 0) return;
        _index = 0;
        PlaySelect();
        Refresh();
    }

    public void Hover(HorrorMenuButton button)
    {
        if (button == null || !button.IsInteractable) return;
        int i = _buttons.IndexOf(button);
        if (i < 0) return;
        int navIdx = HasLuminosityRow ? i + 1 : i;
        if (navIdx == _index) return;
        _index = navIdx;
        PlaySelect();
        Refresh();
    }

    void Refresh()
    {
        if (HasLuminosityRow)
            _luminosityRow.SetCurrent(_index == 0);
        int offset = HasLuminosityRow ? 1 : 0;
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (_buttons[i] != null)
                _buttons[i].SetCurrent((i + offset) == _index);
        }
    }

    List<Item> BuildLevelSelectItems()
    {
        var saveMgr = SaveManager.EnsureInstance();
        return new List<Item>
        {
            MakeLevelItem("lvl1", "Level 1", "Level_01", saveMgr),
            MakeLevelItem("lvl2", "Level 2", "Level_02", saveMgr),
            MakeLevelItem("lobby", "Lobby", "Lobby", saveMgr),
            MakeLevelItem("lvl3", "Level 3", "Lobby", saveMgr, "Level_03", "Data/Intro_Level03"),
            MakeLevelItem("lvl4", "Level 4", "Lobby", saveMgr, "Level_04", "Data/Intro_Level04"),
            MakeLevelItem("lvl5", "Level 5", "Lobby", saveMgr, "Level_05", "Data/Intro_Level05"),
            MakeLevelItem("rooftop", "Rooftop Night", "RooftopNight", saveMgr)
        };
    }

    Item MakeLevelItem(string id, string label, string sceneName, SaveManager saveMgr, string areaId = null, string introConfigPath = null)
    {
        string unlockKey = !string.IsNullOrEmpty(areaId) ? areaId : sceneName;
        bool unlocked = saveMgr.IsLevelUnlocked(unlockKey);
        return new Item
        {
            Id = id,
            Label = label,
            Disabled = !unlocked,
            Activate = () => EnterLevel(sceneName, areaId, introConfigPath)
        };
    }

    void ConfirmEraseAndStartNewGame()
    {
        SaveManager.EnsureInstance().DeleteAllSavesAndResetProgress();
        if (PlayerInventory.Instance != null)
            PlayerInventory.Instance.Clear();
        Show(Screen.LevelSelect);
    }

    void EnterLevel(string sceneName, string areaId = null, string introConfigPath = null)
    {
        Time.timeScale = 1f;
        GameEvents.IsInputBlocked = false;
        AudioManager.Instance?.StopMusic();
        var saveMgr = SaveManager.EnsureInstance();
        string slot = saveMgr.GetLatestSlotForLevel(sceneName, areaId);
        if (!string.IsNullOrEmpty(slot))
        {
            if (!string.IsNullOrEmpty(introConfigPath))
                LevelIntroOverlay.SetPendingConfig(introConfigPath);
            saveMgr.Load(slot);
        }
        else if (!string.IsNullOrEmpty(areaId))
        {
            saveMgr.LoadSceneAtSpawn(sceneName, areaId, introConfigPath);
        }
        else
        {
            saveMgr.SetCurrentAreaId("");
            SceneManager.LoadScene(sceneName);
        }
    }

    List<Item> BuildLoadGameItems()
    {
        var list = new List<Item>();
        var saveMgr = SaveManager.EnsureInstance();
        string[] slots = SaveManager.DefaultSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            string slot = slots[i];
            var info = saveMgr.GetSlotInfo(slot);
            string displayArea = !string.IsNullOrEmpty(info.areaId) ? info.areaId : info.sceneName;
            string label = info.exists
                ? $"Slot {i + 1} — {SaveManager.FormatSceneDisplayName(displayArea)} ({info.saveTimestamp})"
                : $"Slot {i + 1} — Empty";
            bool exists = info.exists;
            list.Add(new Item
            {
                Id = $"load_{slot}",
                Label = label,
                Disabled = !exists,
                Activate = () => LoadSlot(slot, exists)
            });
        }
        return list;
    }

    void LoadSlot(string slot, bool exists)
    {
        if (!exists) return;
        Time.timeScale = 1f;
        GameEvents.IsInputBlocked = false;
        AudioManager.Instance?.StopMusic();
        if (_pause != null && _pause.IsPaused)
            _pause.ResumeGame();
        SaveManager.EnsureInstance().Load(slot);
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

