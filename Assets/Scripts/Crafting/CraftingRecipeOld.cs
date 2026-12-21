// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using System;
using UnityEngine;

// One material in a recipe, e.g. "2 x Metal Scraps".
// 'alternative' lets another item stand in for this one
// (used so a Power Core can replace a Frozen or Desert Power Core).
[Serializable]
public class Ingredient
{
    public string item;
    [Min(1)] public int amount = 1;
    public string alternative;

    public Ingredient() { }

    public Ingredient(string item, int amount, string alternative = null)
    {
        this.item = item;
        this.amount = amount;
        this.alternative = alternative;
    }
}

// One row of the crafting table. Serializable so the whole list
// can be viewed and tweaked in the Inspector on the CraftingSystem.
[Serializable]
public class CraftingRecipeOld
{
    public string output;
    [Min(1)] public int outputAmount = 1;
    public string purpose;
    public Ingredient[] ingredients;

    // Equipment you only ever need one of (swords, pickaxes, armour...).
    public bool onlyOne;

    public CraftingRecipeOld() { }

    public CraftingRecipeOld(string output, int outputAmount, string purpose,
        bool onlyOne, params Ingredient[] ingredients)
    {
        this.output = output;
        this.outputAmount = outputAmount;
        this.purpose = purpose;
        this.onlyOne = onlyOne;
        this.ingredients = ingredients;
    }
}
