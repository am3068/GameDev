using UnityEngine;

public sealed class MedicalPickup : MonoBehaviour
{
    public bool isMedkit;
    public ItemData Item => ItemCatalog.Current
        ? (isMedkit ? ItemCatalog.Current.Medkit : ItemCatalog.Current.MedicalSupplies)
        : null;
}

