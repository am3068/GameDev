// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using UnityEngine;
using UnityEngine.InputSystem;

// While the bow is held (Q to switch), left click draws the bow back and
// then releases an arrow towards the crosshair. Each shot uses one "Arrow"
// from the inventory (craft them 10 at a time).
[RequireComponent(typeof(EquipmentVisuals))]
public class BowShooter : MonoBehaviour
{
    [SerializeField] private float arrowSpeed = 32f;
    [SerializeField] private float drawSeconds = 0.35f;
    [SerializeField] private float secondsBetweenShots = 0.5f;

    private EquipmentVisuals visuals;
    private CraftingSystem crafting;
    private InventorySystem inventory;
    private CraftingMenu menu;
    private PlayerController player;
    private Camera cam;

    private float drawTimer = -1f;   // -1 = not drawing
    private float nextShotTime;

    private void Awake()
    {
        visuals = GetComponent<EquipmentVisuals>();
        crafting = GetComponent<CraftingSystem>();
        inventory = GetComponent<InventorySystem>();
        menu = GetComponent<CraftingMenu>();
        player = GetComponent<PlayerController>();
    }

    private void Start()
    {
        cam = GetComponentInChildren<Camera>();
    }

    private bool CanAct =>
        Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked && !CraftingMenu.IsOpen &&
        (!player || (player.isActiveAndEnabled && !player.IsReadingBook));

    private void Update()
    {
        var bow = crafting.CurrentBow;
        if (!cam || !bow || visuals.Held != EquipmentVisuals.HeldItem.Bow ||
            (player && player.IsUsingConsumablesWheel))
        {
            drawTimer = -1f;
            visuals.BowPull = 0f;
            return;
        }

        // Start drawing on click.
        if (drawTimer < 0f && CanAct && Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame && Time.time >= nextShotTime)
        {
            if (!inventory.ContainsItem(bow.ammunition))
            {
                if (menu) menu.ShowMessage("No arrows - craft some with Tab");
                return;
            }
            drawTimer = 0f;
        }

        if (drawTimer < 0f)
            return;

        // Pull the string back, then release.
        drawTimer += Time.deltaTime;
        visuals.BowPull = Mathf.SmoothStep(0f, 1f, drawTimer / drawSeconds);
        if (drawTimer >= drawSeconds)
            Release(bow);
    }

    private void Release(EquipmentItemData bow)
    {
        drawTimer = -1f;
        nextShotTime = Time.time + secondsBetweenShots;

        if (!inventory.RemoveFromInventory(bow.ammunition, 1))
        {
            visuals.BowPull = 0f;
            return;
        }

        // Aim at whatever the crosshair is pointing at.
        Ray aim = new Ray(cam.transform.position, cam.transform.forward);
        Vector3 target = aim.GetPoint(100f);
        foreach (var hit in Physics.RaycastAll(aim, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && hit.distance < Vector3.Distance(aim.origin, target))
                target = hit.point;

        Vector3 start = visuals.NockedArrowTip;
        visuals.PlayBowRelease();
        ArrowProjectile.Fire(start, (target - start).normalized * arrowSpeed, bow.damage, transform);
    }
}
