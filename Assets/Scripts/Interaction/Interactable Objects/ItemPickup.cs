using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [Header("Item")]
    [Tooltip("Unique ID used in inventory, e.g. 'Key_01', 'RustyKey', 'Coin', 'Battery'.")]
    [SerializeField] string itemId = "RustyKey";

    [Tooltip("Human-readable name shown in the prompt/dialogue, e.g. 'Lift key'.")]
    [SerializeField] string displayName = "Rusty Key";

    [Tooltip("How many of this item to add at once.")]
    [SerializeField] int amount = 1;

    [Header("Feedback")]
    [Tooltip("Show a popup when picked up? (Ignored if item is a key or inner dialogue is used)")]
    [SerializeField] bool showPopup = true;

    [Tooltip("Play a sound? (optional AudioSource on this object.)")]
    [SerializeField] AudioSource pickupSound;

    [Header("Saving")]
    [Tooltip("Should picking this up trigger an autosave?")]
    [SerializeField] bool triggersSave = false;

    private bool _consumed = false;

    public string GetPrompt() => $"Pick up {displayName}";
    public bool CanInteract(GameObject _) => !_consumed;

    public void Interact(GameObject interactor)
    {
        if (_consumed) return;
        _consumed = true;

        if (PlayerInventory.Instance != null)
            PlayerInventory.Instance.Add(itemId, amount);

        // Check if item is a key
        bool isKeyItem = (itemId != null && itemId.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (displayName != null && displayName.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0);

        if (isKeyItem)
        {
            // Inner monologue sequence requested by user:
            GameEvents.ShowPopupWithDuration?.Invoke("", "This must be the key", 2.4f);
            GameEvents.ShowPopupWithDuration?.Invoke("", "I should head back to the elevator.", 2.8f);
        }
        else if (showPopup)
        {
            GameEvents.ShowPopup?.Invoke("Item Acquired", displayName);
        }

        if (pickupSound != null && pickupSound.clip != null)
            AudioSource.PlayClipAtPoint(pickupSound.clip, transform.position);

        if (triggersSave)
            GameEvents.SaveRequested?.Invoke();

        Destroy(gameObject);
    }
}
