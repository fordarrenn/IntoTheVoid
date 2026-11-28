using UnityEngine;

// OPTIONAL
public class ChestInteractable : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class LootEntry
    {
        public string itemId = "Coin";
        public string displayName = "Coin";
        public int amount = 1;
    }

    [Header("Loot")]
    [SerializeField] private LootEntry[] loot;

    [Header("Animation")]
    [SerializeField] Animator chestAnimator;
    [SerializeField] string openTriggerName = "Open";

    [Header("Feedback")]
    [SerializeField] string headerPopup = "Chest Opened";

    private bool _opened = false;

    public string GetPrompt() => "Open Chest";
    public bool CanInteract(GameObject _) => !_opened;

    public void Interact(GameObject interactor)
    {
        if (_opened) return;
        _opened = true;

        if (chestAnimator != null)
            chestAnimator.SetTrigger(openTriggerName);

        // Auto-loot each item
        if (loot != null)
        {
            foreach (var entry in loot)
            {
                if (string.IsNullOrEmpty(entry.itemId)) continue;
                PlayerInventory.Instance.Add(entry.itemId, entry.amount);

                string line = entry.amount > 1
                    ? $"{entry.displayName} x{entry.amount}"
                    : entry.displayName;

                GameEvents.ShowPopup?.Invoke("Found", line);
            }
        }

        GameEvents.SaveRequested?.Invoke();
    }
}