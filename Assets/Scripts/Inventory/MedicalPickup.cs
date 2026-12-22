using UnityEngine;

public sealed class MedicalPickup : MonoBehaviour
{
    public bool isMedkit;
    public ItemData Item => ItemCatalog.Current
        ? ItemCatalog.Current.FindItem(isMedkit ? ItemNames.Medkit : ItemNames.MedicalSupplies)
        : null;
}

