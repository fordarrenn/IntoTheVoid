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

        Progress = 0f;

        while (Progress < 1f)
        {
            float real = Mathf.Clamp01(operation.progress / 0.9f);
            Progress = Mathf.MoveTowards(Progress, real, Time.unscaledDeltaTime * 0.4f);

            if (progressBar != null)
                progressBar.value = Progress;

            if (loadingText != null)
                loadingText.text = Progress >= 0.999f ? "READY" : "LOADING";

            if (real >= 1f && Progress >= 0.999f)
            {
                Progress = 1f;
                if (progressBar != null) progressBar.value = 1f;
                yield return new WaitForSecondsRealtime(0.4f);
                operation.allowSceneActivation = true;
                break;
            }

            yield return null;
        }

        while (!operation.isDone)
            yield return null;
    }
}
