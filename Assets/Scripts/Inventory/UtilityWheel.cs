using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(InventorySystem))]
public sealed class UtilityWheel : MonoBehaviour
{
    [SerializeField] private UtilityWheelView viewPrefab;
    public bool IsOpen { get; private set; }
    private InventorySystem inventory;
    private PlayerController player;
    private PlayerSurvival survival;
    private int selected = -1;
    private const int SectorCount = 8;
    private const float SectorAngle = 360f / SectorCount;
    private const float InnerRadius = .44f;
    private readonly SurvivalItemData[] sectors = new SurvivalItemData[SectorCount];
    private UtilityWheelView view;

    private void Awake()
    {
        inventory = GetComponent<InventorySystem>();
        player = GetComponent<PlayerController>();
        survival = GetComponent<PlayerSurvival>();
    }

    private void OnEnable()
    {
        inventory.onInventoryAdd += RefreshSectors;
        inventory.onInventoryRemove += RefreshSectors;
        RefreshSectors();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool canPlay = player && player.isActiveAndEnabled && !player.IsReadingBook &&
            survival && !survival.IsDead && !CraftingMenu.IsOpen;

        if (!IsOpen)
        {
            if (!viewPrefab || keyboard == null || mouse == null || !canPlay || Time.timeScale <= 0f ||
                Cursor.lockState != CursorLockMode.Locked || !keyboard.xKey.wasPressedThisFrame) return;
            Open(mouse);
            return;
        }

        if (!canPlay || Time.timeScale <= 0f || keyboard == null || mouse == null || keyboard.escapeKey.wasPressedThisFrame ||
            !Application.isFocused || !keyboard.xKey.isPressed)
        {
            Close();
            return;
        }

        var direction = mouse.position.ReadValue() - view.ScreenCentre;
        selected = SectorAt(direction, view.ScreenRadius);
        view.ShowSelection(selected, SectorAngle);

        if (mouse.leftButton.wasPressedThisFrame && selected >= 0 && sectors[selected])
            inventory.TryUse(sectors[selected]);
    }

    private void Open(Mouse mouse)
    {
        if (!view) view = Instantiate(viewPrefab);
        view.gameObject.SetActive(true);
        view.ShowSelection(-1, SectorAngle);
        RefreshView();
        Canvas.ForceUpdateCanvases();
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        mouse.WarpCursorPosition(view.ScreenCentre);
    }

    private void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        selected = -1;
        if (view) view.gameObject.SetActive(false);
        if (Time.timeScale > 0f && survival && !survival.IsDead && !CraftingMenu.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnDisable()
    {
        inventory.onInventoryAdd -= RefreshSectors;
        inventory.onInventoryRemove -= RefreshSectors;
        Close();
    }

    private static int SectorAt(Vector2 direction, float radius)
    {
        float distanceSquared = direction.sqrMagnitude;
        float radiusSquared = radius * radius;
        if (distanceSquared < radiusSquared * InnerRadius * InnerRadius || distanceSquared > radiusSquared)
            return -1;
        float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        return Mathf.FloorToInt(Mathf.Repeat(angle + SectorAngle * .5f, 360f) / SectorAngle);
    }

    private void RefreshSectors()
    {
        for (int i = 0; i < sectors.Length; i++)
            if (sectors[i] && !inventory.ContainsItem(sectors[i]))
                sectors[i] = null;

        foreach (var stack in inventory.GetInventory())
        {
            if (!(stack?.itemData is SurvivalItemData item) || !item.isUsable ||
                System.Array.IndexOf(sectors, item) >= 0) continue;
            int empty = System.Array.IndexOf(sectors, null);
            if (empty < 0) break;
            sectors[empty] = item;
        }

        if (view) RefreshView();
    }

    private void RefreshView()
    {
        for (int i = 0; i < sectors.Length; i++)
        {
            var item = sectors[i];
            view.ShowSlot(i, item ? item.itemIcon : null, inventory.CountItem(item));
        }
    }

    private void OnDestroy()
    {
        if (view) Destroy(view.gameObject);
    }
}
