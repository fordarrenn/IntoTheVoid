using UnityEngine;

/// <summary>
/// Unified interactable for readable notes and letters, optionally backed by NoteDatabase.
/// </summary>
public class NotePickup : MonoBehaviour, IInteractable
{
    [Header("Note Data")]
    [SerializeField] NoteDatabase noteDatabase;
    [SerializeField] string noteId = "Note_01";
    [SerializeField] string noteTitle = "Torn Letter";

    [TextArea(5, 18)]
    [SerializeField] string noteBody = "The words are smudged...";

    [Header("Behavior")]
    [SerializeField] bool collectToInventory = true;
    [SerializeField] bool destroyOnRead = true;
    [SerializeField] bool useParchmentUI = true;
    [SerializeField] string promptOverride = "";

    private bool _consumed = false;

    void Awake()
    {
        if (noteDatabase == null)
            noteDatabase = Resources.Load<NoteDatabase>("Data/NoteDatabase");

        var entry = noteDatabase != null ? noteDatabase.Get(noteId) : null;
        if (entry != null)
        {
            if (string.IsNullOrEmpty(noteTitle) || noteTitle == "Torn Letter")
                noteTitle = entry.title;
            if (string.IsNullOrEmpty(noteBody) || noteBody == "The words are smudged...")
                noteBody = entry.body;
        }
    }

    public string GetPrompt() => !string.IsNullOrEmpty(promptOverride)
        ? promptOverride
        : (string.IsNullOrWhiteSpace(noteTitle) ? "Read Letter" : $"Read {noteTitle}");

    public bool CanInteract(GameObject _) => !(_consumed && destroyOnRead);

    public void Interact(GameObject interactor)
    {
        if (_consumed && destroyOnRead) return;

        if (collectToInventory && !_consumed && PlayerInventory.Instance != null)
            PlayerInventory.Instance.Add(noteId);

        AudioClip letterClip = AudioUtility.LoadClip("letter_sfx");
        AudioUtility.PlaySFX(letterClip, transform.position);

        if (useParchmentUI && GameEvents.ShowNote != null)
            GameEvents.ShowNote.Invoke(noteTitle, noteBody);
        else
            GameEvents.ShowPopup?.Invoke(noteTitle, noteBody);

        if (destroyOnRead)
        {
            _consumed = true;
            GameEvents.InteractPromptHidden?.Invoke();
            Destroy(gameObject);
        }
    }
}
