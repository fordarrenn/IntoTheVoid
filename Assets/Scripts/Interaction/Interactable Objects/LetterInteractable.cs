using UnityEngine;

public class LetterInteractable : MonoBehaviour, IInteractable
{
    [Header("Popup Text")]
    [SerializeField] string popupTitle = "Letter";

    [TextArea(3, 8)]
    [SerializeField] string popupBody = "Search for a key to unlock next level";

    [Header("Prompt")]
    [SerializeField] string promptText = "Clicked E to open";

    [Header("Options")]
    [SerializeField] bool destroyOnRead = false;

    private bool _read = false;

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
