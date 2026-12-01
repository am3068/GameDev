
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text itemQuantity;

    public void Setup(string name, int quantity, ItemData data)
    {
        itemName.text = name;

        itemQuantity.text = "×" + quantity;

        itemIcon.sprite = data != null ? data.icon : null;

        itemIcon.enabled = itemIcon.sprite != null;
    }

    public void UpdateQuantity(int quantity)
    {
        itemQuantity.text = "×" + quantity;
    }
}

