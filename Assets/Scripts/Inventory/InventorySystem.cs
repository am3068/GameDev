
using System;
using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    [Header("Item Definitions")]
    [SerializeField] private ItemData[] itemDefinitions;

    private readonly Dictionary<string, int> items =
        new Dictionary<string, int>();

    private readonly Dictionary<string, ItemData> itemDatabase =
        new Dictionary<string, ItemData>();

    private readonly List<string> itemOrder =
        new List<string>();

    private PlayerSurvival survival;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        survival = GetComponent<PlayerSurvival>();

        foreach (ItemData item in itemDefinitions)
        {
            if (item != null &&
                !string.IsNullOrWhiteSpace(item.itemName))
            {
                itemDatabase[item.itemName] = item;
            }
        }
    }

    // Identify resources and quest items.
    public static string GetPickupName(Collider target)
    {
        if (!target || !target.gameObject.activeInHierarchy)
            return null;

        if (target.TryGetComponent<CrystalShard>(out var shard))
            return shard.ItemName;

        if (target.TryGetComponent<PortalGemPickup>(out _))
            return PortalGemPickup.ForestGem;

        switch (target.tag)
        {
            case "wood": return "Wood";
            case "food": return "Food";
            case "plant": return "Plant";
            case "ore": return "Ore";
            default: return null;
        }
    }

    // Check whether an item can be collected.
    public bool CanCollect(string item)
    {
        return !string.IsNullOrWhiteSpace(item);
    }

    // Collect an item from the game world.
    public void Collect(Collider target)
    {
        string item = GetPickupName(target);

        if (!CanCollect(item))
            return;

        if (AddItem(item, 1))
            target.gameObject.SetActive(false);
    }

    // Add items to the inventory.
    public bool AddItem(string item, int amount = 1)
    {
        if (!CanCollect(item) || amount <= 0)
            return false;

        if (items.TryGetValue(item, out int count))
        {
            if (count > int.MaxValue - amount)
                return false;

            items[item] = count + amount;
        }
        else
        {
            items.Add(item, amount);
            itemOrder.Add(item);
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    // Return the quantity of an item.
    public int CountItem(string item)
    {
        if (string.IsNullOrWhiteSpace(item))
            return 0;

        return items.TryGetValue(item, out int count)
            ? count : 0;
    }

    // Check whether enough items are available.
    public bool HasItem(string item, int amount = 1)
    {
        return amount > 0 && CountItem(item) >= amount;
    }

    // Spend or remove items.
    public bool TrySpend(string item, int amount)
    {
        if (!HasItem(item, amount))
            return false;

        items[item] -= amount;

        if (items[item] == 0)
        {
            items.Remove(item);
            itemOrder.Remove(item);
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    // Retrieve an item's ScriptableObject definition.
    public ItemData GetItemData(string item)
    {
        if (string.IsNullOrWhiteSpace(item))
            return null;

        return itemDatabase.TryGetValue(item, out ItemData data)
            ? data : null;
    }

    // Consume an item using its name.
    public bool UseItem(string item)
    {
        if (survival == null || survival.IsDead)
            return false;

        if (!HasItem(item))
            return false;

        ItemData data = GetItemData(item);

        if (data == null ||
            data.itemType != ItemType.Consumable)
            return false;

        bool restoreHealth =
            data.healthRestore > 0 &&
            survival.CurrentHealth < survival.MaxHealth;

        bool restoreHunger =
            data.hungerRestore > 0 &&
            survival.CurrentHunger < survival.MaxHunger;

        if (!restoreHealth && !restoreHunger)
            return false;

        if (restoreHealth)
            survival.RestoreHealth(data.healthRestore);

        if (restoreHunger)
            survival.RestoreHunger(data.hungerRestore);

        return TrySpend(item, 1);
    }

    // Compatibility with the existing hotbar script.
    public void UseItemInSlot(int slot)
    {
        if (slot < 0 || slot >= itemOrder.Count)
            return;

        UseItem(itemOrder[slot]);
    }

    public int GetSlotCount()
    {
        return itemOrder.Count;
    }

    public string GetItemName(int slot)
    {
        if (slot < 0 || slot >= itemOrder.Count)
            return null;

        return itemOrder[slot];
    }

    public int GetItemCount(int slot)
    {
        return CountItem(GetItemName(slot));
    }
}
