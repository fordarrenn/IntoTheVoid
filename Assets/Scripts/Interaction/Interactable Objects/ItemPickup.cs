using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [Header("Item")]
    [Tooltip("Unique ID used in inventory, e.g. 'RustyKey', 'Coin', 'Battery'.")] // change and add more
    [SerializeField] string itemId = "RustyKey";

    [Tooltip("Human-readable name shown in the popup, e.g. 'Rusty Key'.")]
    [SerializeField] string displayName = "Rusty Key";

    [Tooltip("How many of this item to add at once.")]
    [SerializeField] int amount = 1;

    [Header("Feedback")]
    [Tooltip("Show a popup when picked up?")]
    [SerializeField] bool showPopup = true;

    [Tooltip("Play a sound? (optional AudioSource on this object.)")] // kembangin
    [SerializeField] AudioSource pickupSound;

    [Header("Saving")]
    [Tooltip("Should picking this up trigger an autosave? (Implement on coin pls)")]
    [SerializeField] bool triggersSave = false;

    private bool _consumed = false;

    public string GetPrompt() => $"Pick up {displayName}";
    public bool CanInteract(GameObject _) => !_consumed;

    public void Interact(GameObject interactor)
    {
        if (_consumed) return;
        _consumed = true;

        PlayerInventory.Instance.Add(itemId, amount);

        if (showPopup)
            GameEvents.ShowPopup?.Invoke("Item Acquired", displayName);

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound.clip, transform.position);

        if (triggersSave)
            GameEvents.SaveRequested?.Invoke();

        Destroy(gameObject);
    }
}