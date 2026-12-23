// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using System;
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
    [Header("Mining")]
    [Tooltip("Turn off to let crystal shards be collected without a pickaxe (useful for testing).")]
    [SerializeField] private bool requirePickaxeToMine = true;

    private InventorySystem inventory;

    public IReadOnlyList<CraftingRecipe> Recipes =>
        ItemCatalog.Current ? ItemCatalog.Current.Recipes : System.Array.Empty<CraftingRecipe>();

    // Fired after a successful craft with the crafted item asset.
    // (EquipmentVisuals uses it to put new gear in the player's hand).
    public event Action<ItemData> Crafted;

    private EquipmentVisuals visuals;

    public bool HasItem(ItemData item) => inventory.ContainsItem(item);

    private void Awake()
    {
        inventory = GetComponent<InventorySystem>();
        visuals = GetComponent<EquipmentVisuals>();
    }

    // Lets other scripts reach the crafting system without wiring references.
    public static CraftingSystem For(Component anything)
    {
        return anything ? anything.GetComponentInParent<CraftingSystem>() : null;
    }

    // ---------------------------------------------------------------- crafting

    public int CountWithAlternative(ItemStack ingredient)
    {
        int count = inventory.CountItem(ingredient.item);
        if (ingredient.alternative != ingredient.item)
            count += inventory.CountItem(ingredient.alternative);
        return count;
    }

    public string GetCraftBlockReason(CraftingRecipe recipe) => PlanRecipe(recipe, out _);

    public bool CanCraft(CraftingRecipe recipe) => GetCraftBlockReason(recipe) == null;

    public bool TryCraft(CraftingRecipe recipe, out string message)
    {
        message = PlanRecipe(recipe, out var changes);
        if (message != null) return false;
        if (!inventory.TryApplyChanges(changes))
        {
            message = "Inventory full";
            return false;
        }

        var outputNames = new List<string>();
        foreach (var output in recipe.craftedResult)
        {
            string name = output.item.itemName;
            outputNames.Add(output.amount > 1 ? $"{output.amount} x {name}" : name);
            Crafted?.Invoke(output.item);
        }

        message = "Crafted " + string.Join(", ", outputNames);
        return true;
    }

    private string PlanRecipe(CraftingRecipe recipe, out Dictionary<ItemData, int> changes)
    {
        changes = null;
        if (!recipe || !inventory || recipe.ingredients == null ||
            recipe.craftedResult == null || recipe.craftedResult.Count == 0)
            return "Crafting unavailable";

        if (recipe.craftedResult.Exists(stack => !stack.item || stack.amount <= 0))
            return "Invalid recipe output";
        if (recipe.onlyOne && recipe.craftedResult.Exists(stack => inventory.ContainsItem(stack.item)))
            return "Already owned";

        changes = new Dictionary<ItemData, int>();
        foreach (var ingredient in recipe.ingredients)
        {
            if (!ingredient.item || ingredient.amount <= 0) return "Invalid recipe ingredient";

            // Reserve ingredients before planning outputs, including shared substitutes.
            int needed = ingredient.amount - Reserve(changes, ingredient.item, ingredient.amount);
            if (needed > 0 && ingredient.alternative && ingredient.alternative != ingredient.item)
                needed -= Reserve(changes, ingredient.alternative, needed);
            if (needed > 0) return "Missing " + ingredient.item.itemName;
        }

        foreach (var output in recipe.craftedResult)
        {
            changes.TryGetValue(output.item, out int planned);
            changes[output.item] = planned + output.amount;
        }

        return inventory.CanApplyChanges(changes) ? null : "Inventory full or stack limit reached";
    }

    private int Reserve(Dictionary<ItemData, int> changes, ItemData item, int needed)
    {
        changes.TryGetValue(item, out int planned);
        int amount = Mathf.Min(needed, inventory.CountItem(item) + planned);
        changes[item] = planned - amount;
        return amount;
    }


    // --------------------------------------------------------------- equipment

    public EquipmentItemData CurrentSword => BestEquipment(EquipmentItemData.Kind.Sword);
    public EquipmentItemData CurrentPickaxe => BestEquipment(EquipmentItemData.Kind.Pickaxe);
    public EquipmentItemData CurrentArmour => BestEquipment(EquipmentItemData.Kind.Armour);
    public EquipmentItemData CurrentBow => BestEquipment(EquipmentItemData.Kind.Bow);

    private EquipmentItemData BestEquipment(EquipmentItemData.Kind kind)
    {
        EquipmentItemData best = null;
        foreach (var slot in inventory.GetInventory())
            if (slot != null && slot.itemData is EquipmentItemData equipment &&
                equipment.equipmentKind == kind && (!best || equipment.tier > best.tier))
                best = equipment;
        return best;
    }

    // Use the sword's damage while the player is holding it.
    public float GetMeleeDamage(float unarmedDamage)
    {
        if (!visuals) visuals = GetComponent<EquipmentVisuals>();
        if (visuals && visuals.Held != EquipmentVisuals.HeldItem.Sword) return unarmedDamage;
        var sword = CurrentSword;
        return sword ? sword.damage : unarmedDamage;
    }

    public int PickaxeTier => CurrentPickaxe ? CurrentPickaxe.tier : 0;

    public string GetMiningBlockReason(ItemData item)
    {
        if (!item || !requirePickaxeToMine || PickaxeTier >= item.requiredPickaxeTier) return null;
        var catalog = ItemCatalog.Current;
        var pickaxe = catalog ? catalog.FindEquipment(EquipmentItemData.Kind.Pickaxe, item.requiredPickaxeTier) : null;
        return pickaxe ? "Need a " + pickaxe.itemName + " to mine this" :
            $"Need a tier {item.requiredPickaxeTier} pickaxe to mine this";
    }

    public float DamageTakenMultiplier => CurrentArmour ? CurrentArmour.damageTakenMultiplier : 1f;
    public bool HasColdProtection => CurrentArmour && CurrentArmour.protectsFromCold;
    public bool HasHeatProtection => CurrentArmour && CurrentArmour.protectsFromHeat;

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
