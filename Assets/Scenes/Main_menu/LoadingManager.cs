using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Slider progressBar;
    public TextMeshProUGUI loadingText;

    [Header("Settings")]
    public string sceneToLoad = "Level_01";

    public float Progress { get; private set; }

    void Start()
    {
        StartCoroutine(LoadSceneAsync());
    }

    IEnumerator LoadSceneAsync()
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneToLoad);

        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            float progressValue = Mathf.Clamp01(operation.progress / 0.9f);
            Progress = progressValue;

            if (progressBar != null)
                progressBar.value = progressValue;

            if (loadingText != null)
                loadingText.text = "Loading... ";

            if (operation.progress >= 0.9f)
            {
                if (loadingText != null) loadingText.text = "Loading...";

                yield return new WaitForSeconds(1.5f);
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}