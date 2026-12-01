
using System;
using UnityEngine;

[RequireComponent(typeof(InventorySystem))]
public class HotbarSystem : MonoBehaviour
{
    public const int SlotCount = 10;

    private readonly string[] slots = new string[SlotCount];

    private InventorySystem inventory;

    public int SelectedSlot { get; private set; } = 0;

    public event Action OnHotbarChanged;

    private void Awake()
    {
        inventory = GetComponent<InventorySystem>();
    }

    private void OnEnable()
    {
        inventory.OnInventoryChanged += SynchroniseHotbar;
        SynchroniseHotbar();
    }

    private void OnDisable()
    {
        inventory.OnInventoryChanged -= SynchroniseHotbar;
    }

    // Keep hotbar contents synchronised with inventory.
    private void SynchroniseHotbar()
    {
        // Clear slots containing depleted items.
        for (int i = 0; i < SlotCount; i++)
        {
            if (!string.IsNullOrEmpty(slots[i]) &&
                inventory.CountItem(slots[i]) == 0)
            {
                slots[i] = null;
            }
        }

        // Assign unrepresented items to available slots.
        for (int i = 0; i < inventory.GetSlotCount(); i++)
        {
            string item = inventory.GetItemName(i);

            if (string.IsNullOrEmpty(item))
                continue;

            if (FindItemSlot(item) != -1)
                continue;

            int emptySlot = FindEmptySlot();

            if (emptySlot == -1)
                break;

            slots[emptySlot] = item;
        }

        OnHotbarChanged?.Invoke();
    }

    // Find the slot containing a particular item.
    public int FindItemSlot(string item)
    {
        if (string.IsNullOrEmpty(item))
            return -1;

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] == item)
                return i;
        }

        return -1;
    }

    // Find the first available slot.
    private int FindEmptySlot()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (string.IsNullOrEmpty(slots[i]))
                return i;
        }

        return -1;
    }

    // Return the item assigned to a slot.
    public string GetItemName(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            return null;

        return slots[slot];
    }

    // Retrieve the quantity from the main inventory.
    public int GetItemCount(int slot)
    {
        return inventory.CountItem(GetItemName(slot));
    }

    // Retrieve the item's definition.
    public ItemData GetItemData(int slot)
    {
        return inventory.GetItemData(GetItemName(slot));
    }

    // Select a hotbar slot.
    public void SelectSlot(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            return;

        SelectedSlot = slot;

        OnHotbarChanged?.Invoke();
    }

    // Select and attempt to consume an item.
    public void ActivateSlot(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            return;

        SelectSlot(slot);

        string item = slots[slot];

        if (string.IsNullOrEmpty(item))
            return;

        inventory.UseItem(item);
    }
}
