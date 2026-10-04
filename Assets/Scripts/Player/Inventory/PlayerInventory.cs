using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    // getter and setter
    public static PlayerInventory Instance { 
        get; 
        private set; 
    }

    [SerializeField] private List<string> startingItems = new();

    private readonly Dictionary<string, int> _items = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { 
            Destroy(gameObject); 
            return; 
        }
        Instance = this;

        foreach (var id in startingItems){
            if (!string.IsNullOrEmpty(id))
            {
                _items[id] = 1;
            }
        }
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

    public IReadOnlyDictionary<string, int> GetAll() => _items;
}