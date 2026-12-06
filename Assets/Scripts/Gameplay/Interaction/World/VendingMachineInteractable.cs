using UnityEngine;

public class VendingMachineInteractable : MonoBehaviour, IInteractable
{
    [Header("Cost")]
    [Tooltip("EXACT NAME PLS (e.g., 'Coin_Heart')")]
    [SerializeField] string costItemId = "Coin_Heart"; 
    [SerializeField] int costAmount = 1;

    [Header("Save Link")]
    [SerializeField] SaveableObject saveable;

    [Header("Feedback")]
    [SerializeField] string successPopup = "Game Saved";

    [Header("Optional Animation")]
    [SerializeField] Animator machineAnimator;
    [SerializeField] string dispenseTriggerName = "Dispense";

    void Reset() 
    { 
        saveable = GetComponent<SaveableObject>(); 
    }
    
    void Awake() 
    { 
        if (saveable == null) saveable = GetComponent<SaveableObject>(); 
    }

    public string GetPrompt() => "Insert Coin (Save)";
    
    public bool CanInteract(GameObject _) => !SaveSlotOverlayUI.IsOpen; 

    public void Interact(GameObject interactor)
    {
        if (SaveSlotOverlayUI.IsOpen) return;

        // 1. Check if player has the EXACT item (No bypassing)
        if (PlayerInventory.Instance == null || !PlayerInventory.Instance.Has(costItemId, costAmount))
        {
            GameEvents.ShowPopup?.Invoke("Vending Machine", "It needs a coin.");
            return;
        }

        // 2. Open your custom Horror UI overlay
        SaveSlotOverlayUI.OpenSaveOverlay(slot =>
        {
            // 3. Double check they still have the coin
            if (!PlayerInventory.Instance.Has(costItemId, costAmount)) return;

            // 4. Consume the coin
            PlayerInventory.Instance.Remove(costItemId, costAmount);

            // 5. Play animation
            if (machineAnimator != null)
                machineAnimator.SetTrigger(dispenseTriggerName);

            // 6. Update SaveableObject State
            if (saveable != null)
            {
                saveable.FlagBool = true;
                saveable.FlagInt += 1;
            }

            // 7. Save to JSON
            SaveManager.EnsureInstance().Save(slot);
            
            // 8. Show success message
            GameEvents.ShowPopup?.Invoke("Vending Machine", $"{successPopup} ({slot}).");
            
        }, () => {
            // This is the "On Cancelled" action. 
            // If they press ESC to close the UI, nothing is consumed and game resumes.
            Debug.Log("[Vending Machine] Save cancelled by player.");
        });
    }
}