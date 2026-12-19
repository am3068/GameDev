using UnityEngine;

[DisallowMultipleComponent]
public sealed class PickupInteraction : MonoBehaviour, IInteractable
{
    public bool CanInteract(PlayerInteractor player, out string prompt)
    {
        prompt = null;
        string item = InventorySystem.GetPickupName(GetComponent<Collider>());
        if (!player.Inventory || item == null) return false;
        var crafting = player.GetComponent<CraftingSystem>();
        prompt = crafting ? crafting.GetMiningBlockReason(item) : null;
        if (prompt != null) return false;
        bool available = player.Inventory.CanCollect(item);
        prompt = available ? "[E] Collect " + item.ToLowerInvariant() : "Inventory full";
        return available;
    }

    public bool Interact(PlayerInteractor player)
    {
        if (!CanInteract(player, out _)) return false;
        player.Inventory.Collect(GetComponent<Collider>());
        return true;
    }
}
