using System.Collections.Generic;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [Header("Inventory Reference")]
    [SerializeField] private InventorySystem inventory;

    [Header("UI References")]
    [SerializeField] private Transform content;
    [SerializeField] private InventoryItemUI itemPrefab;

    private readonly Dictionary<string, InventoryItemUI> entries =
        new Dictionary<string, InventoryItemUI>();

    private void OnEnable()
    {
        if (inventory == null || content == null || itemPrefab == null)
        {
            Debug.LogError("Inventory UI references are missing.", this);
            return;
        }

        inventory.OnInventoryChanged += RefreshInventory;

        RefreshInventory();
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshInventory;
        }
    }

    public void RefreshInventory()
    {
        HashSet<string> currentItems = new HashSet<string>();

        for (int i = 0; i < inventory.GetSlotCount(); i++)
        {
            string itemName = inventory.GetItemName(i);
            int quantity = inventory.GetItemCount(i);

            if (string.IsNullOrEmpty(itemName) || quantity <= 0)
                continue;

            currentItems.Add(itemName);

            if (entries.TryGetValue(itemName, out InventoryItemUI entry))
            {
                entry.UpdateQuantity(quantity);
            }
            else
            {
                InventoryItemUI newEntry =
                    Instantiate(itemPrefab, content);

                newEntry.Setup(
                    itemName,
                    quantity,
                    inventory.GetItemData(itemName)
                );

                entries.Add(itemName, newEntry);
            }
        }

        List<string> itemsToRemove = new List<string>();

        foreach (var entry in entries)
        {
            if (!currentItems.Contains(entry.Key))
            {
                entry.Value.gameObject.SetActive(false);
                Destroy(entry.Value.gameObject);

                itemsToRemove.Add(entry.Key);
            }
        }

        foreach (string itemName in itemsToRemove)
        {
            entries.Remove(itemName);
        }
    }
}

