using UnityEngine;

/// <summary>
/// Attach this to the elevator/lift root or a child trigger object.
/// Requires a Trigger Collider on the same GameObject.
/// 
/// When the player enters the trigger zone WITHOUT the required key in their inventory,
/// a popup fires: "Use key to unlock".
/// 
/// The popup only fires once per entry so it doesn't spam every frame.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ElevatorProximityPrompt : MonoBehaviour
{
    [Header("Key Requirement")]
    [Tooltip("Must match the itemId used in the key's ItemPickup and ElevatorInteractable.")]
    [SerializeField] string requiredKeyId = "Key_01";

    [Header("Popup Text")]
    [SerializeField] string popupTitle = "Locked";

    [TextArea(2, 5)]
    [SerializeField] string popupBody = "Use key to unlock";

    [Header("Cooldown")]
    [Tooltip("Seconds before the popup can appear again (prevents spam on re-entry).")]
    [SerializeField] float repromptCooldown = 5f;

    private float _lastPromptTime = -999f;

    void Awake()
    {
        // Make sure the collider is set as trigger
        var col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            col.isTrigger = true;
            Debug.LogWarning("[ElevatorProximityPrompt] Collider was not set as Trigger – fixed automatically.", this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        bool hasKey = PlayerInventory.Instance != null && PlayerInventory.Instance.Has(requiredKeyId);
        if (hasKey) return;

        // Cooldown check so it doesn't fire every time the player jitters in/out
        if (Time.time - _lastPromptTime < repromptCooldown) return;

        _lastPromptTime = Time.time;
        GameEvents.ShowPopup?.Invoke(popupTitle, popupBody);
    }
}
