using UnityEngine;

public sealed class SurvivorBookInteraction : MonoBehaviour, IInteractable
{
    public event System.Action<bool> ReadingChanged;
    public bool IsOpen { get; private set; }
    private float previousTimeScale;

    public bool CanInteract(PlayerInteractor player, out string prompt)
    {
        prompt = "[E] Read survivor's book";
        return !IsOpen;
    }

    public bool Interact(PlayerInteractor player)
    {
        if (IsOpen) return false;
        previousTimeScale = Time.timeScale;
        IsOpen = true;
        Time.timeScale = 0f;
        ReadingChanged?.Invoke(true);
        return true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        ReadingChanged?.Invoke(false);
    }

    private void OnDisable() => Close();
}
