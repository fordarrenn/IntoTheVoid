using UnityEngine;

public class VendingMachine : MonoBehaviour
{
    [Header("Requirements")]
    [SerializeField] private string requiredItemId = "coin";
    [SerializeField] private int requiredAmount = 1;

    [Header("Save Link")]
    [SerializeField] private SaveableObject saveable;

    [Header("References")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float interactRange = 2.5f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private Transform _player;

    void Reset() { saveable = GetComponent<SaveableObject>(); }
    void Awake() { if (saveable == null) saveable = GetComponent<SaveableObject>(); }
    void Start()
    {
        var p = GameObject.FindGameObjectWithTag(playerTag);
        if (p != null) _player = p.transform;
    }

    void Update()
    {
        if (_player == null) return;
        if (Vector3.Distance(_player.position, transform.position) > interactRange) return;
        if (Input.GetKeyDown(interactKey)) TryInteract();
    }

    public void TryInteract()
    {
        if (saveable == null) { Debug.LogWarning("[VendingMachine] No SaveableObject linked."); return; }
        if (saveable.FlagBool) { Debug.Log("[VendingMachine] Already used."); return; }

        if (PlayerInventory.Instance == null ||
            !PlayerInventory.Instance.Has(requiredItemId, requiredAmount))
        {
            Debug.Log($"[VendingMachine] Need {requiredAmount}x {requiredItemId}.");
            return;
        }

        PlayerInventory.Instance.Remove(requiredItemId, requiredAmount);
        saveable.FlagBool = true;
        saveable.FlagInt += 1;

        Debug.Log("[VendingMachine] Used. Requesting save...");
        GameEvents.SaveRequested?.Invoke();   // ← your existing event
    }
}