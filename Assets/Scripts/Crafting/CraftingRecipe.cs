using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Scriptable Objects/Recipe",  order = 1)]
public class CraftingRecipe : ScriptableObject
{
    public List<ItemStack> ingredients;
    public List<ItemStack> craftedResult;
    public string purpose;
    public bool onlyOne;
    public bool progression;
}

[Serializable]
public struct ItemStack
{
    public ItemData item;
    [Min(1)] public int amount;
    [Tooltip("Optional substitute for an ingredient.")]
    public ItemData alternative;
}
