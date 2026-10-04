using UnityEngine;

public class NotePickup : MonoBehaviour, IInteractable
{
    [Header("Note Data")]
    [SerializeField] string noteId = "Note_01";
    [SerializeField] string noteTitle = "Torn Letter"; // generate unique nanti

    [TextArea(5, 15)]
    [SerializeField] string noteBody = "The words are smudged...";

    private bool _consumed = false;

    public string GetPrompt() => $"Read {noteTitle}";
    public bool CanInteract(GameObject _) => !_consumed;

    public void Interact(GameObject interactor)
    {
        if (_consumed) return;
        _consumed = true;

        // Store in inventory as a note ID. The notes UI reads from this
        PlayerInventory.Instance.Add(noteId);

        // Show the note's content in a popup
        // kembangin
        GameEvents.ShowPopup?.Invoke(noteTitle, noteBody);

        Destroy(gameObject);
    }
}