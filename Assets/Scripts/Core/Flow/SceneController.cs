using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : MonoBehaviour
{
    public static SceneController Instance { get; private set; }

    [Header("Scene Names (check build)")]
    [SerializeField] private string mainMenuSceneName = "Main_menu";
    [SerializeField] private string uiSceneName = "";
    [SerializeField] private string firstLevelSceneName = "Level_01";

    // LEVEL LOADER
    public static event Action<string> OnLevelLoadStarted;
    public static event Action<string> OnLevelLoadCompleted;

    private string _currentLevelScene = "";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (GetComponents<MonoBehaviour>().Length > 1)
                Destroy(this);
            else
                Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(uiSceneName) && !SceneManager.GetSceneByName(uiSceneName).isLoaded)
            StartCoroutine(LoadUIScene());
        else
            ReturnToMainMenu();
    }

    private IEnumerator LoadUIScene()
    {
        yield return SceneManager.LoadSceneAsync(uiSceneName, LoadSceneMode.Additive);

        // Move the UI scene's root objects into DontDestroyOnLoad
        var uiScene = SceneManager.GetSceneByName(uiSceneName);
        foreach (var go in uiScene.GetRootGameObjects())
            DontDestroyOnLoad(go);

        ReturnToMainMenu();
    }

    // load
    public void LoadLevel(string levelName)
    {
        StartCoroutine(LoadLevelRoutine(levelName));
    }

    private IEnumerator LoadLevelRoutine(string levelName)
    {
        OnLevelLoadStarted?.Invoke(levelName);
        Time.timeScale = 1f;

        var op = SceneManager.LoadSceneAsync(levelName, LoadSceneMode.Single);
        while (!op.isDone)
            yield return null;

        _currentLevelScene = levelName;
        GameFlow.Instance?.SetState(GameState.Playing);
        OnLevelLoadCompleted?.Invoke(levelName);
    }

    public void ReturnToMainMenu()
    {
        StartCoroutine(ReturnToMainMenuRoutine());
    }

    private IEnumerator ReturnToMainMenuRoutine()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        _currentLevelScene = "";

        if (SceneManager.GetActiveScene().name != mainMenuSceneName)
        {
            var op = SceneManager.LoadSceneAsync(mainMenuSceneName, LoadSceneMode.Single);
            while (!op.isDone)
                yield return null;
        }

        GameFlow.Instance?.SetState(GameState.MainMenu);
    }

    // restart
    public void RestartLevel()
    {
        string sceneToRestart = !string.IsNullOrEmpty(_currentLevelScene)
            ? _currentLevelScene
            : SceneManager.GetActiveScene().name;

        if (!string.IsNullOrEmpty(sceneToRestart))
            LoadLevel(sceneToRestart);
    }
}
