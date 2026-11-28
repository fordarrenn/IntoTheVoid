using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [Header("Item")]
    [SerializeField] string itemId = "RustyKey";
    [SerializeField] string displayName = "Rusty Key";
    [SerializeField] int amount = 1;

    [Header("Feedback")]
    [SerializeField] bool showPopup = true;
    [SerializeField] AudioSource pickupSound;
    [SerializeField] AudioClip pickupClip;

    [Header("Elevator Key Item")]
    [Tooltip("When true, picking up this item shows the 'head to the elevator' hint, even if the name doesn't contain 'key'.")]
    [SerializeField] bool isElevatorKeyItem = false;
    [SerializeField] string pickupHint   = "This must be the key.";
    [SerializeField] string elevatorHint = "I should head back to the elevator.";

    [Header("Saving")]
    [SerializeField] bool triggersSave = false;

    private bool _consumed = false;

    void Awake()
    {
        if (pickupClip == null)
        {
            bool isCoin = (itemId != null && itemId.IndexOf("coin", System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                          (displayName != null && displayName.IndexOf("coin", System.StringComparison.OrdinalIgnoreCase) >= 0);

            if (isCoin)
            {
                pickupClip = Resources.Load<AudioClip>("Audio/SFX/coin_sfx") ?? Resources.Load<AudioClip>("Audio/coin_sfx");
#if UNITY_EDITOR
                if (pickupClip == null)
                    pickupClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/coin_sfx.mp3")
                              ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/coin_sfx.mp3");
#endif
            }
        }
    }

    public string GetPrompt() => $"Pick up {displayName}";
    public bool CanInteract(GameObject _) => !_consumed;

    public void Interact(GameObject interactor)
    {
        if (_consumed) return;
        _consumed = true;

        if (PlayerInventory.Instance != null)
            PlayerInventory.Instance.Add(itemId, amount);

        bool isKeyItem = isElevatorKeyItem ||
                         (itemId != null && itemId.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (displayName != null && displayName.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0);

        if (isKeyItem)
        {
            GameEvents.ShowPopupWithDuration?.Invoke("", pickupHint, 2.4f);
            GameEvents.ShowPopupWithDuration?.Invoke("", elevatorHint, 2.8f);
        }
        else if (showPopup)
        {
            GameEvents.ShowPopup?.Invoke("Item Acquired", displayName);
        }

        AudioClip clipToPlay = (pickupSound != null && pickupSound.clip != null) ? pickupSound.clip : pickupClip;
        if (clipToPlay != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(clipToPlay);
            else
                AudioSource.PlayClipAtPoint(clipToPlay, transform.position);
        }

        if (triggersSave)
            GameEvents.SaveRequested?.Invoke();

        Destroy(gameObject);
    }
}
