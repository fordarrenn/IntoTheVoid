using UnityEngine;

/// <summary>
/// Attach this to the letter_body object (needs a Collider + IInteractable raycast layer).
/// – When the player looks at / walks near the letter, the interact prompt shows "Clicked E to open".
/// – When the player presses [E], a popup fires: "Search for a key to unlock next level".
/// </summary>
public class LetterInteractable : MonoBehaviour, IInteractable
{
    [Header("Popup Text")]
    [Tooltip("Popup title shown when the player presses E.")]
    [SerializeField] string popupTitle = "Letter";

    [Tooltip("Popup body shown when the player presses E.")]
    [TextArea(3, 8)]
    [SerializeField] string popupBody = "Search for a key to unlock next level";

    [Header("Prompt")]
    [Tooltip("Text displayed in the interact-prompt HUD when the player is in range.")]
    [SerializeField] string promptText = "Clicked E to open";

    [Header("Options")]
    [Tooltip("Destroy the letter after it has been read once?")]
    [SerializeField] bool destroyOnRead = false;

    private bool _read = false;

    // --- IInteractable ---

    public string GetPrompt() => promptText;

    public bool CanInteract(GameObject _) => !_read || !destroyOnRead;

    public void Interact(GameObject interactor)
    {
        GameEvents.ShowPopup?.Invoke(popupTitle, popupBody);

        if (destroyOnRead)
        {
            _read = true;
            GameEvents.InteractPromptHidden?.Invoke();
            Destroy(gameObject);
        }
    }
}
