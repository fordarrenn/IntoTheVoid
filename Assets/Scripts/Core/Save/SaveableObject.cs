using UnityEngine;

public class SaveableObject : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Unique across the entire game. Must never change after shipping.")]
    [SerializeField] private string objectId;

    [Header("State")]
    [Tooltip("Generic boolean like 'opened', 'consumed', 'activated', etc.")]
    [SerializeField] private bool flagBool = false;

    [Tooltip("Generic integer — counters, puzzle progress.")]
    [SerializeField] private int flagInt = 0;

    [Tooltip("Generic string — rarely used, but available.")]
    [SerializeField] private string flagString = "";

    public string ObjectId => objectId;
    public bool FlagBool { get => flagBool; set => flagBool = value; }
    public int FlagInt   { get => flagInt;   set => flagInt   = value; }
    public string FlagString { get => flagString; set => flagString = value; }

    void Awake()
    {
        // Auto-generate ID if left blank (helps during prototyping)
        if (string.IsNullOrEmpty(objectId))
        {
            objectId = System.Guid.NewGuid().ToString();
            Debug.LogWarning($"[SaveableObject] Auto-generated ID for {name}: {objectId}. " +
                             "Assign a stable ID for shipping builds.");
        }

        // Register with the SaveManager
        SaveManager.Register(this);
    }

    void OnDestroy()
    {
        SaveManager.Unregister(this);
    }

#if UNITY_EDITOR
    [ContextMenu("Generate New Stable ID")]
    void GenerateNewId()
    {
        objectId = $"{gameObject.scene.name}_{name}_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}