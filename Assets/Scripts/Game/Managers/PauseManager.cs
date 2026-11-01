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
            // A newer PauseManager is loading (e.g. from Level_01).
            // Let it take over: evict the old instance first, then register this one.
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
        var name = SceneManager.GetActiveScene().name;
        return name != "Main_menu" && name != "LoadingScene" && name != "Bootstrap";
    }

    void Update()
    {
        if (!InGameplayScene()) return;
        if (!PausePressed()) return;

        if (HorrorGameplayHUD.Instance != null && HorrorGameplayHUD.Instance.InventoryOpen) return;
        if (ElevatorInteractable.AcceptsMenuReturn) return;
        if (PopupUI.IsOpen) return;

        var menu = GetComponent<HorrorMenuController>();
        if (menu != null && menu.ConsumesEscape) return;

        if (IsPaused) ResumeGame();
        else OpenPauseMenu();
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

    // BUTTON FUNCTIONS
    public void OpenPauseMenu()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        ShowCursor();
        var menu = GetComponent<HorrorMenuController>();
        if (menu != null)
            menu.OpenPause();
        else if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);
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
