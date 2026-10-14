using UnityEngine;

/// Attach this to the elevator panel/button (a child object with a Collider).
/// When the player presses [E] nearby, it checks if they have the required key.
/// If yes: consumes key, opens the ElevatorDoors, and shows a popup.
/// If no: shows a "locked" popup instead.
public class ElevatorInteractable : MonoBehaviour, IInteractable
{
    [Header("Key Requirement")]
    [Tooltip("The itemId of the key the player needs. Must match the key's Item Id in ItemPickup.")]
    [SerializeField] string requiredKeyId = "Key_01";

    [Header("References")]
    [Tooltip("The ElevatorDoors component on the elevator root.")]
    [SerializeField] ElevatorDoors elevatorDoors;

    [Header("Popup Text")]
    [SerializeField] string unlockedText = "The elevator hums to life. The doors slide open.";
    [SerializeField] string lockedText   = "The elevator won't budge. I need a key.";
    [SerializeField] string promptText   = "Open Elevator [E]";

    private bool _unlocked = false;

    // --- IInteractable ---

    public string GetPrompt() => _unlocked ? "" : promptText;

    public bool CanInteract(GameObject _) => !_unlocked;

    public void Interact(GameObject interactor)
    {
        if (_unlocked) return;

        if (PlayerInventory.Instance != null && PlayerInventory.Instance.Has(requiredKeyId))
        {
            _unlocked = true;

            // Consume key from inventory
            PlayerInventory.Instance.Remove(requiredKeyId);

            // Open the doors
            if (elevatorDoors != null)
                elevatorDoors.Open();
            else
                Debug.LogWarning("[ElevatorInteractable] No ElevatorDoors assigned!");

            GameEvents.ShowPopup?.Invoke("", unlockedText);
            GameEvents.InteractPromptHidden?.Invoke();
        }
        else
        {
            GameEvents.ShowPopup?.Invoke("Locked", lockedText);
        }
    }
}
