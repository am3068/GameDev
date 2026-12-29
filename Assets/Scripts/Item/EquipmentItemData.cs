using UnityEngine;

[CreateAssetMenu(fileName = "NewEquipment", menuName = "Scriptable Objects/Equipment Item Data")]
public sealed class EquipmentItemData : ItemData
{
    public enum Kind { Sword, Pickaxe, Armour, Rifle = 4 }

    public Kind equipmentKind;
    [Min(1)] public int tier = 1;
    [Min(0)] public float damage;
    [Range(0f, 1f)] public float damageTakenMultiplier = 1f;
    [Min(0f)] public float shieldCapacity;
    public Color shieldTint = new(.72f, .78f, .83f);
    public ItemData ammunition;
    [Min(1)] public int magazineCapacity = 3;
}
