
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class InventoryMenuController : MonoBehaviour
{
    [Header("Player Reference")]
    [SerializeField] private PlayerInput playerInput;

    [Header("UI Reference")]
    [SerializeField] private GameObject inventoryCraftingPanel;

    private PlayerController playerController;
    private PlayerSurvival survival;

    private InputActionMap playerMap;
    private InputActionMap menuMap;

    private InputAction toggleInventory;
    private InputAction closeInventory;

    private bool initialised;
    private bool playerMapWasEnabled;

    public bool IsOpen { get; private set; }

    private void Start()
    {
        if (playerInput == null ||
            inventoryCraftingPanel == null)
        {
            Debug.LogError(
                "Inventory menu references are missing.", this
            );

            enabled = false;
            return;
        }

        inventoryCraftingPanel.SetActive(false);

        playerController =
            playerInput.GetComponent<PlayerController>();

        survival =
            playerInput.GetComponent<PlayerSurvival>();

        playerMap = playerInput.actions.FindActionMap("Player");
        menuMap = playerInput.actions.FindActionMap("Menu");

        if (playerController == null ||
            survival == null ||
            playerMap == null ||
            menuMap == null)
        {
            Debug.LogError(
                "Inventory menu dependencies are missing.", this
            );

            enabled = false;
            return;
        }

        toggleInventory =
            menuMap.FindAction("ToggleInventory");

        closeInventory =
            menuMap.FindAction("CloseInventory");

        if (toggleInventory == null ||
            closeInventory == null)
        {
            Debug.LogError(
                "Inventory menu actions are missing.", this
            );

            enabled = false;
            return;
        }

        initialised = true;

        menuMap.Enable();
    }

    private void OnEnable()
    {
        if (initialised)
        {
            menuMap.Enable();
        }
    }

    private void Update()
    {
        if (!initialised)
            return;

        if (survival.IsDead)
        {
            if (IsOpen)
            {
                CloseMenu();
            }

            return;
        }

        if (IsOpen)
        {
            if (toggleInventory.WasPressedThisFrame() ||
                closeInventory.WasPressedThisFrame())
            {
                CloseMenu();
            }

            return;
        }

        if (playerController.IsReadingBook ||
            !playerController.isActiveAndEnabled ||
            Time.timeScale <= 0f)
        {
            return;
        }

        if (toggleInventory.WasPressedThisFrame())
        {
            OpenMenu();
        }
    }

    private void OpenMenu()
    {
        if (IsOpen || survival.IsDead ||
            playerController.IsReadingBook)
        {
            return;
        }

        IsOpen = true;

        playerMapWasEnabled = playerMap.enabled;

        playerMap.Disable();

        playerController.ResetGameplayInput();
        playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        inventoryCraftingPanel.SetActive(true);
    }

    private void CloseMenu()
    {
        if (!IsOpen)
            return;

        IsOpen = false;

        inventoryCraftingPanel.SetActive(false);

        playerController.ResetGameplayInput();

        if (survival.IsDead)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        playerController.enabled = true;

        if (playerMapWasEnabled)
        {
            playerMap.Enable();
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        if (!initialised)
            return;

        if (IsOpen)
        {
            CloseMenu();
        }

        menuMap.Disable();
    }
}

