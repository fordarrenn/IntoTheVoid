using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures all essential persistent managers (PlayerInventory, AudioManager, SaveManager, PopupUI)
/// exist whenever ANY scene (such as Level_01) is run directly in the Unity Editor or build,
/// without requiring the developer to start from Bootstrap -> Main_menu -> LoadingScene.
/// Also sanitizes any erroneous components (such as misplaced LetterInteractables on the Elevator).
/// </summary>
public static class DirectPlayBootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoEnsureManagers()
    {
        // If starting directly from Bootstrap, let Bootstrap initialize its own configured managers.
        var activeScene = SceneManager.GetActiveScene();
        if (string.Equals(activeScene.name, "Bootstrap", System.StringComparison.OrdinalIgnoreCase) ||
            (string.IsNullOrEmpty(activeScene.name) && activeScene.buildIndex == 0))
        {
            return;
        }
        // 1. Ensure PlayerInventory
        if (PlayerInventory.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<PlayerInventory>();
            if (existing == null)
            {
                var go = new GameObject("[Auto] PlayerInventory");
                go.AddComponent<PlayerInventory>();
                Object.DontDestroyOnLoad(go);
                Debug.Log("[DirectPlayBootstrapper] Auto-created PlayerInventory for direct scene testing.");
            }
        }

        // 2. Ensure AudioManager
        if (AudioManager.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<AudioManager>();
            if (existing == null)
            {
                var go = new GameObject("[Auto] AudioManager");
                go.AddComponent<AudioManager>();
                Object.DontDestroyOnLoad(go);
                Debug.Log("[DirectPlayBootstrapper] Auto-created AudioManager for direct scene testing.");
            }
        }

        // 3. Ensure SaveManager
        if (SaveManager.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<SaveManager>();
            if (existing == null)
            {
                var go = new GameObject("[Auto] SaveManager");
                go.AddComponent<SaveManager>();
                Object.DontDestroyOnLoad(go);
                Debug.Log("[DirectPlayBootstrapper] Auto-created SaveManager for direct scene testing.");
            }
        }

        // 4. Ensure GameFlow
        if (GameFlow.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<GameFlow>();
            if (existing == null)
            {
                var go = new GameObject("[Auto] GameFlow");
                go.AddComponent<GameFlow>();
                Object.DontDestroyOnLoad(go);
                Debug.Log("[DirectPlayBootstrapper] Auto-created GameFlow for direct scene testing.");
            }
        }

        // 5. Ensure PopupUI
        if (PopupUI.Instance == null)
        {
            var existing = Object.FindAnyObjectByType<PopupUI>();
            if (existing == null)
            {
                var go = new GameObject("[Auto] PopupUI");
                go.AddComponent<PopupUI>();
                Object.DontDestroyOnLoad(go);
                Debug.Log("[DirectPlayBootstrapper] Auto-created PopupUI for direct scene testing.");
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SanitizeElevatorAndScene()
    {
        // Clean up any misplaced LetterInteractable components on Elevator or its children
        var elevator = GameObject.Find("Elevator");
        if (elevator != null)
        {
            var letters = elevator.GetComponentsInChildren<LetterInteractable>(true);
            for (int i = 0; i < letters.Length; i++)
            {
                if (letters[i] != null)
                {
                    Debug.LogWarning($"[DirectPlayBootstrapper] Removed misplaced LetterInteractable on '{letters[i].gameObject.name}'");
                    Object.DestroyImmediate(letters[i]);
                }
            }

            // Remove any ElevatorProximityPrompt components so proximity trigger never fires
            var proxs = elevator.GetComponentsInChildren<ElevatorProximityPrompt>(true);
            for (int i = 0; i < proxs.Length; i++)
            {
                if (proxs[i] != null)
                {
                    Debug.LogWarning($"[DirectPlayBootstrapper] Removed ElevatorProximityPrompt on '{proxs[i].gameObject.name}'");
                    Object.DestroyImmediate(proxs[i]);
                }
            }

            // Ensure Elevator root has ElevatorInteractable so interacting with the doors also works
            var rootInteractable = elevator.GetComponent<ElevatorInteractable>();
            var panelInteractable = elevator.GetComponentInChildren<ElevatorInteractable>(true);
            if (rootInteractable == null && panelInteractable != null)
            {
                rootInteractable = elevator.AddComponent<ElevatorInteractable>();
            }
        }
    }
}
