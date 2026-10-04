using UnityEngine;

[System.Serializable]
public class InventoryItem
{
    public string itemId;
    public string displayName;
    public string description;
    public ItemCategory category;
    public Sprite icon;
    public int amount;

    public InventoryItem(string id, int count, ItemDatabase database)
    {
        itemId = id;
        amount = count;

        var def = database != null ? database.Get(id) : null;
        if (def != null)
        {
            displayName = def.displayName;
            description = def.description;
            category = def.category;
            icon = def.icon;
        }
        else
        {
            // Fallback when no database entry exists
            displayName = id;
            description = "";
            category = ItemCategory.Miscellaneous;
        }
    }
}