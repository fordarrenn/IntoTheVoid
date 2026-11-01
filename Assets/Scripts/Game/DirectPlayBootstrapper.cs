using UnityEngine;
using UnityEngine.SceneManagement;

public static class DirectPlayBootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoEnsureManagers()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (string.Equals(activeScene.name, "Bootstrap", System.StringComparison.OrdinalIgnoreCase) ||
            (string.IsNullOrEmpty(activeScene.name) && activeScene.buildIndex == 0))
        {
            return;
        }

        if (PlayerInventory.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<PlayerInventory>();
            if (existing == null)
            {
                var go = new GameObject("PlayerInventory");
                go.AddComponent<PlayerInventory>();
                Object.DontDestroyOnLoad(go);
            }
        }

        if (AudioManager.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<AudioManager>();
            if (existing == null)
            {
                var go = new GameObject("AudioManager");
                go.AddComponent<AudioManager>();
                Object.DontDestroyOnLoad(go);
            }
        }

        if (SaveManager.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<SaveManager>();
            if (existing == null)
            {
                var go = new GameObject("SaveManager");
                go.AddComponent<SaveManager>();
                Object.DontDestroyOnLoad(go);
            }
        }

        if (GameFlow.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<GameFlow>();
            if (existing == null)
            {
                var go = new GameObject("GameFlow");
                go.AddComponent<GameFlow>();
                Object.DontDestroyOnLoad(go);
            }
        }

        if (PopupUI.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<PopupUI>();
            if (existing == null)
            {
                var go = new GameObject("PopupUI");
                go.AddComponent<PopupUI>();
                Object.DontDestroyOnLoad(go);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SanitizeElevatorAndScene()
    {
        var elevator = GameObject.Find("Elevator");
        if (elevator != null)
        {
            var letters = elevator.GetComponentsInChildren<LetterInteractable>(true);
            for (int i = 0; i < letters.Length; i++)
            {
                if (letters[i] != null)
                {
                    Object.DestroyImmediate(letters[i]);
                }
            }

            var proxs = elevator.GetComponentsInChildren<ElevatorProximityPrompt>(true);
            for (int i = 0; i < proxs.Length; i++)
            {
                if (proxs[i] != null)
                {
                    Object.DestroyImmediate(proxs[i]);
                }
            }

            var rootInteractable = elevator.GetComponent<ElevatorInteractable>();
            var panelInteractable = elevator.GetComponentInChildren<ElevatorInteractable>(true);
            if (rootInteractable == null && panelInteractable != null)
            {
                rootInteractable = elevator.AddComponent<ElevatorInteractable>();
            }
        }
    }
}
