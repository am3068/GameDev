using System.Collections.Generic;
using UnityEngine;

public class CraftingUI : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private CraftingSystem craftingSystem;

    [Header("UI References")]
    [SerializeField] private Transform content;
    [SerializeField] private CraftingItemUI itemPrefab;

    private readonly List<CraftingItemUI> entries =
        new List<CraftingItemUI>();

    private bool entriesGenerated = false;

    private void OnEnable()
    {
        if (inventory == null ||
            craftingSystem == null ||
            content == null ||
            itemPrefab == null)
        {
            Debug.LogError(
                "Crafting UI references are missing.", this
            );

            return;
        }

        inventory.OnInventoryChanged += RefreshCrafting;

        if (!entriesGenerated)
        {
            GenerateCraftingEntries();
        }

        RefreshCrafting();
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshCrafting;
        }
    }

    private void GenerateCraftingEntries()
    {
        CraftingRecipe[] recipes = craftingSystem.GetRecipes();

        if (recipes == null)
            return;

        HashSet<CraftingRecipe> addedRecipes =
            new HashSet<CraftingRecipe>();

        foreach (CraftingRecipe recipe in recipes)
        {
            if (recipe == null || recipe.resultItem == null)
                continue;

            if (!addedRecipes.Add(recipe))
                continue;

            CraftingItemUI newEntry =
                Instantiate(itemPrefab, content);

            newEntry.Setup(
                recipe,
                craftingSystem,
                inventory
            );

            entries.Add(newEntry);
        }

        entriesGenerated = true;
    }

    public void RefreshCrafting()
    {
        foreach (CraftingItemUI entry in entries)
        {
            if (entry != null)
            {
                entry.RefreshAvailability();
            }
        }
    }
}
