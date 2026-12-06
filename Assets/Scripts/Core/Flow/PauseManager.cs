using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("UI Panel")]
    public GameObject pauseMenuPanel;

    public bool IsPaused { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(Instance);
            Instance = null;
        }

        Instance = this;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        var oldButton = GameObject.Find("OpenPauseButton");
        if (oldButton != null)
            oldButton.SetActive(false);

        TrySetupGameplayUi();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        TrySetupGameplayUi();
    }

    void TrySetupGameplayUi()
    {
        if (!InGameplayScene()) return;
        if (GetComponent<HorrorGameplayHUD>() == null)
            gameObject.AddComponent<HorrorGameplayHUD>();
    }

    static bool InGameplayScene()
    {
        return IsGameplaySceneName(SceneManager.GetActiveScene().name);
    }

    static bool IsGameplaySceneName(string name)
    {
        return name != "Main_menu" && name != "LoadingScene" && name != "Bootstrap";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureInGameplayScene()
    {
        EnsureForScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += (scene, _) => EnsureForScene(scene.name);
    }

    static void EnsureForScene(string sceneName)
    {
        if (!IsGameplaySceneName(sceneName)) return;
        if (Instance != null || FindAnyObjectByType<PauseManager>() != null) return;

        var go = new GameObject("PauseManager");
        go.AddComponent<PauseManager>();
    }

    void Update()
    {
        if (!InGameplayScene()) return;

        if (IsPaused && pauseMenuPanel != null && pauseMenuPanel.activeInHierarchy)
        {
            HandlePauseNavigation();
        }

        if (!PausePressed()) return;

        if (HorrorGameplayHUD.Instance != null && HorrorGameplayHUD.Instance.InventoryOpen) return;
        if (ElevatorInteractable.AcceptsMenuReturn) return;
        if (PopupUI.IsOpen) return;
        if (EndingScreenSequence.IsActive || EndingChoiceUI.IsActive) return;

        var menu = GetComponent<HorrorMenuController>();
        if (menu != null && menu.ConsumesEscape) return;

        if (IsPaused)
        {
            MenuButtonAudio.PlayClick();
            ResumeGame();
        }
        else
        {
            OpenPauseMenu();
        }
    }

    void HandlePauseNavigation()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool down = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                    || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        bool up = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
                  || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);

        if (UnityEngine.EventSystems.EventSystem.current == null) return;

        var currentSelected = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        var buttons = pauseMenuPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        if (buttons == null || buttons.Length == 0) return;
        if (currentSelected == null || System.Array.IndexOf(buttons, currentSelected.GetComponent<UnityEngine.UI.Button>()) < 0)
        {
            if (down || up)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
                MenuButtonAudio.PlaySelect(buttons[0].gameObject);
            }
        }
    }

    static bool PausePressed()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            return true;
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
    }

    static void ShowCursor()
    {
        Cursor.visible = true;
#if UNITY_EDITOR
        Cursor.lockState = CursorLockMode.Confined;
#else
        Cursor.lockState = CursorLockMode.None;
#endif
    }

    void SetupPauseMenuAudio()
    {
        if (pauseMenuPanel == null) return;

        var buttons = pauseMenuPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].GetComponent<MenuButtonAudio>() == null)
            {
                buttons[i].gameObject.AddComponent<MenuButtonAudio>();
            }
        }
    }

    // BUTTON FUNCTIONS
    public void OpenPauseMenu()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        ShowCursor();

        MenuButtonAudio.PlayClick();
        SetupPauseMenuAudio();

        var menu = GetComponent<HorrorMenuController>();
        if (menu != null)
            menu.OpenPause();
        else if (pauseMenuPanel != null)
        {
            MenuButtonAudio.SuppressSelectUntilTime = Time.unscaledTime + 0.15f;
            pauseMenuPanel.SetActive(true);
            var firstButton = pauseMenuPanel.GetComponentInChildren<UnityEngine.UI.Button>();
            if (firstButton != null && UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
            }
        }
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Main_menu");
    }
}
