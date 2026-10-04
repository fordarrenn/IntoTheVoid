using System;

public static class GameEvents
{
    // === Popups ===
    public static Action<string, string> ShowPopup;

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

    // === UI state ===
    public static Action<bool> UIBlockingInput;

    // === Notifications ===
    public static Action<string> ShowToast;
}