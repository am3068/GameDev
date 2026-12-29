// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using UnityEngine;
using UnityEngine.InputSystem;

// Equips the item prefabs and applies first-person swings.
[RequireComponent(typeof(CraftingSystem))]
public class EquipmentVisuals : MonoBehaviour
{
    public enum HeldItem { Fists, Sword, Pickaxe, Rifle }

    [Header("Swing")]
    [SerializeField] private float swingSeconds = 0.25f;
    [SerializeField] private float swingAngle = 65f;
    [SerializeField] private float recoilAngle = 8f;

    public HeldItem Held { get; private set; } = HeldItem.Fists;

    private CraftingSystem crafting;
    private CraftingMenu menu;
    private PlayerController player;
    private PlayerCombat combat;
    private Transform cameraTransform;

    private Transform rightHand, leftArm, heldPose;
    private GameObject heldView, armourView;
    private RifleView rifleView;
    private ItemData shownHeldModel, shownArmour;
    private Vector3 restingPosition;
    private Quaternion restingRotation;
    private float swingTimer;

    private void Awake()
    {
        crafting = GetComponent<CraftingSystem>();
        menu = GetComponent<CraftingMenu>();
        player = GetComponent<PlayerController>();
        crafting.Crafted += OnCrafted;
        combat = GetComponent<PlayerCombat>();
        if (combat) combat.RifleFired += PlayRifleShot;
    }

    private void Start()
    {
        Camera cam = GetComponentInChildren<Camera>();
        if (!cam)
        {
            Debug.LogWarning("EquipmentVisuals: no camera found under the player.", this);
            enabled = false;
            return;
        }
        cameraTransform = cam.transform;

        rightHand = new GameObject("Held Item").transform;
        rightHand.SetParent(cameraTransform, false);
        leftArm = new GameObject("Armour Sleeve").transform;
        leftArm.SetParent(cameraTransform, false);
    }

    private void OnDestroy()
    {
        if (crafting)
            crafting.Crafted -= OnCrafted;
        if (combat) combat.RifleFired -= PlayRifleShot;
        if (rightHand) Destroy(rightHand.gameObject);
        if (leftArm) Destroy(leftArm.gameObject);
    }

    // Hold whatever was just crafted, so the player sees it straight away.
    private void OnCrafted(ItemData item)
    {
        if (!(item is EquipmentItemData equipment)) return;
        switch (equipment.equipmentKind)
        {
            case EquipmentItemData.Kind.Sword: Held = HeldItem.Sword; break;
            case EquipmentItemData.Kind.Pickaxe: Held = HeldItem.Pickaxe; break;
            case EquipmentItemData.Kind.Rifle: Held = HeldItem.Rifle; break;
        }
    }

    private bool Owns(HeldItem kind)
    {
        switch (kind)
        {
            case HeldItem.Sword: return crafting.CurrentSword != null;
            case HeldItem.Pickaxe: return crafting.PickaxeTier > 0;
            case HeldItem.Rifle: return crafting.CurrentRifle != null;
            default: return true;
        }
    }

    private bool CanAct =>
        Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked && !CraftingMenu.IsOpen &&
        (!player || (player.isActiveAndEnabled && !player.IsReadingBook));

    private void Update()
    {
        if (!cameraTransform)
            return;

        // If the held item was used up (e.g. no longer owned), fall back to fists.
        if (!Owns(Held))
            Held = HeldItem.Fists;

        if (CanAct && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            CycleHeldItem();

        if (Held != HeldItem.Rifle && CanAct && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
            swingTimer <= 0f)
            swingTimer = swingSeconds;

        RefreshModels();
        AnimateSwing();
    }

    private void CycleHeldItem()
    {
        HeldItem start = Held;
        HeldItem next = Held;
        do
        {
            next = next == HeldItem.Rifle ? HeldItem.Fists : next + 1;
        } while (!Owns(next) && next != start);

        if (next == start)
            return;

        Held = next;
        if (menu)
            menu.ShowMessage("Holding: " + (CurrentModel()?.itemName ?? "Fists"));
    }

    private EquipmentItemData CurrentModel()
    {
        switch (Held)
        {
            case HeldItem.Sword: return crafting.CurrentSword;
            case HeldItem.Pickaxe: return crafting.CurrentPickaxe;
            case HeldItem.Rifle: return crafting.CurrentRifle;
            default: return null;
        }
    }

    private void RefreshModels()
    {
        var model = CurrentModel();
        if (model != shownHeldModel)
        {
            shownHeldModel = model;
            ReplaceView(ref heldView, model, rightHand);
            rifleView = heldView ? heldView.GetComponent<RifleView>() : null;
            if (rifleView) rifleView.Bind(GetComponent<InventorySystem>(), combat, model);
            heldPose = heldView ? heldView.transform.Find("Pose") : null;
            if (heldView && !heldPose) heldPose = heldView.transform;
            if (heldPose)
            {
                restingPosition = heldPose.localPosition;
                restingRotation = heldPose.localRotation;
            }
        }


        var armour = crafting.CurrentArmour;
        if (armour != shownArmour)
        {
            shownArmour = armour;
            ReplaceView(ref armourView, armour, leftArm);
        }
    }

    private static void ReplaceView(ref GameObject view, ItemData item, Transform parent)
    {
        if (view)
        {
            view.SetActive(false);
            Destroy(view);
        }
        view = item && item.visualPrefab ? Instantiate(item.visualPrefab, parent, false) : null;
    }

    private void PlayRifleShot(Vector3 destination)
    {
        swingTimer = swingSeconds;
        if (rifleView) rifleView.PlayShot(combat, destination);
    }

    private void AnimateSwing()
    {
        float swing = 0f;
        if (swingTimer > 0f)
        {
            swingTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(swingTimer / swingSeconds);
            swing = Mathf.Sin(t * Mathf.PI) * (Held == HeldItem.Rifle ? -recoilAngle : swingAngle);
        }

        if (heldPose)
        {
            heldPose.localPosition = restingPosition;
            heldPose.localRotation = restingRotation * Quaternion.Euler(swing, 0f, 0f);
        }
    }
}
