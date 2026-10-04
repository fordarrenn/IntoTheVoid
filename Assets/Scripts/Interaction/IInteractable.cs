using UnityEngine;

// making contract
public interface IInteractable
{
    string GetPrompt();

    /// <summary>Can the player interact with this right now? 
    /// Return false to hide the prompt entirely (e.g., door already open).</summary>
    bool CanInteract(GameObject interactor);

    /// <summary>Called when the player presses the interact key.</summary>
    void Interact(GameObject interactor);
}