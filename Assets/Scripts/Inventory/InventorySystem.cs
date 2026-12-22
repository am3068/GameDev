using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    private const int InventorySize = 15;
    private InventoryItem[] inventory = new InventoryItem[InventorySize];
    private PlayerSurvival survival;

    public event System.Action onInventoryAdd;
    public event System.Action onInventoryRemove;

    private void Awake()
    {
        survival = GetComponent<PlayerSurvival>();
    }

    public InventoryItem[] GetInventory()
    {
        return inventory;
    }

    /// <summary>
    /// Checks whether all the slots are occupied.
    /// </summary>
    /// <returns>Returns true if all slots are occupied.</returns>
    public bool IsInventoryFull() => FindNextEmptySlot() < 0;

    /// <summary>
    /// Check if a slot number has an item entry.
    /// </summary>
    /// <param name="slot">Slot number to check for</param>
    /// <returns>Returns true if the slot is empty.</returns>
    public bool IsSlotEmpty(int slot) => inventory[slot] == null;

    /// <summary>
    /// Check whether the item is in the inventory.
    /// </summary>
    /// <param name="itemToCheck">The item to test for</param>
    /// <returns>Returns true if the item is in inventory.</returns>
    public bool ContainsItem(ItemData itemToCheck) => FindSlot(itemToCheck) >= 0;

    /// <summary>
    /// Check whether a specific item can be added.
    /// </summary>
    /// <param name="itemToCheck">The item to test for</param>
    /// <returns>Returns true if the item can be added.</returns>
    public bool CanAddItem(ItemData itemToCheck) => CanAddItem(itemToCheck, 1);

    private bool CanAddItem(ItemData item, int amount)
    {
        if (!item || amount <= 0) return false;
        int slot = FindSlot(item);
        int count = slot >= 0 ? inventory[slot].itemCount : 0;
        return amount <= item.maxStackSize - count && (slot >= 0 || !IsInventoryFull());
    }

    private int FindSlot(ItemData item)
    {
        if (!item) return -1;
        for (int i = 0; i < inventory.Length; i++)
            if (!IsSlotEmpty(i) && inventory[i].itemData == item) return i;
        return -1;
    }

    /// <summary>
    /// Finds the next empty slot in the inventory.
    /// </summary>
    /// <returns>The index of the empty slot. -1 if inventory is full.</returns>
    private int FindNextEmptySlot()
    {
        for (int i = 0; i < inventory.Length; i++)
            if (IsSlotEmpty(i)) return i;
        return -1;
    }

    /// <summary>
    /// Add an item to the inventory.
    /// Adds to a stack if the item is already in inventory,
    /// otherwise creates a new entry.
    /// </summary>
    /// <param name="itemToAdd">The item to add</param>
    public void AddToInventory(ItemData itemToAdd) => AddItem(itemToAdd, 1);

    public bool AddItem(ItemData item, int amount)
    {
        if (!CanAddItem(item, amount)) return false;
        SetCount(item, CountItem(item) + amount);
        onInventoryAdd?.Invoke();
        return true;
    }

    /// <summary>
    /// Removes the requested quantity, freeing the slot when its last item is removed.
    /// </summary>
    public bool RemoveFromInventory(ItemData item, int amount)
    {
        int count = CountItem(item);
        if (amount <= 0 || amount > count) return false;
        SetCount(item, count - amount);
        onInventoryRemove?.Invoke();
        return true;
    }

    private void SetCount(ItemData item, int count)
    {
        int slot = FindSlot(item);
        if (count == 0)
        {
            if (slot >= 0) inventory[slot] = null;
        }
        else if (slot >= 0)
        {
            inventory[slot].itemCount = count;
        }
        else
        {
            inventory[FindNextEmptySlot()] = new InventoryItem { itemData = item, itemCount = count };
        }
    }

    // Preflight the entire recipe so a full output stack never costs ingredients.
    public bool CanApplyChanges(IReadOnlyDictionary<ItemData, int> changes)
    {
        int occupied = 0;
        foreach (var slot in inventory)
            if (slot != null) occupied++;

        foreach (var change in changes)
        {
            if (!change.Key) return false;
            int before = CountItem(change.Key);
            long after = (long)before + change.Value;
            if (after < 0 || after > change.Key.maxStackSize) return false;
            if (before == 0 && after > 0) occupied++;
            else if (before > 0 && after == 0) occupied--;
        }

        return occupied <= inventory.Length;
    }

    public bool TryApplyChanges(IReadOnlyDictionary<ItemData, int> changes)
    {
        if (!CanApplyChanges(changes)) return false;
        bool removed = false;
        bool added = false;
        // Release emptied stacks before allocating space for crafted items.
        foreach (var change in changes)
            if (change.Value < 0)
            {
                SetCount(change.Key, CountItem(change.Key) + change.Value);
                removed = true;
            }
        foreach (var change in changes)
            if (change.Value > 0)
            {
                SetCount(change.Key, CountItem(change.Key) + change.Value);
                added = true;
            }
        if (removed) onInventoryRemove?.Invoke();
        if (added) onInventoryAdd?.Invoke();
        return true;
    }

    public int CountItem(ItemData item)
    {
        int slot = FindSlot(item);
        return slot >= 0 ? inventory[slot].itemCount : 0;
    }

    public static ItemData GetPickupItem(Collider target)
    {
        if (!target || !target.gameObject.activeInHierarchy) return null;
        if (target.TryGetComponent<MedicalPickup>(out var medicine)) return medicine.Item;
        if (target.TryGetComponent<CrystalShard>(out var shard)) return shard.Item;
        if (target.TryGetComponent<PortalGemPickup>(out var gem)) return gem.Item;

        var catalog = ItemCatalog.Current;
        if (!catalog) return null;
        switch (target.tag)
        {
            case "wood": return catalog.FindItem(ItemNames.Wood);
            case "food": return catalog.FindItem("Apple");
            case "ore": return catalog.FindItem("Ore");
            default: return null;
        }
    }

    public bool Collect(Collider target)
    {
        if (!AddItem(GetPickupItem(target), 1)) return false;
        target.gameObject.SetActive(false);
        return true;
    }

    public void ConsumeFood() => TryUse(ItemCatalog.Current ? ItemCatalog.Current.FindItem("Apple") : null);

    public bool TryUse(ItemData item)
    {
        if (!(item is SurvivalItemData consumable) || !consumable || !consumable.isUsable ||
            !survival || survival.IsDead) return false;

        bool heals = consumable.healthRestore > 0f && survival.CurrentHealth < survival.MaxHealth;
        bool feeds = consumable.hungerRestore > 0f && survival.CurrentHunger < survival.MaxHunger;
        if ((!heals && !feeds) || !RemoveFromInventory(item, 1)) return false;

        if (heals) survival.RestoreHealth(consumable.healthRestore);
        if (feeds) survival.RestoreHunger(consumable.hungerRestore);
        return true;
    }

    public void UseItemInSlot(int slot)
    {
        if (slot >= 0 && slot < inventory.Length && !IsSlotEmpty(slot))
            TryUse(inventory[slot].itemData);
    }

    public int GetSlotCount() => inventory.Length;
    public string GetItemName(int slot) => inventory[slot]?.itemData.itemName;
    public int GetItemCount(int slot) => inventory[slot]?.itemCount ?? 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool FillTestStacks(IReadOnlyCollection<ItemData> items)
    {
        var changes = new Dictionary<ItemData, int>();
        foreach (var item in items)
        {
            if (!item) continue;
            int missing = item.maxStackSize - CountItem(item);
            if (missing > 0) changes[item] = missing;
        }

        // Keep the regular slots available for gear while testing every resource at once.
        int testCapacity = InventorySize + items.Count;
        if (inventory.Length < testCapacity)
            System.Array.Resize(ref inventory, testCapacity);

        return TryApplyChanges(changes);
    }
#endif
}
