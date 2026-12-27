using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Scriptable Objects/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item information")]
    [Tooltip("Stable identifier used by gameplay. Change the display name freely.")]
    public string itemId;
    public string itemName;
    [TextArea] public string description;
    public enum ItemCategories { Weapon, Armor, Survival, Utility, Resource }
    public ItemCategories itemCategory;
    
    [Header("Inventory configuration")]
    [Min(1)] public int maxStackSize = 1;
    [Tooltip("Usable items can be put into the hotbar.")] 
    public bool isUsable;
    [Min(0)] public int requiredPickaxeTier;
    
    [Header("Representation")]
    [Tooltip("Optional first-person model or projectile prefab.")]
    public GameObject visualPrefab;
    public Mesh item3DMesh;
    public Material item3DMaterial;
    public Sprite itemIcon;
}
