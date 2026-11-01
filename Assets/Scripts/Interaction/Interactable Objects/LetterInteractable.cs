using UnityEngine;

public class LetterInteractable : MonoBehaviour, IInteractable
{
    [Header("Popup Text")]
    [SerializeField] string popupTitle = "Letter";

    [TextArea(6, 25)]
    [SerializeField] string popupBody =
@"If you're reading this, then you've probably just woken up in this room, just like I did.

I don't know where we are, or how we got here. I've tried looking for a way out, but the elevator won't open without a key.

I found out that the key is hidden inside one of the rooms down the hallway.

Look for the room with the darker-colored door. That's where you'll find it.

I don't know what's waiting for you in there, but I wouldn't waste too much time.

And whatever you do...

Don't trust this place.

— Someone who was here before you.";

    [Header("Prompt")]
    [SerializeField] string promptText = "Read Letter";

    [Header("Options")]
    [SerializeField] bool destroyOnRead = false;

    private bool _read = false;

    void Awake()
    {
        // Safety guard: LetterInteractable must NEVER be on Elevator or its children
        if (IsOnElevator())
        {
            Debug.LogWarning($"[LetterInteractable] Removed misplaced LetterInteractable from '{gameObject.name}'.");
            Destroy(this);
        }
    }

    bool IsOnElevator()
    {
        if (gameObject.name.IndexOf("Elevator", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (transform.parent != null && transform.parent.name.IndexOf("Elevator", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public string GetPrompt() => IsOnElevator() ? "" : promptText;

    public bool CanInteract(GameObject _)
    {
        if (IsOnElevator()) return false;
        return !_read || !destroyOnRead;
    }

    public void Interact(GameObject interactor)
    {
        if (IsOnElevator())
        {
            Destroy(this);
            return;
        }

        GameEvents.ShowPopup?.Invoke(popupTitle, popupBody);

        if (destroyOnRead)
        {
            _read = true;
            GameEvents.InteractPromptHidden?.Invoke();
            Destroy(gameObject);
        }
    }
}
