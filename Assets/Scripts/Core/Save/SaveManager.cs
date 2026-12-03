using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static readonly string[] DefaultSlots = { "Slot1", "Slot2", "Slot3" };

    public struct SaveSlotInfo
    {
        public string slotName;
        public bool exists;
        public string sceneName;
        public string saveTimestamp;
    }

    private static readonly string[] ProgressionScenes = { "Level_01", "Level_02", "Lobby", "RooftopNight" };

    [Serializable]
    private class ProgressData
    {
        public List<string> unlockedLevels = new();
    }

    public static SaveManager Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private string saveFolderName = "Saves";

    [Header("Debug")]
    [SerializeField] private bool logSaveOperations = true;

    private readonly Dictionary<string, SaveableObject> _registry = new();
    private readonly HashSet<string> _unlockedLevels = new(StringComparer.Ordinal);
    private bool _progressLoaded = false;

    private string SaveFolderPath =>
        Path.Combine(Application.persistentDataPath, saveFolderName);

    private string ProgressFilePath =>
        Path.Combine(SaveFolderPath, "progress.json");

    private string GetSavePath(string slot) =>
        Path.Combine(SaveFolderPath, $"{slot}.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (string.Equals(activeScene.name, "Bootstrap", StringComparison.OrdinalIgnoreCase) ||
            (string.IsNullOrEmpty(activeScene.name) && activeScene.buildIndex == 0))
        {
            return;
        }
        EnsureInstance();
    }

    public static SaveManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<SaveManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }
        var go = new GameObject("[SaveManager]");
        Instance = go.AddComponent<SaveManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    public static string FormatSceneDisplayName(string sceneName)
    {
        return sceneName switch
        {
            "Level_01" => "LEVEL 1",
            "Level_02" => "LEVEL 2",
            "Lobby" => "LOBBY",
            "RooftopNight" => "ROOFTOP NIGHT",
            _ => string.IsNullOrEmpty(sceneName) ? "UNKNOWN" : sceneName.ToUpperInvariant()
        };
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadProgress();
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
            if (data == null)
            {
                Debug.LogError($"[SaveManager] Save file at {path} is empty or invalid.");
                return false;
            }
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

    public SaveSlotInfo GetSlotInfo(string slot)
    {
        var info = new SaveSlotInfo { slotName = slot, exists = false };
        string path = GetSavePath(slot);
        if (!File.Exists(path)) return info;

        try
        {
            string json = File.ReadAllText(path);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return info;

            info.exists = true;
            info.sceneName = data.sceneName;
            info.saveTimestamp = data.saveTimestamp;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed reading slot info '{slot}': {e.Message}");
        }

        return info;
    }

    private IEnumerator LoadRoutine(SaveData data)
    {
        if (string.IsNullOrEmpty(data.sceneName))
        {
            Debug.LogError("[SaveManager] Save has no sceneName — aborting load.");
            yield break;
        }

        Time.timeScale = 1f;
        GameEvents.IsInputBlocked = false;
        _registry.Clear();

        var loadOp = SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Single);
        if (loadOp == null)
        {
            Debug.LogError($"[SaveManager] Failed to start loading scene '{data.sceneName}'.");
            yield break;
        }
        while (!loadOp.isDone) yield return null;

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
            CameraSwitcher.EnsureSingleListener();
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
                obj.NotifyStateRestored();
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

    public string GetLatestSlot()
    {
        string latestSlot = null;
        DateTime latestTime = DateTime.MinValue;

        foreach (string slot in DefaultSlots)
        {
            string path = GetSavePath(slot);
            if (!File.Exists(path)) continue;
            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (latestSlot == null || writeTime > latestTime)
            {
                latestSlot = slot;
                latestTime = writeTime;
            }
        }
        return latestSlot;
    }

    public bool HasAnySave() => !string.IsNullOrEmpty(GetLatestSlot());

    public bool LoadLatest()
    {
        string latest = GetLatestSlot();
        return !string.IsNullOrEmpty(latest) && Load(latest);
    }

    public string GetLatestSlotForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return null;
        string latestSlot = null;
        DateTime latestTime = DateTime.MinValue;

        foreach (string slot in DefaultSlots)
        {
            string path = GetSavePath(slot);
            if (!File.Exists(path)) continue;
            var info = GetSlotInfo(slot);
            if (!info.exists || !string.Equals(info.sceneName, sceneName, StringComparison.Ordinal)) continue;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (latestSlot == null || writeTime > latestTime)
            {
                latestSlot = slot;
                latestTime = writeTime;
            }
        }
        return latestSlot;
    }

    public bool IsLevelUnlocked(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (string.Equals(sceneName, "Level_01", StringComparison.Ordinal)) return true;

        LoadProgress();
        if (_unlockedLevels.Contains(sceneName)) return true;

        foreach (string slot in DefaultSlots)
        {
            var info = GetSlotInfo(slot);
            if (info.exists && string.Equals(info.sceneName, sceneName, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public void UnlockLevel(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        LoadProgress();
        if (_unlockedLevels.Add(sceneName))
            SaveProgress();
    }

    public void DeleteAllSavesAndResetProgress()
    {
        foreach (string slot in DefaultSlots)
            DeleteSave(slot);

        _unlockedLevels.Clear();
        _unlockedLevels.Add("Level_01");
        _progressLoaded = true;
        SaveProgress();

        if (logSaveOperations)
            Debug.Log("[SaveManager] Erased all saves and reset unlocked levels to Level_01.");
    }

    private void LoadProgress()
    {
        if (_progressLoaded) return;
        _progressLoaded = true;
        _unlockedLevels.Clear();
        _unlockedLevels.Add("Level_01");

        if (!File.Exists(ProgressFilePath)) return;
        try
        {
            string json = File.ReadAllText(ProgressFilePath);
            var progress = JsonUtility.FromJson<ProgressData>(json);
            if (progress?.unlockedLevels == null) return;
            foreach (string lvl in progress.unlockedLevels)
            {
                if (!string.IsNullOrEmpty(lvl))
                    _unlockedLevels.Add(lvl);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed to read progress: {e.Message}");
        }
    }

    private void SaveProgress()
    {
        try
        {
            Directory.CreateDirectory(SaveFolderPath);
            var data = new ProgressData { unlockedLevels = new List<string>(_unlockedLevels) };
            File.WriteAllText(ProgressFilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Failed to save progress: {e.Message}");
        }
    }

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
        for (int i = 0; i < ProgressionScenes.Length; i++)
        {
            if (string.Equals(scene.name, ProgressionScenes[i], StringComparison.Ordinal))
            {
                UnlockLevel(scene.name);
                break;
            }
        }

        if (logSaveOperations)
            Debug.Log($"[SaveManager] Scene loaded: {scene.name} (registry: {_registry.Count})");
    }
}