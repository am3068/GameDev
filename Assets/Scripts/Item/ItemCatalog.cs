using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Game Items", menuName = "Scriptable Objects/Item Catalog")]
public sealed class ItemCatalog : ScriptableObject
{
    [SerializeField] private ItemData[] items;
    [SerializeField] private CraftingRecipe[] recipes;
    [SerializeField] private ItemData wood;
    [SerializeField] private ItemData medicalSupplies;
    [SerializeField] private ItemData medkit;

    public ItemData Wood => wood;
    public ItemData MedicalSupplies => medicalSupplies;
    public ItemData Medkit => medkit;

    private Dictionary<string, ItemData> itemsById;
    private static ItemCatalog current;

    public static ItemCatalog Current
    {
        get
        {
            if (!current) current = Resources.Load<ItemCatalog>("Game Items");
            return current;
        }
    }

    public IReadOnlyList<ItemData> Items => items ?? Array.Empty<ItemData>();
    public IReadOnlyList<CraftingRecipe> Recipes => recipes ?? Array.Empty<CraftingRecipe>();

    public ItemData FindItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        if (itemsById == null)
        {
            itemsById = new Dictionary<string, ItemData>(StringComparer.Ordinal);
            foreach (var item in items ?? Array.Empty<ItemData>())
                if (item && !string.IsNullOrEmpty(item.itemId))
                    itemsById.Add(item.itemId, item);
        }

        return itemsById.TryGetValue(itemId, out var definition) ? definition : null;
    }

    public EquipmentItemData FindEquipment(EquipmentItemData.Kind kind, int tier)
    {
        foreach (var item in items ?? Array.Empty<ItemData>())
            if (item is EquipmentItemData equipment && equipment.equipmentKind == kind && equipment.tier == tier)
                return equipment;
        return null;
    }

    private void OnValidate() => itemsById = null;
}
