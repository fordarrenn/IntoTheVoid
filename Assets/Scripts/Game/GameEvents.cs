using System;

// making central events hub
public static class GameEvents
{
    // === Popups / Notifications ===
    /// <summary>(title, body) — Show a popup to the player.</summary>
    public static Action<string, string> ShowPopup;

    // === Inventory ===
    /// <summary>Fired whenever an item is added or removed.</summary>
    public static Action InventoryChanged;

    // === Saving ===
    /// <summary>Fired when the game should save (coin pickup, checkpoint, etc.).</summary>
    public static Action SaveRequested;

    // === Interaction prompts ===
    /// <summary>Fired when an interactable is in view — passes the prompt string.</summary>
    public static Action<string> InteractPromptShown;

    /// <summary>Fired when nothing is interactable in view.</summary>
    public static Action InteractPromptHidden;
}