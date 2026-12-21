using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Scriptable Objects/Recipe",  order = 1)]
public class CraftingRecipe : ScriptableObject
{
    public List<ItemStack> ingredients;
    public List<ItemStack> craftedResult;
}

[Serializable]
public struct ItemStack
{
    public ItemData item;
    [Min(1)] public int amount;
}
