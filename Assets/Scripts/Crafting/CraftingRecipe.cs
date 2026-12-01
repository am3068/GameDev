using System;
using UnityEngine;

[Serializable]
public class CraftingIngredient
{
    public ItemData item;

    [Min(1)]
    public int quantity = 1;
}

[CreateAssetMenu(
    fileName = "NewRecipe",
    menuName = "Crafting/Recipe"
)]
public class CraftingRecipe : ScriptableObject
{
    [Header("Recipe Information")]
    public string recipeName;

    [Header("Crafting Result")]
    public ItemData resultItem;

    [Min(1)]
    public int resultQuantity = 1;

    [Header("Required Ingredients")]
    public CraftingIngredient[] ingredients;
}

