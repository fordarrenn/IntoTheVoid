using UnityEngine;

//Le Vending Machine
public class VendingMachineInteractable : MonoBehaviour, IInteractable
{
    [Header("Cost")]
    [SerializeField] string costItemId = "Coin";
    [SerializeField] int costAmount = 1; // ubah di in-game

    [Header("Reward")]
    [SerializeField] string rewardItemId = "SodaCan";
    [SerializeField] string rewardDisplayName = "Soda Can";

    [Header("Feedback")]
    [SerializeField] string successPopup = "You bought a soda.";
    [SerializeField] string failPopup = "It needs a coin.";

    [Header("Optional Animation")]
    [SerializeField] Animator machineAnimator;
    [SerializeField] string dispenseTriggerName = "Dispense";

    public string GetPrompt() => "Insert Coin";
    public bool CanInteract(GameObject _) => true;

    public void Interact(GameObject interactor)
    {
        if (!PlayerInventory.Instance.Has(costItemId, costAmount))
        {
            GameEvents.ShowPopup?.Invoke("", failPopup);
            return;
        }

        PlayerInventory.Instance.Remove(costItemId, costAmount);
        PlayerInventory.Instance.Add(rewardItemId);

        if (machineAnimator != null)
            machineAnimator.SetTrigger(dispenseTriggerName);

        GameEvents.ShowPopup?.Invoke("Vending Machine", $"{successPopup} (+1 {rewardDisplayName})");
        GameEvents.SaveRequested?.Invoke();
    }
}