using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(InventorySystem))]
public class CraftingSystem : MonoBehaviour
{
    [Header("Available Recipes")]
    [SerializeField] private CraftingRecipe[] recipes;

    private InventorySystem inventory;

    private void Awake()
    {
        inventory = GetComponent<InventorySystem>();
    }

    public CraftingRecipe[] GetRecipes()
    {
        return recipes;
    }

    private bool ValidateRecipe(CraftingRecipe recipe)
    {
        if (recipe == null || recipe.resultItem == null)
            return false;

        if (string.IsNullOrWhiteSpace(recipe.resultItem.itemName))
            return false;

        if (recipe.resultQuantity <= 0)
            return false;

        if (recipe.ingredients == null ||
            recipe.ingredients.Length == 0)
            return false;

        foreach (CraftingIngredient ingredient in recipe.ingredients)
        {
            if (ingredient == null || ingredient.item == null)
                return false;

            if (string.IsNullOrWhiteSpace(ingredient.item.itemName))
                return false;

            if (ingredient.quantity <= 0)
                return false;
        }

        return true;
    }

    private Dictionary<string, long> GetRequiredResources(
        CraftingRecipe recipe)
    {
        Dictionary<string, long> required =
            new Dictionary<string, long>();

        foreach (CraftingIngredient ingredient in recipe.ingredients)
        {
            string itemName = ingredient.item.itemName;

            if (required.ContainsKey(itemName))
            {
                required[itemName] += ingredient.quantity;
            }
            else
            {
                required.Add(itemName, ingredient.quantity);
            }
        }

        return required;
    }

    public bool CanCraft(CraftingRecipe recipe)
    {
        if (inventory == null || !ValidateRecipe(recipe))
            return false;

        if (recipes == null ||
            System.Array.IndexOf(recipes, recipe) < 0)
            return false;

        Dictionary<string, long> required =
            GetRequiredResources(recipe);

        foreach (var ingredient in required)
        {
            if (inventory.CountItem(ingredient.Key) < ingredient.Value)
                return false;
        }

        string resultName = recipe.resultItem.itemName;

        long finalQuantity = inventory.CountItem(resultName);

        if (required.TryGetValue(resultName, out long spent))
        {
            finalQuantity -= spent;
        }

        finalQuantity += recipe.resultQuantity;

        if (finalQuantity > int.MaxValue)
            return false;

        return true;
    }

    public bool TryCraft(CraftingRecipe recipe)
    {
        if (!CanCraft(recipe))
            return false;

        Dictionary<string, long> required =
            GetRequiredResources(recipe);

        List<KeyValuePair<string, int>> spentResources =
            new List<KeyValuePair<string, int>>();

        foreach (var ingredient in required)
        {
            int quantity = (int)ingredient.Value;

            if (!inventory.TrySpend(ingredient.Key, quantity))
            {
                RestoreResources(spentResources);
                return false;
            }

            spentResources.Add(
                new KeyValuePair<string, int>(
                    ingredient.Key,
                    quantity
                )
            );
        }

        bool added = inventory.AddItem(
            recipe.resultItem.itemName,
            recipe.resultQuantity
        );

        if (!added)
        {
            RestoreResources(spentResources);
            return false;
        }

        return true;
    }

    private void RestoreResources(
        List<KeyValuePair<string, int>> spentResources)
    {
        foreach (var resource in spentResources)
        {
            inventory.AddItem(resource.Key, resource.Value);
        }
    }
}

