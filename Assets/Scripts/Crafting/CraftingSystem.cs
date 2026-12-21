// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using System.Collections.Generic;
using UnityEngine;

// Holds every recipe and does the actual crafting.
// Also answers "what equipment does the player have?" for other scripts:
//   PlayerCombat  -> GetMeleeDamage()
//   PlayerController -> CanMine() / GetMiningBlockReason()
//   EnemyBullet   -> DamageTakenMultiplier
[RequireComponent(typeof(InventorySystem))]
public class CraftingSystem : MonoBehaviour
{
    [Header("Sword damage (unarmed uses PlayerCombat.attackDamage)")]
    [SerializeField] private float scrapSwordDamage = 35f;
    [SerializeField] private float iceSwordDamage = 50f;
    [SerializeField] private float desertSwordDamage = 70f;

    [Header("Armour: fraction of damage still taken")]
    [SerializeField, Range(0f, 1f)] private float basicArmourMultiplier = 0.8f;
    [SerializeField, Range(0f, 1f)] private float winterArmourMultiplier = 0.65f;
    [SerializeField, Range(0f, 1f)] private float desertArmourMultiplier = 0.5f;

    [Header("Mining")]
    [Tooltip("Turn off to let crystal shards be collected without a pickaxe (useful for testing).")]
    [SerializeField] private bool requirePickaxeToMine = true;

    [Header("Recipes (Section 10 of the design doc)")]
    [SerializeField] private List<CraftingRecipeOld> recipes = DefaultRecipes();

    private InventorySystem inventory;

    public IReadOnlyList<CraftingRecipeOld> Recipes => recipes;

    // Fired after a successful craft with the crafted item's name
    // (EquipmentVisuals uses it to put new gear in the player's hand).
    public event System.Action<string> Crafted;

    private EquipmentVisuals visuals;

    public bool HasItem(string item) => inventory.CountItem(item) > 0;

    private void Awake()
    {
        inventory = GetComponent<InventorySystem>();
        if (!recipes.Exists(recipe => recipe.output == ItemNames.Torch))
            recipes.Add(TorchRecipe());
        visuals = GetComponent<EquipmentVisuals>();
    }

    // Lets other scripts reach the crafting system without wiring references.
    public static CraftingSystem For(Component anything)
    {
        return anything ? anything.GetComponentInParent<CraftingSystem>() : null;
    }

    // ---------------------------------------------------------------- crafting

    public int CountWithAlternative(Ingredient ingredient)
    {
        int count = inventory.CountItem(ingredient.item);
        if (!string.IsNullOrEmpty(ingredient.alternative))
            count += inventory.CountItem(ingredient.alternative);
        return count;
    }

    // Returns null if the recipe can be crafted, otherwise the reason it can't.
    public string GetCraftBlockReason(CraftingRecipeOld recipeOld)
    {
        if (recipeOld == null || inventory == null)
            return "Crafting unavailable";

        if (recipeOld.onlyOne && inventory.CountItem(recipeOld.output) > 0)
            return "Already owned";

        foreach (var ingredient in recipeOld.ingredients)
        {
            if (CountWithAlternative(ingredient) < ingredient.amount)
                return "Missing " + ingredient.item;
        }
        return null;
    }

    public bool CanCraft(CraftingRecipeOld recipeOld)
    {
        return GetCraftBlockReason(recipeOld) == null;
    }

    // Spends the ingredients and adds the result. Returns a message for the UI.
    public bool TryCraft(CraftingRecipeOld recipeOld, out string message)
    {
        message = GetCraftBlockReason(recipeOld);
        if (message != null)
            return false;

        // Spend ingredients, remembering what was taken so we can refund.
        var spent = new List<(string item, int amount)>();
        foreach (var ingredient in recipeOld.ingredients)
        {
            int stillNeeded = ingredient.amount;
            int fromMain = Mathf.Min(stillNeeded, inventory.CountItem(ingredient.item));
            if (fromMain > 0 && inventory.TrySpend(ingredient.item, fromMain))
            {
                spent.Add((ingredient.item, fromMain));
                stillNeeded -= fromMain;
            }

            if (stillNeeded > 0 && !string.IsNullOrEmpty(ingredient.alternative) &&
                inventory.TrySpend(ingredient.alternative, stillNeeded))
            {
                spent.Add((ingredient.alternative, stillNeeded));
                stillNeeded = 0;
            }

            if (stillNeeded > 0)
            {
                Refund(spent);
                message = "Missing " + ingredient.item;
                return false;
            }
        }

        if (!inventory.AddItem(recipeOld.output, recipeOld.outputAmount))
        {
            Refund(spent);
            message = "Inventory full";
            return false;
        }

        message = recipeOld.outputAmount > 1
            ? $"Crafted {recipeOld.outputAmount} x {recipeOld.output}"
            : "Crafted " + recipeOld.output;
        Crafted?.Invoke(recipeOld.output);
        return true;
    }

