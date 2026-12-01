using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text requiredResources;
    [SerializeField] private TMP_Text availabilityText;
    [SerializeField] private Button craftButton;

    [Header("Availability Colours")]
    [SerializeField]
    private Color availableColour =
        new Color32(165, 193, 138, 255);

    [SerializeField]
    private Color unavailableColour =
        new Color32(225, 131, 121, 255);

    private CraftingRecipe recipe;
    private CraftingSystem craftingSystem;
    private InventorySystem inventory;

    public void Setup(
        CraftingRecipe newRecipe,
        CraftingSystem crafting,
        InventorySystem playerInventory)
    {
        recipe = newRecipe;
        craftingSystem = crafting;
        inventory = playerInventory;

        craftButton.onClick.RemoveListener(OnCraftClicked);

        if (recipe == null || recipe.resultItem == null)
        {
            itemName.text = "Invalid Recipe";
            requiredResources.text = "";
            itemIcon.enabled = false;
            availabilityText.text = "Unavailable";
            availabilityText.color = unavailableColour;
            craftButton.interactable = false;
            return;
        }

        itemName.text =
            string.IsNullOrWhiteSpace(recipe.recipeName)
            ? recipe.resultItem.itemName
            : recipe.recipeName;

        itemIcon.sprite = recipe.resultItem.icon;
        itemIcon.enabled = itemIcon.sprite != null;

        craftButton.onClick.AddListener(OnCraftClicked);

        RefreshAvailability();
    }

    public void RefreshAvailability()
    {
        if (recipe == null ||
            recipe.resultItem == null ||
            craftingSystem == null ||
            inventory == null)
        {
            craftButton.interactable = false;
            return;
        }

        UpdateRequiredResources();

        bool canCraft = craftingSystem.CanCraft(recipe);

        availabilityText.text = canCraft
            ? "Craftable"
            : "Unavailable";

        availabilityText.color = canCraft
            ? availableColour
            : unavailableColour;

        craftButton.interactable = canCraft;
    }

    private void UpdateRequiredResources()
    {
        Dictionary<string, long> required =
            new Dictionary<string, long>();

        if (recipe.ingredients == null)
        {
            requiredResources.text = "Invalid ingredients";
            return;
        }

        foreach (CraftingIngredient ingredient in recipe.ingredients)
        {
            if (ingredient == null ||
                ingredient.item == null ||
                string.IsNullOrWhiteSpace(ingredient.item.itemName) ||
                ingredient.quantity <= 0)
            {
                requiredResources.text = "Invalid ingredients";
                return;
            }

            string resourceName = ingredient.item.itemName;

            if (required.ContainsKey(resourceName))
            {
                required[resourceName] += ingredient.quantity;
            }
            else
            {
                required.Add(resourceName, ingredient.quantity);
            }
        }

        List<string> resourceDescriptions =
            new List<string>();

        foreach (var resource in required)
        {
            int owned = inventory.CountItem(resource.Key);

            resourceDescriptions.Add(
                resource.Key + " " +
                owned + "/" + resource.Value
            );
        }

        requiredResources.text =
            string.Join(" | ", resourceDescriptions);
    }

    private void OnCraftClicked()
    {
        if (craftingSystem == null || recipe == null)
            return;

        craftingSystem.TryCraft(recipe);

        RefreshAvailability();
    }

    private void OnDestroy()
    {
        if (craftButton != null)
        {
            craftButton.onClick.RemoveListener(OnCraftClicked);
        }
    }
}

