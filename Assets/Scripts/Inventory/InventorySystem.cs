using System;
using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    private List<string> itemNames = new List<string>();
    private List<int> itemCounts = new List<int>();
    private PlayerSurvival survival;
    
    public event Action onInventoryAdd;
    public event Action onInventoryRemove;

    private static int inventorySize = 15;
    private static int hotbarSize = 5;

    private InventoryItem[] inventory = new InventoryItem[inventorySize];
    // private InventoryUsableItem[] hotbar = new InventoryUsableItem[hotbarSize];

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
    /// <returns>Returns true if all slots are occupied</returns>
    public bool IsInventoryFull()
    {
        for (int i = 0; i < inventory.Length; i++)
        {
            if (IsSlotEmpty(i)) return false;
        }
        return true;
    }

    /// <summary>
    /// Check if a slot number has an item entry.
    /// </summary>
    /// <param name="slot">Slot number to check for</param>
    /// <returns>Returns true if the slot is empty</returns>
    public bool IsSlotEmpty(int slot)
    {
        return inventory[slot] == null;
    }

    /// <summary>
    ///  Check whether the item is in the inventory.
    /// </summary>
    /// <param name="itemToCheck">The item to test for</param>
    /// <returns>Returns true if the item is in inventory</returns>
    public bool ContainsItem(ItemData itemToCheck)
    {
        for (int i = 0; i < inventory.Length; i++)
        {
            // Skip empty slots
            if (IsSlotEmpty(i)) continue;

            if (inventory[i].itemData.Equals(itemToCheck))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Check whether a specific item can be added.
    /// </summary>
    /// <param name="itemToCheck">The item to test for</param>
    /// <returns>Returns true if the item can be added</returns>
    public bool CanAddItem(ItemData itemToCheck)
    {
        // Check if item exists in inventory and if there's space in the stack
        if (ContainsItem(itemToCheck))
        {
            InventoryItem inventoryItem = null;
            
            for (int i = 0; i < inventory.Length; i++)
            {
                // Skip empty slots
                if (inventory[i] == null) continue;

                if (inventory[i].itemData.Equals(itemToCheck))
                    inventoryItem = inventory[i];
            }
            
            if (inventoryItem!.itemCount < inventoryItem.itemData.maxStackSize)
                return false;
        }
        
        // Check if inventory has space to add a new item
        else if (IsInventoryFull()) return false;

        return true;
    }

    /// <summary>
    /// Finds the next empty slot in the inventory.
    /// </summary>
    /// <returns>The index of the empty slot. -1 if inventory is full.</returns>
    private int FindNextEmptySlot()
    {
        if (IsInventoryFull()) return -1;
        
        for (int i = 0; i < inventory.Length; i++)
        {
            if (IsSlotEmpty(i)) return i;
        }

        return -1; // Catch all
    }

    /// <summary>
    /// Add an item to the inventory.
    /// Adds to a stack if the item is already in inventory,
    /// otherwise creates a new entry.
    /// </summary>
    /// <param name="itemToAdd">The item to add</param>
    public void AddToInventory(ItemData itemToAdd)
    {
        if (!CanAddItem(itemToAdd)) return;

        // Add 1 to counter if item is in inventory
        if (ContainsItem(itemToAdd))
        {
            InventoryItem inventoryItem = null;

            for (int i = 0; i < inventory.Length; i++)
            {
                // Skip empty slots
                if (inventory[i] == null) continue;

                if (inventory[i].itemData.Equals(itemToAdd))
                    inventoryItem = inventory[i];
            }
            
            inventoryItem!.itemCount += 1;
        }

        // Add new entry to inventory.
        else
        {
            InventoryItem newItem = new InventoryItem
            {
                itemData = itemToAdd,
                itemCount = 1
            };

            int emptySlot = FindNextEmptySlot();
            inventory[emptySlot] = newItem;
        }
        
        onInventoryAdd?.Invoke();
    }

    public void RemoveFromInventory()
    {
        // TODO Implement
        throw new NotImplementedException("The method is not implemented.");

        onInventoryRemove?.Invoke();
    }

    public static string GetPickupName(Collider target)
    {
        if (!target || !target.gameObject.activeInHierarchy)
            return null;
        if (target.TryGetComponent<MedicalPickup>(out var medicine))
            return medicine.ItemName;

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

    public bool CanCollect(string item)
    {
        return item != null && (itemNames.Count < 10 || itemNames.Contains(item));
    }

    public void Collect(Collider target)
    {
        string item = GetPickupName(target);
        if (!CanCollect(item))
            return;

        int slot = itemNames.IndexOf(item);

        if (slot >= 0)
        {
            // item exists so increase its count.
            itemCounts[slot]++;
        }
        else
        {
            itemNames.Add(item);
            itemCounts.Add(1);
        }

        target.gameObject.SetActive(false);
    }

    public int CountItem(string item)
    {
        int slot = itemNames.IndexOf(item);
        return slot >= 0 ? itemCounts[slot] : 0;
    }

    // Crafting (AI-generated, owner: Shuayb, see README): adds crafted items.
    // Returns false if this would need an 11th slot.
    public bool AddItem(string item, int amount)
    {
        if (string.IsNullOrEmpty(item) || amount <= 0 || !CanCollect(item))
            return false;

        int slot = itemNames.IndexOf(item);
        if (slot >= 0)
        {
            itemCounts[slot] += amount;
        }
        else
        {
            itemNames.Add(item);
            itemCounts.Add(amount);
        }
        return true;
    }

    public bool TrySpend(string item, int amount)
    {
        int slot = itemNames.IndexOf(item);
        if (amount <= 0 || slot < 0 || itemCounts[slot] < amount)
            return false;

        itemCounts[slot] -= amount;
        if (itemCounts[slot] == 0)
        {
            itemNames.RemoveAt(slot);
            itemCounts.RemoveAt(slot);
        }
        return true;
    }

    //find food in the inventory regardless of what slot it is in
    public void ConsumeFood()
    {
        int slot = itemNames.IndexOf("Food");

        if (slot >= 0)
        {
            UseItemInSlot(slot);
        }
        else
        {
            Debug.Log("No food available.");
        }
    }

    public void UseItemInSlot(int slot)
    {
        if (survival == null || survival.IsDead)
            return;

        if (slot < 0 || slot >= itemNames.Count)
            return;

        string item = itemNames[slot];

        if (item == "Food")
        {
            if (survival.CurrentHunger >= survival.MaxHunger)
                return;

            survival.RestoreHunger(50f);
        }
        else if (item == "Plant")
        {
            if (survival.CurrentHealth >= survival.MaxHealth)
                return;

            survival.RestoreHealth(50f);
        }
        // Crafting (AI-generated, owner: Shuayb, see README): healing items.
        else if (item == "Medical Supplies")
        {
            if (survival.CurrentHealth >= survival.MaxHealth)
                return;

            survival.RestoreHealth(20f);
        }
        else if (item == "Medkit")
        {
            if (survival.CurrentHealth >= survival.MaxHealth)
                return;

            survival.RestoreHealth(survival.MaxHealth);
        }
        else
        {
            return;
        }

        TrySpend(item, 1);
    }

    public int GetSlotCount()
    {
        return itemNames.Count;
    }

    public string GetItemName(int slot)
    {
        return itemNames[slot];
    }

    public int GetItemCount(int slot)
    {
        return itemCounts[slot];
    }
}
