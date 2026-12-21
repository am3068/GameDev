using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Scriptable Objects/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item information")]
    public string itemName;
    [TextArea] public string description;
    public enum ItemCategories { Weapon, Armor, Survival, Utility, Resource }
    public ItemCategories itemCategory;
    
    [Header("Inventory configuration")]
    [Min(1)] public int maxStackSize = 1;
    [Tooltip("Usable items can be put into the hotbar.")] 
    public bool isUsable;
    
    [Header("Representation")]
    public Mesh item3DMesh;
    public Material item3DMaterial;
    public Sprite itemIcon;
}