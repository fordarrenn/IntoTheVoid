using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    [Header("References")]
    [SerializeField] private ItemDatabase itemDatabase;

    [Header("Starting State")]
    [SerializeField] private List<string> startingItems = new();

    private readonly Dictionary<string, int> _items = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (var id in startingItems)
            if (!string.IsNullOrEmpty(id))
                _items[id] = 1;
    }

    public void Add(string itemId, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemId) || amount <= 0) return;

        if (_items.ContainsKey(itemId)) _items[itemId] += amount;
        else _items[itemId] = amount;

        GameEvents.InventoryChanged?.Invoke();
    }

    public bool Has(string itemId, int amount = 1)
        => _items.TryGetValue(itemId, out var count) && count >= amount;

    public bool Remove(string itemId, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemId) || amount <= 0) return false;
        if (!_items.TryGetValue(itemId, out var have)) return false;

        // Clamp so Remove(id, int.MaxValue) correctly wipes the stack
        int take = Mathf.Min(amount, have);
        int remaining = have - take;
        if (remaining <= 0) _items.Remove(itemId);
        else _items[itemId] = remaining;

        GameEvents.InventoryChanged?.Invoke();
        return true;
    }

    /// <summary>Wipes all items. Used by SaveManager when restoring a save.</summary>
    public void Clear()
    {
        if (_items.Count == 0) return;
        _items.Clear();
        GameEvents.InventoryChanged?.Invoke();
    }

    public int Get(string itemId)
        => _items.TryGetValue(itemId, out var n) ? n : 0;

    public List<InventoryItem> GetItems()
    {
        var list = new List<InventoryItem>(_items.Count);
        foreach (var kvp in _items)
            list.Add(new InventoryItem(kvp.Key, kvp.Value, itemDatabase));
        return list;
    }

    public List<InventoryItem> GetItemsByCategory(ItemCategory category)
        => GetItems().Where(i => i.category == category).ToList();

    public IReadOnlyDictionary<string, int> GetAllRaw() => _items;
}