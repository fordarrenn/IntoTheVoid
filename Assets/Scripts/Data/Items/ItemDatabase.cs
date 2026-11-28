using System.Collections.Generic;
using UnityEngine;

// Database for items, reuse this if you can
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Game/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public string itemId = "RustyKey";
        public string displayName = "Rusty Key";
        [TextArea] public string description = "An old brass key.";
        public ItemCategory category = ItemCategory.Key;
        public Sprite icon;
        public AudioClip pickupClip;
        public bool isElevatorKeyItem;
    }

    [SerializeField] private List<Entry> entries = new();

    private Dictionary<string, Entry> _lookup;

    void OnEnable()
    {
        _lookup = new Dictionary<string, Entry>();
        foreach (var e in entries)
            if (!string.IsNullOrEmpty(e.itemId))
                _lookup[e.itemId] = e;
    }

    public Entry Get(string itemId)
    {
        if (_lookup == null) OnEnable();
        return _lookup.TryGetValue(itemId, out var e) ? e : null;
    }

    public IEnumerable<Entry> All => entries;
}