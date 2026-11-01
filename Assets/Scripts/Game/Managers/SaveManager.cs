using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { 
        get; 
        private set; 
    }

    [Header("Config")]
    [Tooltip("Subfolder under Application.persistentDataPath for save files.")]
    [SerializeField] private string saveFolderName = "Saves";

    [Tooltip("If true, also saves automatically when a level is loaded.")]
    [SerializeField] private bool autoSaveOnSceneLoad = false;

    [Header("Debug")]
    [SerializeField] private bool logSaveOperations = true;

    private readonly Dictionary<string, SaveableObject> _registry = new();

    private string SaveFolderPath =>
        Path.Combine(Application.persistentDataPath, saveFolderName);

    private string GetSavePath(string slot) => 
        Path.Combine(SaveFolderPath, $"{slot}.json");

    // == LIFECYCLE ==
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

    // Regist
    public static void Register(SaveableObject obj)
    {
        if (Instance == null || obj == null) return;
        if (string.IsNullOrEmpty(obj.ObjectId)) return;

        if (Instance._registry.ContainsKey(obj.ObjectId))
        {
            Debug.LogWarning($"[SaveManager] Duplicate SaveableObject ID: {obj.ObjectId}");
            return;
        }

        Instance._registry[obj.ObjectId] = obj;
    }

    public static void Unregister(SaveableObject obj)
    {
        if (Instance == null || obj == null) return;
        Instance._registry.Remove(obj.ObjectId);
    }

    // Save
    private void HandleSaveRequested()
    {
        Save("Slot1");
    }

    public void Save(string slot)
    {
        SaveData data = CaptureGameState(slot);

        try
        {
            Directory.CreateDirectory(SaveFolderPath);
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(GetSavePath(slot), json);

            if (logSaveOperations)
                Debug.Log($"[SaveManager] Saved to {GetSavePath(slot)}");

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

        // --- Player position ---
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            data.playerPosition = player.transform.position;
            data.playerRotation = player.transform.eulerAngles;
        }

        // --- Inventory ---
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

        // --- World state (all SaveableObjects) ---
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
                Debug.Log($"[SaveManager] Loading from {path}");

            StartCoroutine(LoadRoutine(data));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Load failed: {e.Message}");
            return false;
        }
    }

    private System.Collections.IEnumerator LoadRoutine(SaveData data)
    {
        // --- Unload any currently-loaded gameplay scene first ---
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.name == data.sceneName && s.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(s);
                break;
            }
        }

        // --- Now load the save's scene ---
        if (!string.IsNullOrEmpty(data.sceneName))
        {
            var loadOp = SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Additive);
            while (!loadOp.isDone) yield return null;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(data.sceneName));
        }

        yield return null;   // let Awake/Start run

        // 1. Restore inventory
        if (PlayerInventory.Instance != null)
        {
            // Clear existing inventory first
            foreach (var kvp in new List<string>(PlayerInventory.Instance.GetAllRaw().Keys))
                PlayerInventory.Instance.Remove(kvp, int.MaxValue);

            // Add items from save
            foreach (var entry in data.inventory)
                PlayerInventory.Instance.Add(entry.itemId, entry.amount);
        }

        // 2. Restore player position
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;  // must disable to teleport reliably
            player.transform.position = data.playerPosition;
            player.transform.eulerAngles = data.playerRotation;
            if (cc != null) cc.enabled = true;
        }

        // 3. Restore world state (doors, chests, items)
        foreach (var state in data.worldStates)
        {
            if (_registry.TryGetValue(state.objectId, out var obj) && obj != null)
            {
                obj.FlagBool   = state.flagBool;
                obj.FlagInt    = state.flagInt;
                obj.FlagString = state.flagString;
            }
        }

        if (logSaveOperations)
            Debug.Log("[SaveManager] Load complete.");
    }

    // UTILS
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
        if (autoSaveOnSceneLoad && !scene.name.StartsWith("Level"))
        {
            // try saveable first then this if needed
        }
    }
}