using UnityEngine;

public class SaveableObject : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private string objectId;

    [Header("State")]
    [Tooltip("Boolean")]
    [SerializeField] private bool flagBool = false;
    [SerializeField] private int flagInt = 0;
    [SerializeField] private string flagString = "";

    public string ObjectId => objectId;
    public bool FlagBool { get => flagBool; set => flagBool = value; }
    public int FlagInt   { get => flagInt;   set => flagInt   = value; }
    public string FlagString { get => flagString; set => flagString = value; }

    public event System.Action<SaveableObject> StateRestored;
    public void NotifyStateRestored() => StateRestored?.Invoke(this);

    void Awake()
    {
        if (string.IsNullOrEmpty(objectId))
        {
            // Deterministic fallback: scene + name. Do NOT use GUID here
            // it changes every scene reload and breaks save matching.
            objectId = $"{gameObject.scene.name}_{name}";
            Debug.LogWarning($"[SaveableObject] No ID assigned for '{name}'. " +
                             $"Using fallback: {objectId}. Assign a stable ID in the inspector!");
        }

        SaveManager.Register(this);
    }

    void OnDestroy()
    {
        SaveManager.Unregister(this);
    }

// UNITY EDITOR ZONE - DO NOT TOUCH THIS UNLESS YOU KNOW WHAT YOU'RE DOING
#if UNITY_EDITOR
    [ContextMenu("Generate New Stable ID")]
    void GenerateNewId()
    {
        objectId = $"{gameObject.scene.name}_{name}_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}