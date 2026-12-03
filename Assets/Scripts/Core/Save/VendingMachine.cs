using UnityEngine;
using UnityEngine.InputSystem;

public class VendingMachine : MonoBehaviour, IInteractable
{
    [Header("Requirements")]
    [SerializeField] private string requiredItemId = "Coin";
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
        if (GameEvents.IsInputBlocked || SaveSlotOverlayUI.IsOpen) return;
        if (_player == null)
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            if (p != null) _player = p.transform;
            if (_player == null) return;
        }
        if (Vector3.Distance(_player.position, transform.position) > interactRange) return;

        bool pressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                       || Input.GetKeyDown(interactKey);
        if (pressed) TryInteract();
    }

    public string GetPrompt() => "Insert Coin (Save)";
    public bool CanInteract(GameObject _) => !SaveSlotOverlayUI.IsOpen;
    public void Interact(GameObject _) => TryInteract();

    public void TryInteract()
    {
        if (SaveSlotOverlayUI.IsOpen) return;

        string matchedCoinId = FindCoinId();
        if (string.IsNullOrEmpty(matchedCoinId))
        {
            GameEvents.ShowPopup?.Invoke("", $"It needs {requiredAmount}x Coin.");
            return;
        }

        SaveSlotOverlayUI.OpenSaveOverlay(slot =>
        {
            string coinToConsume = FindCoinId();
            if (string.IsNullOrEmpty(coinToConsume)) return;

            PlayerInventory.Instance.Remove(coinToConsume, requiredAmount);
            if (saveable != null)
            {
                saveable.FlagBool = true;
                saveable.FlagInt += 1;
            }

            SaveManager.EnsureInstance().Save(slot);
            GameEvents.ShowPopup?.Invoke("Vending Machine", $"Game Saved to {slot}.");
        });
    }

    private string FindCoinId()
    {
        if (PlayerInventory.Instance == null) return null;
        if (PlayerInventory.Instance.Has(requiredItemId, requiredAmount)) return requiredItemId;
        if (PlayerInventory.Instance.Has("Coin", requiredAmount)) return "Coin";
        if (PlayerInventory.Instance.Has("coin", requiredAmount)) return "coin";
        return null;
    }
}