    private void Refund(List<(string item, int amount)> spent)
    {
        foreach (var (item, amount) in spent)
            inventory.AddItem(item, amount);
    }

    // --------------------------------------------------------------- equipment

    public string CurrentSword
    {
        get
        {
            if (inventory.CountItem(ItemNames.DesertSword) > 0) return ItemNames.DesertSword;
            if (inventory.CountItem(ItemNames.IceSword) > 0) return ItemNames.IceSword;
            if (inventory.CountItem(ItemNames.ScrapSword) > 0) return ItemNames.ScrapSword;
            return null;
        }
    }

    // Best sword the player owns, or the unarmed damage if they have none
    // (or are holding something else, like the pickaxe).
    public float GetMeleeDamage(float unarmedDamage)
    {
        if (!visuals)
            visuals = GetComponent<EquipmentVisuals>();
        if (visuals && visuals.Held != EquipmentVisuals.HeldItem.Sword)
            return unarmedDamage;

        switch (CurrentSword)
        {
            case ItemNames.DesertSword: return desertSwordDamage;
            case ItemNames.IceSword: return iceSwordDamage;
            case ItemNames.ScrapSword: return scrapSwordDamage;
            default: return unarmedDamage;
        }
    }

    // 0 = no pickaxe, 1 = Scrap, 2 = Reinforced, 3 = Hardened.
    public int PickaxeTier
    {
        get
        {
            if (inventory.CountItem(ItemNames.HardenedPickaxe) > 0) return 3;
            if (inventory.CountItem(ItemNames.ReinforcedPickaxe) > 0) return 2;
            if (inventory.CountItem(ItemNames.ScrapPickaxe) > 0) return 1;
            return 0;
        }
    }

    public static string PickaxeName(int tier)
    {
        switch (tier)
        {
            case 1: return ItemNames.ScrapPickaxe;
            case 2: return ItemNames.ReinforcedPickaxe;
            case 3: return ItemNames.HardenedPickaxe;
            default: return "None";
        }
    }

    // Which pickaxe tier an item needs before it can be collected (0 = none).
    public static int RequiredPickaxeTier(string item)
    {
        switch (item)
        {
            case ItemNames.SnowShard: return 1;
            case ItemNames.DesertShard: return 2;
            case ItemNames.VolcanoShard: return 3;
            default: return 0;
        }
    }

    public bool CanMine(string item)
    {
        return !requirePickaxeToMine || PickaxeTier >= RequiredPickaxeTier(item);
    }

    // Null if the item can be collected, otherwise the prompt to show instead.
    public string GetMiningBlockReason(string item)
    {
        if (CanMine(item))
            return null;
        return "Need a " + PickaxeName(RequiredPickaxeTier(item)) + " to mine this";
    }

    public string CurrentArmour
    {
        get
        {
            if (inventory.CountItem(ItemNames.DesertArmour) > 0) return ItemNames.DesertArmour;
            if (inventory.CountItem(ItemNames.WinterArmour) > 0) return ItemNames.WinterArmour;
            if (inventory.CountItem(ItemNames.BasicArmour) > 0) return ItemNames.BasicArmour;
            return null;
        }
    }

    // Multiply incoming damage by this (1 = no armour).
    public float DamageTakenMultiplier
    {
        get
        {
            switch (CurrentArmour)
            {
                case ItemNames.DesertArmour: return desertArmourMultiplier;
                case ItemNames.WinterArmour: return winterArmourMultiplier;
                case ItemNames.BasicArmour: return basicArmourMultiplier;
                default: return 1f;
            }
        }
    }

    // For whoever builds the Snow cold / Desert heat hazards.
    public bool HasColdProtection =>
        CurrentArmour == ItemNames.WinterArmour || CurrentArmour == ItemNames.DesertArmour;

    public bool HasHeatProtection => CurrentArmour == ItemNames.DesertArmour;

    // ------------------------------------------------------------ recipe table

    private static CraftingRecipeOld TorchRecipe() =>
        new CraftingRecipeOld(ItemNames.Torch, 1, "Handheld light (Q to equip)", true,
            new Ingredient(ItemNames.Wood, 1), new Ingredient(ItemNames.MetalScraps, 1));

