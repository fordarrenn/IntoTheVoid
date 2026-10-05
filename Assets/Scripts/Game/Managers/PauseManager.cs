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
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        // Press ESC to pause/unpause
        if (UnityEngine.InputSystem.Keyboard.current == null ||
            !UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (HorrorGameplayHUD.Instance != null && HorrorGameplayHUD.Instance.InventoryOpen) return;

        if (IsPaused)
        {
            if (GetComponent<HorrorMenuController>() != null) return;
            ResumeGame();
        }
        else OpenPauseMenu();
    }

    // BUTTON FUNCTIONS
    public void OpenPauseMenu()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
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
        SceneManager.LoadScene("GameScene"); // Make sure your main menu scene is named exactly "GameScene"
    }
}