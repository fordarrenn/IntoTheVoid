using UnityEngine;

// Le Vending Machine
public class VendingMachineInteractable : MonoBehaviour, IInteractable
{
    [Header("Cost")]
    [SerializeField] string costItemId = "Coin";
    [SerializeField] int costAmount = 1;

    [Header("Save Link (optional)")]
    [SerializeField] SaveableObject saveable;

    [Header("Feedback")]
    [SerializeField] string successPopup = "Game Saved";
    [SerializeField] string failPopup = "It needs a coin.";

    [Header("Optional Animation")]
    [SerializeField] Animator machineAnimator;
    [SerializeField] string dispenseTriggerName = "Dispense";

    void Reset() { saveable = GetComponent<SaveableObject>(); }
    void Awake() { if (saveable == null) saveable = GetComponent<SaveableObject>(); }

    public string GetPrompt() => "Insert Coin (Save)";
    public bool CanInteract(GameObject _) => !SaveSlotOverlayUI.IsOpen;

    public void Interact(GameObject interactor)
    {
        if (SaveSlotOverlayUI.IsOpen) return;

        string coinId = FindCoinId();
        if (string.IsNullOrEmpty(coinId))
        {
            GameEvents.ShowPopup?.Invoke("", failPopup);
            return;
        }

        SaveSlotOverlayUI.OpenSaveOverlay(slot =>
        {
            string coinToConsume = FindCoinId();
            if (string.IsNullOrEmpty(coinToConsume)) return;

            PlayerInventory.Instance.Remove(coinToConsume, costAmount);

            if (machineAnimator != null)
                machineAnimator.SetTrigger(dispenseTriggerName);

            if (saveable != null)
            {
                saveable.FlagBool = true;
                saveable.FlagInt += 1;
            }

            SaveManager.EnsureInstance().Save(slot);
            GameEvents.ShowPopup?.Invoke("Vending Machine", $"{successPopup} ({slot}).");
        });
    }

    private string FindCoinId()
    {
        if (PlayerInventory.Instance == null) return null;
        if (PlayerInventory.Instance.Has(costItemId, costAmount)) return costItemId;
        if (PlayerInventory.Instance.Has("Coin", costAmount)) return "Coin";
        if (PlayerInventory.Instance.Has("coin", costAmount)) return "coin";
        return null;
    }
}
