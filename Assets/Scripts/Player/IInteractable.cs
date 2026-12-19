public interface IInteractable
{
    // A blocked interaction can still provide a reason to show in the HUD.
    bool CanInteract(PlayerInteractor player, out string prompt);
    bool Interact(PlayerInteractor player);
}
