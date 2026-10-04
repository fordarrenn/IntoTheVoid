using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : MonoBehaviour
{
    public static SceneController Instance { get; private set; }

    [Header("Scene Names (check build)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string uiSceneName = "UI";
    [SerializeField] private string firstLevelSceneName = "Level_01";

    // LEVEL LOADER
    public static event Action<string> OnLevelLoadStarted;
    public static event Action<string> OnLevelLoadCompleted;

    private string _currentLevelScene = "";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // Ensure the UI scene is loaded additively and persists.
        if (!SceneManager.GetSceneByName(uiSceneName).isLoaded)
        {
            StartCoroutine(LoadUIScene());
        }
        else
        {
            // Already loaded — start the main menu.
            ReturnToMainMenu();
        }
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

        // Unload previous gameplay scene if any
        if (!string.IsNullOrEmpty(_currentLevelScene) && _currentLevelScene != levelName)
        {
            var oldScene = SceneManager.GetSceneByName(_currentLevelScene);
            if (oldScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(oldScene);
        }

        // Load the new gameplay scene additively
        yield return SceneManager.LoadSceneAsync(levelName, LoadSceneMode.Additive);

        _currentLevelScene = levelName;
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(levelName));

        OnLevelLoadCompleted?.Invoke(levelName);
    }

    public void ReturnToMainMenu()
    {
        StartCoroutine(ReturnToMainMenuRoutine());
    }

    private IEnumerator ReturnToMainMenuRoutine()
    {
        if (!string.IsNullOrEmpty(_currentLevelScene))
        {
            var oldScene = SceneManager.GetSceneByName(_currentLevelScene);
            if (oldScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(oldScene);
            _currentLevelScene = "";
        }

        if (!SceneManager.GetSceneByName(mainMenuSceneName).isLoaded)
            yield return SceneManager.LoadSceneAsync(mainMenuSceneName, LoadSceneMode.Additive);
    }

    // restart
    public void RestartLevel()
    {
        if (!string.IsNullOrEmpty(_currentLevelScene))
            LoadLevel(_currentLevelScene);
    }
}