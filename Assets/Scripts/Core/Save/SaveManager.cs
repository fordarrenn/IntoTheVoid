using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private string saveFolderName = "Saves";
    [SerializeField] private string bootstrapSceneName = "Bootstrap";

    [Header("Debug")]
    [SerializeField] private bool logSaveOperations = true;

    private readonly Dictionary<string, SaveableObject> _registry = new();

    private string SaveFolderPath =>
        Path.Combine(Application.persistentDataPath, saveFolderName);

    private string GetSavePath(string slot) =>
        Path.Combine(SaveFolderPath, $"{slot}.json");

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        GameEvents.SaveRequested += HandleSaveRequested;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        GameEvents.SaveRequested -= HandleSaveRequested;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // == REGISTRY ==
    public static void Register(SaveableObject obj)
    {
        if (Instance == null || obj == null) return;
        if (string.IsNullOrEmpty(obj.ObjectId)) return;

        if (Instance._registry.ContainsKey(obj.ObjectId))
        {
            if (Instance._registry[obj.ObjectId] != obj)
                Debug.LogWarning($"[SaveManager] Duplicate SaveableObject ID: {obj.ObjectId}");
            return;
        }
        Instance._registry[obj.ObjectId] = obj;
    }

    public static void Unregister(SaveableObject obj)
    {
        if (Instance == null || obj == null) return;
        if (obj.ObjectId != null) Instance._registry.Remove(obj.ObjectId);
    }

    // == SAVE ==
    private void HandleSaveRequested() => Save("Slot1");

    public void Save(string slot)
    {
        SaveData data = CaptureGameState(slot);
        try
        {
            Directory.CreateDirectory(SaveFolderPath);
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(GetSavePath(slot), json);

            if (logSaveOperations)
                Debug.Log($"[SaveManager] Saved to {GetSavePath(slot)} ({data.worldStates.Count} world objects, {data.inventory.Count} inventory items)");

            GameEvents.SaveCompleted?.Invoke(slot);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Save failed: {e.Message}");
        }
    }

    private SaveData CaptureGameState(string slot)
    {
        var data = new SaveData
        {
            slotName = slot,
            sceneName = SceneManager.GetActiveScene().name,
            saveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            data.playerPosition = player.transform.position;
            data.playerRotation = player.transform.eulerAngles;
        }

        if (PlayerInventory.Instance != null)
        {
            foreach (var kvp in PlayerInventory.Instance.GetAllRaw())
            {
                data.inventory.Add(new SaveData.ItemEntry
                {
                    itemId = kvp.Key,
                    amount = kvp.Value
                });
            }
        }

        foreach (var obj in _registry.Values)
        {
            if (obj == null) continue;
            data.worldStates.Add(new SaveData.WorldObjectState
            {
                objectId = obj.ObjectId,
                flagBool = obj.FlagBool,
                flagInt = obj.FlagInt,
                flagString = obj.FlagString
            });
        }
        return data;
    }

    // == LOAD ==
    public bool Load(string slot)
    {
        string path = GetSavePath(slot);
        if (!File.Exists(path))
        {
            if (logSaveOperations)
                Debug.Log($"[SaveManager] No save found at {path}");
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (logSaveOperations)
                Debug.Log($"[SaveManager] Loading from {path} (scene: {data.sceneName})");

            StartCoroutine(LoadRoutine(data));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Load failed: {e.Message}");
            return false;
        }
    }

    private IEnumerator LoadRoutine(SaveData data)
    {
        // Unload every scene except Bootstrap
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.name == bootstrapSceneName) continue;
            if (!s.isLoaded) continue;
            yield return SceneManager.UnloadSceneAsync(s);
        }

        _registry.Clear();

        if (string.IsNullOrEmpty(data.sceneName))
        {
            Debug.LogError("[SaveManager] Save has no sceneName — aborting load.");
            yield break;
        }

        var loadOp = SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Additive);
        while (!loadOp.isDone) yield return null;
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(data.sceneName));

        yield return null;
        yield return new WaitForEndOfFrame();

        // Safety-net registration (in case Awake ran before SaveManager existed)
        foreach (var so in FindObjectsByType<SaveableObject>(FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(so.ObjectId) && !_registry.ContainsKey(so.ObjectId))
                _registry[so.ObjectId] = so;
        }

        if (logSaveOperations)
            Debug.Log($"[SaveManager] Registry after scene load: {_registry.Count} objects");

        // 1. Inventory — clear then restore
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.Clear();
            foreach (var entry in data.inventory)
                PlayerInventory.Instance.Add(entry.itemId, entry.amount);
        }
        else
        {
            Debug.LogWarning("[SaveManager] PlayerInventory.Instance is null — inventory not restored.");
        }

        // 2. Player position
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = data.playerPosition;
            player.transform.eulerAngles = data.playerRotation;
            if (cc != null) cc.enabled = true;
        }
        else
        {
            Debug.LogWarning("[SaveManager] No GameObject tagged 'Player' found — position not restored.");
        }

        // 3. World state
        int restored = 0, missing = 0;
        foreach (var state in data.worldStates)
        {
            if (_registry.TryGetValue(state.objectId, out var obj) && obj != null)
            {
                obj.FlagBool   = state.flagBool;
                obj.FlagInt    = state.flagInt;
                obj.FlagString = state.flagString;
                restored++;
            }
            else
            {
                missing++;
                if (logSaveOperations)
                    Debug.LogWarning($"[SaveManager] Saved object not found in scene: {state.objectId}");
            }
        }

        if (logSaveOperations)
            Debug.Log($"[SaveManager] Load complete. Restored {restored} world objects, missing {missing}.");
    }

    // == UTILS ==
    public bool SaveExists(string slot) => File.Exists(GetSavePath(slot));

    public void DeleteSave(string slot)
    {
        string path = GetSavePath(slot);
        if (File.Exists(path))
        {
            File.Delete(path);
            if (logSaveOperations) Debug.Log($"[SaveManager] Deleted {path}");
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (logSaveOperations)
            Debug.Log($"[SaveManager] Scene loaded: {scene.name} (registry: {_registry.Count})");
    }
}