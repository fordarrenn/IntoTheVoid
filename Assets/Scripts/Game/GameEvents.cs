using System;

public static class GameEvents
{
    public static Action<string, string> ShowPopup;
    public static Action<string, string, float> ShowPopupWithDuration;
    /// <summary>RPG-style dialogue box: (speakerName, body, duration, portraitId).</summary>
    public static Action<string, string, float, string> ShowDialogueBox;
    public static Action PopupQueueFinished;

    public static Action InventoryChanged;

    public static Action<string> NoteAdded;
    public static Action<string> NoteRead;

    public static Action SaveRequested;
    public static Action<string> SaveCompleted;

    public static Action<string> InteractPromptShown;
    public static Action InteractPromptHidden;

    private static bool _isInputBlocked = false;
    public static bool IsInputBlocked
    {
        get => _isInputBlocked;
        set
        {
            _isInputBlocked = value;
            UIBlockingInput?.Invoke(value);
        }
    }
    public static Action<bool> UIBlockingInput;

    public static Action<string> ShowToast;

    // === Note reading ===
    /// <summary>Opens a full-screen parchment letter UI with the given title and body.</summary>
    public static Action<string, string> ShowNote;
}
