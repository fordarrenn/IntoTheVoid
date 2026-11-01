using System;

public static class GameEvents
{
    // === Popups ===
    public static Action<string, string> ShowPopup;
    public static Action<string, string, float> ShowPopupWithDuration;
    public static Action PopupQueueFinished;

    // === Inventory ===
    public static Action InventoryChanged;

    // === Notes ===
    public static Action<string> NoteAdded;
    public static Action<string> NoteRead;

    // === Saving ===
    public static Action SaveRequested;
    public static Action<string> SaveCompleted;

    // === Interaction prompts ===
    public static Action<string> InteractPromptShown;
    public static Action InteractPromptHidden;

    // === UI state / Input Blocking ===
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

    // === Notifications ===
    public static Action<string> ShowToast;
}
