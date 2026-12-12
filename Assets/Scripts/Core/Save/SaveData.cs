using System;
using System.Collections.Generic;
using UnityEngine;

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
        public bool flagBool;
        public int flagInt;
        public string flagString;
    }

    // === General ===
    public string sceneName;
    public string areaId = "";
    public string saveTimestamp;
    public string slotName = "Slot1";

    // === Player ===
    public Vector3 playerPosition;
    public Vector3 playerRotation;

    // === Inventory ===
    public List<ItemEntry> inventory = new();

    // === World state ===
    public List<WorldObjectState> worldStates = new();
}