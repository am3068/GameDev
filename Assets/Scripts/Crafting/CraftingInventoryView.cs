using System;
using System.Collections.Generic;
using System.Linq;
using GDS.Core;
using GDS.Core.UGUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CraftingInventoryView : MonoBehaviour
{
    [SerializeField] private RectTransform[] upgradeTracks;
    [SerializeField] private Button upgradeNode;
    [SerializeField] private RectTransform upgradeLink;
    [SerializeField] private Button recipeRow;
    [SerializeField] private RectTransform recipeList;
    [SerializeField] private RectTransform progressionList;
    [SerializeField] private Color craftableColor = new(.54f, .73f, .42f);
    [SerializeField] private Color blockedColor = new(.76f, .36f, .32f);
    [SerializeField] private TMP_Text recipeName, recipeDescription, ingredients, craftLabel;
    [SerializeField] private Image recipeIcon;
    [SerializeField] private Button craftButton, closeButton;
    [SerializeField] private RectTransform inventoryGrid;
    [SerializeField] private SlotView slotPrefab;
    [SerializeField] private Button[] equipmentSlots;
    [SerializeField] private Sprite woodIcon, appleIcon;
    [SerializeField] private TMP_Text discardItemName, discardAmountLabel;
    [SerializeField] private Slider discardAmount;
    [SerializeField] private Button discardButton, decreaseDiscardAmount, increaseDiscardAmount;

    private static readonly EquipmentItemData.Kind[] UpgradeKinds =
    {
        EquipmentItemData.Kind.Sword, EquipmentItemData.Kind.Rifle,
        EquipmentItemData.Kind.Pickaxe, EquipmentItemData.Kind.Armour
    };

    private readonly List<(SlotView view, ListSlot slot, TMP_Text name, Button button)> slots = new();
    private readonly List<(Button button, CraftingRecipe recipe)> recipeButtons = new();
    private readonly List<(Button button, TMP_Text status, EquipmentItemData item, CraftingRecipe recipe)> tierButtons = new();
    private readonly Dictionary<ItemData, ItemBase> previews = new();
    private readonly List<(Image icon, GameObject placeholder)> equipmentSlotViews = new();
    private InventorySystem inventory;
    private CraftingSystem crafting;
    private CraftingRecipe selected;
    private EquipmentItemData selectedEquipment;
    private ItemData selectedInventoryItem;

    public void Bind(InventorySystem source, CraftingSystem recipes, Action close, Action<string> notify)
    {
        inventory = source;
        crafting = recipes;
        closeButton.onClick.AddListener(() => close());
        craftButton.onClick.AddListener(() =>
        {
            crafting.TryCraft(selected, out var message);
            notify(message);
            Refresh();
        });
        discardAmount.onValueChanged.AddListener(_ => RefreshDiscardControls());
        decreaseDiscardAmount.onClick.AddListener(() => discardAmount.value--);
        increaseDiscardAmount.onClick.AddListener(() => discardAmount.value++);
        discardButton.onClick.AddListener(() =>
        {
            var item = selectedInventoryItem;
            int quantity = (int)discardAmount.value;
            if (inventory.RemoveFromInventory(item, quantity))
                notify($"Discarded {item.itemName} x{quantity}");
        });

        BuildUpgradeTracks();
        for (int i = 0; i < equipmentSlots.Length; i++)
        {
            var kind = UpgradeKinds[i];
            var button = equipmentSlots[i];
            equipmentSlotViews.Add((
                button.transform.Find("Item Icon").GetComponent<Image>(),
                button.transform.Find("Empty Icon").gameObject));
            button.onClick.AddListener(() => SelectInventoryItem(crafting.BestEquipment(kind)));
        }

        foreach (var recipe in crafting.Recipes)
        {
            if (!recipe || recipe.craftedResult == null || recipe.craftedResult.Count == 0) continue;
            var item = recipe.craftedResult[0].item;
            if (item is EquipmentItemData equipment && Array.IndexOf(UpgradeKinds, equipment.equipmentKind) >= 0) continue;
            var parent = recipe.progression && progressionList ? progressionList : recipeList;
            var row = Instantiate(recipeRow, parent);
            recipeButtons.Add((row, recipe));
            var text = row.GetComponentInChildren<TMP_Text>();
            text.text = recipe.name;
            row.gameObject.SetActive(true);
            row.onClick.AddListener(() =>
            {
                selectedEquipment = null;
                selected = recipe;
                Refresh();
            });
            if (!selected || recipe.craftedResult[0].item?.itemId == "Rifle Ammo") selected = recipe;
        }

        foreach (var view in inventoryGrid.GetComponentsInChildren<SlotView>(true))
            RegisterSlot(view);

        inventory.onInventoryAdd += Refresh;
        inventory.onInventoryRemove += Refresh;
        Refresh();
    }

    private void BuildUpgradeTracks()
    {
        var catalog = ItemCatalog.Current;
        if (!catalog) return;

        for (int i = 0; i < upgradeTracks.Length; i++)
        {
            var kind = UpgradeKinds[i];
            var track = upgradeTracks[i];
            bool hasTier = false;
            foreach (var equipment in catalog.Items.OfType<EquipmentItemData>()
                         .Where(item => item && item.equipmentKind == kind).OrderBy(item => item.tier))
            {
                if (hasTier)
                    Instantiate(upgradeLink, track).gameObject.SetActive(true);
                hasTier = true;

                var tier = Instantiate(upgradeNode, track);
                tier.name = equipment.itemName;
                tier.transform.Find("Tier Name").GetComponent<TMP_Text>().text = equipment.itemName;
                var status = tier.transform.Find("Tier Status").GetComponent<TMP_Text>();
                var recipe = crafting.Recipes.FirstOrDefault(r => r && r.craftedResult != null &&
                    r.craftedResult.Any(output => output.item == equipment));
                tierButtons.Add((tier, status, equipment, recipe));
                tier.onClick.AddListener(() =>
                {
                    selectedEquipment = equipment;
                    selected = recipe;
                    Refresh();
                });
                tier.gameObject.SetActive(true);
            }
        }
    }

    private void RegisterSlot(SlotView view)
    {
        var slot = new ListSlot { Index = slots.Count };
        view.Init(null, slot);
        var button = view.GetComponent<Button>();
        button.onClick.AddListener(() => SelectInventoryItem(inventory.GetInventory()[slot.Index]?.itemData));
        slots.Add((view, slot, view.transform.Find("Item Name").GetComponent<TMP_Text>(), button));
    }

    private void SelectInventoryItem(ItemData item)
    {
        if (selectedInventoryItem != item) discardAmount.SetValueWithoutNotify(1);
        selectedInventoryItem = item;
        RefreshDiscardControls();
    }

    public void Refresh()
    {
        if (!inventory || !gameObject.activeInHierarchy) return;
        var contents = inventory.GetInventory();
        while (slots.Count < contents.Length)
            RegisterSlot(Instantiate(slotPrefab, inventoryGrid));

        for (int i = 0; i < slots.Count; i++)
        {
            var (view, slot, label, button) = slots[i];
            var stack = i < contents.Length ? contents[i] : null;
            var item = stack?.itemData;
            if (item && !previews.TryGetValue(item, out _))
            {
                var display = ScriptableObject.CreateInstance<ItemBase>();
                display.hideFlags = HideFlags.HideAndDontSave;
                display.Icon = GetItemIcon(item);
                display.Stackable = item.maxStackSize > 1;
                display.MaxStackSize = item.maxStackSize;
                previews.Add(item, display);
            }
            slot.Item = item ? new Item { Base = previews[item], Name = item.itemName, StackSize = stack.itemCount } : null;
            view.Render();
            view.Icon.enabled = item && previews[item].Icon;
            label.text = item ? item.itemName : "";
            button.interactable = item;
        }

        for (int i = 0; i < equipmentSlots.Length; i++)
        {
            var item = crafting.BestEquipment(UpgradeKinds[i]);
            equipmentSlots[i].interactable = item;
            var (icon, placeholder) = equipmentSlotViews[i];
            icon.sprite = item ? item.itemIcon : null;
            icon.gameObject.SetActive(icon.sprite);
            placeholder.SetActive(!icon.sprite);
        }

        foreach (var (button, recipe) in recipeButtons)
            ShowAvailability(button, crafting.CanCraft(recipe));

        foreach (var (button, status, item, recipe) in tierButtons)
        {
            bool owned = inventory.ContainsItem(item);
            status.text = owned ? $"TIER {item.tier}   OWNED" :
                recipe ? $"TIER {item.tier}" : "RECIPE PENDING";
            if (owned)
                SetOutline(button, new Color(.88f, .70f, .40f));
            else if (recipe)
                ShowAvailability(button, crafting.CanCraft(recipe));
            else
                SetOutline(button, new Color(.48f, .46f, .40f));
        }

        ShowRecipe();
        RefreshDiscardControls();
    }

    private void RefreshDiscardControls()
    {
        int available = inventory.CountItem(selectedInventoryItem);
        if (available == 0) selectedInventoryItem = null;
        discardAmount.maxValue = Mathf.Max(1, available);
        int quantity = (int)discardAmount.value;
        discardItemName.text = selectedInventoryItem ? selectedInventoryItem.itemName : "Select an item to discard";
        discardAmountLabel.text = available > 0 ? $"{quantity} / {available}" : "";
        discardAmount.interactable = available > 1;
        decreaseDiscardAmount.interactable = available > 0 && quantity > 1;
        increaseDiscardAmount.interactable = quantity < available;
        discardButton.interactable = available > 0;
    }

    private void ShowRecipe()
    {
        var item = selected ? selected.craftedResult[0].item : selectedEquipment;
        recipeIcon.sprite = GetItemIcon(item);
        recipeIcon.enabled = recipeIcon.sprite;

        string blocked = selected ? crafting.GetCraftBlockReason(selected) : "No recipe";
        craftButton.interactable = blocked == null;
        ShowAvailability(craftButton, blocked == null);
        if (!selected)
        {
            recipeName.text = selectedEquipment ? selectedEquipment.itemName : "Crafting";
            recipeDescription.text = selectedEquipment && !string.IsNullOrWhiteSpace(selectedEquipment.description)
                ? selectedEquipment.description : "Select a recipe or upgrade.";
            ingredients.text = "";
            craftLabel.text = "Craft";
            return;
        }

        var output = selected.craftedResult[0];
        recipeName.text = output.item ? output.item.itemName : selected.name;
        recipeDescription.text = item && !string.IsNullOrWhiteSpace(item.description)
            ? item.description : selected.purpose;
        ingredients.text = string.Join("   ", selected.ingredients.Select(ingredient =>
        {
            int have = crafting.CountWithAlternative(ingredient);
            string colour = have >= ingredient.amount ? "#B5CB8C" : "#E6A291";
            string name = ingredient.item ? ingredient.item.itemName : "Unknown item";
            return $"{name}  <color={colour}>{have}/{ingredient.amount}</color>";
        }));
        craftLabel.text = output.amount > 1 ? $"Craft ×{output.amount}" : selectedEquipment ? "Upgrade" : "Craft";
    }

    private Sprite GetItemIcon(ItemData item)
    {
        if (!item) return null;
        if (item.itemIcon) return item.itemIcon;
        if (item.itemId == "Apple" && appleIcon) return appleIcon;
        return ItemCatalog.Current && item == ItemCatalog.Current.Wood ? woodIcon : null;
    }

    private void ShowAvailability(Button button, bool available) =>
        SetOutline(button, available ? craftableColor : blockedColor);

    private static void SetOutline(Button button, Color color)
    {
        if (button.TryGetComponent<Outline>(out var outline)) outline.effectColor = color;
    }

    private void OnDestroy()
    {
        if (inventory)
        {
            inventory.onInventoryAdd -= Refresh;
            inventory.onInventoryRemove -= Refresh;
        }
        foreach (var preview in previews.Values) Destroy(preview);
    }
}
