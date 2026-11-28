using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { 
        get; 
        private set; 
    }

    [Header("References")]
    [SerializeField] private ItemDatabase itemDatabase;

    [Header("Starting State")]
    [SerializeField] private List<string> startingItems = new();

    private readonly Dictionary<string, int> _items = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (GetComponents<MonoBehaviour>().Length > 1)
                Destroy(this);
            else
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
        if (string.IsNullOrEmpty(itemId)) return;

        if (_items.ContainsKey(itemId)) _items[itemId] += amount;
        else _items[itemId] = amount;

        GameEvents.InventoryChanged?.Invoke();
    }

    public bool Has(string itemId, int amount = 1)
        => _items.TryGetValue(itemId, out var count) && count >= amount;

    public bool Remove(string itemId, int amount = 1)
    {
        if (!Has(itemId, amount)) return false;
        _items[itemId] -= amount;
        if (_items[itemId] <= 0) _items.Remove(itemId);
        GameEvents.InventoryChanged?.Invoke();
        return true;
    }

    public List<InventoryItem> GetItems()
    {
        var list = new List<InventoryItem>(_items.Count);
        foreach (var kvp in _items)
            list.Add(new InventoryItem(kvp.Key, kvp.Value, itemDatabase));
        return list;
    }

    // listing item
    public List<InventoryItem> GetItemsByCategory(ItemCategory category)
        => GetItems().Where(i => i.category == category).ToList();

    public IReadOnlyDictionary<string, int> GetAllRaw() => _items;
}
