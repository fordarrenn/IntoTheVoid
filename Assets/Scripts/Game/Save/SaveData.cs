using System;
using System.Collections.Generic;
using UnityEngine;

// TOP DATA TO SAVE
[Serializable]
public class SaveData
{
    [Serializable]
    public class ItemEntry
    {
        public string itemId;
        public int amount;
    }

    [Serializable]
    public class WorldObjectState
    {
        public string objectId;
        public bool flagBool; // status object
        public int flagInt; // status on progress
        public string flagString;  // something
    }

    // === General ===
    public string sceneName;
    public string saveTimestamp;
    public string slotName = "Slot1";

    // === Player ===
    public Vector3 playerPosition;
    public Vector3 playerRotation;

    // === Inventory & progress ===
    public List<ItemEntry> inventory = new();
    public List<string> collectedNotes = new();

    // === World state ===
    public List<WorldObjectState> worldStates = new();
}