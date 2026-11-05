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

        // Play letter sound effect
        var letterClip = Resources.Load<AudioClip>("Audio/SFX/letter_sfx");
        if (letterClip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(letterClip);

        // Show the note in the parchment letter UI
        // Falls back to the regular popup if ShowNote has no listeners
        if (GameEvents.ShowNote != null)
            GameEvents.ShowNote.Invoke(noteTitle, noteBody);
        else
            GameEvents.ShowPopup?.Invoke(noteTitle, noteBody);

        Destroy(gameObject);
    }
}
