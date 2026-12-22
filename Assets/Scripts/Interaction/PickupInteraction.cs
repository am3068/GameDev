using UnityEngine;

[DisallowMultipleComponent]
public sealed class PickupInteraction : MonoBehaviour, IInteractable
{
    public bool CanInteract(PlayerInteractor player, out string prompt)
    {
        prompt = null;
        var item = InventorySystem.GetPickupItem(GetComponent<Collider>());
        if (!player.Inventory || !item) return false;
        var crafting = player.GetComponent<CraftingSystem>();
        prompt = crafting ? crafting.GetMiningBlockReason(item) : null;
        if (prompt != null) return false;
        bool available = player.Inventory.CanAddItem(item);
        prompt = available ? "[E] Collect " + item.itemName.ToLowerInvariant() : "Inventory full or stack limit reached";
        return available;
    }

    public bool Interact(PlayerInteractor player)
    {
        if (!CanInteract(player, out _)) return false;
        return player.Inventory.Collect(GetComponent<Collider>());
    }
}
