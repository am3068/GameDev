
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InventoryHotbarUI : MonoBehaviour
{
    [Serializable]
    public class HotbarSlotUI
    {
        public Image background;
        public Image itemIcon;
        public TMP_Text slotNumber;
        public TMP_Text itemQuantity;
        public Outline outline;
    }

    [Header("Player References")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private HotbarSystem hotbar;

    [Header("Menu Reference")]
    [SerializeField] private GameObject inventoryCraftingPanel;

    [Header("Hotbar Slots")]
    [SerializeField]
    private HotbarSlotUI[] slots =
        new HotbarSlotUI[10];

    [Header("Slot Appearance")]
    [SerializeField]
    private Color normalColour =
        new Color32(24, 20, 16, 255);

    [SerializeField]
    private Color selectedColour =
        new Color32(57, 42, 32, 255);

    [SerializeField]
    private Color normalOutline =
        new Color32(129, 102, 76, 255);

    [SerializeField]
    private Color selectedOutline =
        new Color32(200, 164, 117, 255);

    private PlayerController playerController;
    private PlayerSurvival survival;

    private readonly InputAction[] slotActions =
        new InputAction[10];

    private bool subscribed;

    private void Start()
    {
        if (playerInput == null || hotbar == null ||
            inventoryCraftingPanel == null)
        {
            Debug.LogError("Hotbar UI references are missing.", this);
            enabled = false;
            return;
        }

        playerController =
            playerInput.GetComponent<PlayerController>();

        survival =
            playerInput.GetComponent<PlayerSurvival>();

        for (int i = 0; i < 10; i++)
        {
            int key = (i + 1) % 10;

            slotActions[i] = playerInput.actions.FindAction(
                "Player/Hotbar" + key);

            if (slotActions[i] == null)
            {
                Debug.LogError(
                    "Missing hotbar input action: Hotbar" + key,
                    this);
            }
        }

        Subscribe();
        RefreshHotbar();
    }

    private void OnEnable()
    {
        if (subscribed == false && playerController != null)
        {
            Subscribe();
            RefreshHotbar();
        }
    }

    private void Subscribe()
    {
        if (subscribed || hotbar == null)
            return;

        hotbar.OnHotbarChanged += RefreshHotbar;
        subscribed = true;
    }

    private void OnDisable()
    {
        if (subscribed && hotbar != null)
        {
            hotbar.OnHotbarChanged -= RefreshHotbar;
            subscribed = false;
        }
    }

    private void Update()
    {
        if (hotbar == null || playerController == null ||
            survival == null)
            return;

        // Prevent hotbar input in restricted states.
        if (survival.IsDead ||
            playerController.IsReadingBook ||
            !playerController.isActiveAndEnabled ||
            inventoryCraftingPanel.activeInHierarchy ||
            Cursor.lockState != CursorLockMode.Locked ||
            Time.timeScale <= 0f)
            return;

        for (int i = 0; i < 10; i++)
        {
            if (slotActions[i] != null &&
                slotActions[i].WasPressedThisFrame())
            {
                hotbar.ActivateSlot(i);
                break;
            }
        }
    }

    public void RefreshHotbar()
    {
        if (hotbar == null)
            return;

        for (int i = 0; i < slots.Length && i < 10; i++)
        {
            HotbarSlotUI slot = slots[i];

            if (slot == null)
                continue;

            string itemName = hotbar.GetItemName(i);
            int quantity = hotbar.GetItemCount(i);
            ItemData data = hotbar.GetItemData(i);

            bool occupied =
                !string.IsNullOrEmpty(itemName) &&
                quantity > 0;

            bool selected = hotbar.SelectedSlot == i;

            if (slot.slotNumber != null)
            {
                slot.slotNumber.text =
                    ((i + 1) % 10).ToString();
            }

            if (slot.itemQuantity != null)
            {
                slot.itemQuantity.text =
                    occupied ? quantity.ToString() : "";
            }

            if (slot.itemIcon != null)
            {
                slot.itemIcon.sprite =
                    data != null ? data.icon : null;

                slot.itemIcon.enabled =
                    occupied && slot.itemIcon.sprite != null;
            }

            if (slot.background != null)
            {
                slot.background.color =
                    selected ? selectedColour : normalColour;
            }

            if (slot.outline != null)
            {
                slot.outline.effectColor =
                    selected ? selectedOutline : normalOutline;
            }
        }
    }
}