    private static List<CraftingRecipeOld> DefaultRecipes()
    {
        // Short helper so the table below reads like the design doc.
        Ingredient I(string item, int amount, string alternative = null) =>
            new Ingredient(item, amount, alternative);

        return new List<CraftingRecipeOld>
        {
            TorchRecipe(),
            new CraftingRecipeOld(ItemNames.ScrapSword, 1, "Basic melee weapon", true,
                I(ItemNames.MetalScraps, 2), I(ItemNames.Wood, 1)),

            new CraftingRecipeOld(ItemNames.ScrapPickaxe, 1, "Mine Snow Crystal Shards", true,
                I(ItemNames.MetalScraps, 2), I(ItemNames.Stone, 2), I(ItemNames.Wood, 1)),

            new CraftingRecipeOld(ItemNames.BasicArmour, 1, "Basic damage protection", true,
                I(ItemNames.Wool, 3), I(ItemNames.MetalScraps, 1)),

            new CraftingRecipeOld(ItemNames.Bow, 1, "Ranged weapon", true,
                I(ItemNames.Wood, 2), I(ItemNames.Wool, 1), I(ItemNames.RustedPowerCore, 1)),

            new CraftingRecipeOld(ItemNames.Arrow, 10, "Bow ammunition", false,
                I(ItemNames.Wood, 1), I(ItemNames.Stone, 1)),

            new CraftingRecipeOld(ItemNames.IceSword, 1, "Stronger melee weapon", true,
                I(ItemNames.ScrapSword, 1), I(ItemNames.IceCrystal, 2),
                I(ItemNames.FrozenPowerCore, 1, ItemNames.PowerCore)),

            new CraftingRecipeOld(ItemNames.ReinforcedPickaxe, 1, "Mine Desert Crystal Shards", true,
                I(ItemNames.ScrapPickaxe, 1), I(ItemNames.IceCrystal, 2), I(ItemNames.MechanicalGear, 1)),

            new CraftingRecipeOld(ItemNames.WinterArmour, 1, "Damage and cold protection", true,
                I(ItemNames.BasicArmour, 1), I(ItemNames.PolarBearHide, 2),
                I(ItemNames.FrozenPowerCore, 1, ItemNames.PowerCore)),

            new CraftingRecipeOld(ItemNames.DesertSword, 1, "Strongest melee weapon", true,
                I(ItemNames.IceSword, 1), I(ItemNames.DesertOre, 2),
                I(ItemNames.DesertPowerCore, 1, ItemNames.PowerCore)),

            new CraftingRecipeOld(ItemNames.HardenedPickaxe, 1, "Mine Volcano Crystal Shards", true,
                I(ItemNames.ReinforcedPickaxe, 1), I(ItemNames.DesertOre, 2), I(ItemNames.MechanicalGear, 1)),

            new CraftingRecipeOld(ItemNames.DesertArmour, 1, "Damage and heat protection", true,
                I(ItemNames.WinterArmour, 1), I(ItemNames.CamelHide, 2),
                I(ItemNames.DesertPowerCore, 1, ItemNames.PowerCore)),

            new CraftingRecipeOld(ItemNames.Medkit, 1, "Restore 100% health", false,
                I(ItemNames.MedicalSupplies, 3)),

            new CraftingRecipeOld(ItemNames.SnowGem, 1, "Unlock Snow Portal", false,
                I(ItemNames.SnowShard, 3)),

            new CraftingRecipeOld(ItemNames.DesertGem, 1, "Unlock Desert Portal", false,
                I(ItemNames.DesertShard, 3)),

            new CraftingRecipeOld(ItemNames.VolcanoGem, 1, "Unlock Volcano Portal", false,
                I(ItemNames.VolcanoShard, 3)),
        };
    }

    // --------------------------------------------------------------- auto-setup

    // Adds crafting to the player automatically, so nobody has to edit the
    // shared MainWorld scene (which causes merge conflicts). If you'd rather
    // add CraftingSystem + CraftingMenu to the Player by hand, this does nothing.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AddToPlayer()
    {
        foreach (var inv in FindObjectsByType<InventorySystem>(FindObjectsSortMode.None))
        {
            if (!inv.GetComponent<CraftingSystem>())
                inv.gameObject.AddComponent<CraftingSystem>();
            if (!inv.GetComponent<CraftingMenu>())
                inv.gameObject.AddComponent<CraftingMenu>();
            if (!inv.GetComponent<EquipmentVisuals>())
                inv.gameObject.AddComponent<EquipmentVisuals>();
            if (!inv.GetComponent<BowShooter>())
                inv.gameObject.AddComponent<BowShooter>();
        }
    }
}
