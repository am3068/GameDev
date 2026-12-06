using UnityEngine;

public sealed class MedicalPickup : MonoBehaviour
{
    public bool isMedkit;
    public string ItemName => isMedkit ? "Medkit" : "Medical Supplies";
}

