
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public Camera playerCamera;
    public float attackRange = 2f;
    public float attackDamage = 25f;
    [SerializeField, Min(1f)] private float rifleRange = 45f;
    [SerializeField, Min(0f)] private float rifleShotInterval = .45f;
    [SerializeField, Min(0f)] private float rifleReloadSeconds = 2f;
    public event Action<Vector3> RifleFired;
    public event Action RifleMagazineChanged;
    public int LoadedRifleRounds { get; private set; }

    private PlayerController player;
    private InventorySystem inventory;
    private float nextRifleShot;
    private float reloadEndsAt;
    private EquipmentItemData reloadingRifle;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        inventory = GetComponent<InventorySystem>();
        if (inventory) inventory.onInventoryRemove += OnInventoryRemoved;
        if (!playerCamera)
            playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        if (reloadingRifle) UpdateReload();

        if (Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked &&
            !CraftingMenu.IsOpen &&
            (!player || (player.isActiveAndEnabled && !player.IsReadingBook)))
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                StartReload(GetHeldRifle());
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Attack();
        }
    }

    void Attack()
    {
        if (playerCamera == null)
            return;

        var held = GetComponent<EquipmentVisuals>();

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (held && held.Held == EquipmentVisuals.HeldItem.Rifle)
        {
            FireRifle(ray);
            return;
        }

        if (Physics.Raycast(ray, out RaycastHit hit, attackRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            // fruit tree harvesting
            var tree = hit.collider.GetComponentInParent<FruitTree>();

            if (tree)
            {
                var crafting = GetComponent<CraftingSystem>();

                if (held &&
                    held.Held == EquipmentVisuals.HeldItem.Pickaxe &&
                    crafting && crafting.PickaxeTier > 0)
                {
                    tree.Strike();
                }

                return;
            }
            //enemy detection
            if (hit.collider.CompareTag("Enemy") ||
                hit.collider.transform.root.CompareTag("Enemy"))
            {
                EnemyHealth enemy =
                    hit.collider.GetComponentInParent<EnemyHealth>();

                if (enemy != null)
                {
                    // Crafting (AI-generated, owner: Shuayb, see README):
                    // use the best crafted sword, or punch damage if none.
                    var crafting = GetComponent<CraftingSystem>();
                    float damage = crafting ? crafting.GetMeleeDamage(attackDamage) : attackDamage;
                    enemy.TakeDamage(damage);
                    Debug.Log("Hit enemy! Damage: " + damage);
                }
            }
        }
    }

    private void FireRifle(Ray ray)
    {
        if (!inventory || reloadingRifle || Time.time < nextRifleShot) return;
        var rifle = GetHeldRifle();
        if (!rifle || !rifle.ammunition) return;

        if (LoadedRifleRounds == 0)
        {
            StartReload(rifle);
            return;
        }

        SetLoadedRounds(LoadedRifleRounds - 1);
        nextRifleShot = Time.time + rifleShotInterval;
        Vector3 destination = ray.GetPoint(rifleRange);
        if (Physics.Raycast(ray, out var hit, rifleRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            destination = hit.point;
            var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy) enemy.TakeDamage(rifle.damage);
        }
        RifleFired?.Invoke(destination);
    }

    private EquipmentItemData GetHeldRifle()
    {
        var held = GetComponent<EquipmentVisuals>();
        if (!held || held.Held != EquipmentVisuals.HeldItem.Rifle) return null;
        var crafting = GetComponent<CraftingSystem>();
        return crafting ? crafting.CurrentRifle : null;
    }

    private void StartReload(EquipmentItemData rifle)
    {
        if (!inventory || !rifle || !rifle.ammunition || reloadingRifle ||
            LoadedRifleRounds >= rifle.magazineCapacity) return;

        bool hasAmmo = inventory.ContainsItem(rifle.ammunition);
        if (hasAmmo)
        {
            reloadingRifle = rifle;
            reloadEndsAt = Time.time + rifleReloadSeconds;
        }
        if (TryGetComponent<CraftingMenu>(out var menu))
            menu.ShowMessage(hasAmmo ? "Reloading" : "Out of rifle ammo");
    }

    private void UpdateReload()
    {
        var rifle = reloadingRifle;
        if (GetHeldRifle() != rifle || (player && !player.isActiveAndEnabled))
        {
            reloadingRifle = null;
            return;
        }
        if (Time.time < reloadEndsAt) return;

        reloadingRifle = null;
        int rounds = Mathf.Min(rifle.magazineCapacity - LoadedRifleRounds, inventory.CountItem(rifle.ammunition));
        if (rounds > 0 && inventory.RemoveFromInventory(rifle.ammunition, rounds))
            SetLoadedRounds(LoadedRifleRounds + rounds);
    }

    private void OnInventoryRemoved()
    {
        if (LoadedRifleRounds == 0) return;
        var crafting = GetComponent<CraftingSystem>();
        var rifle = crafting ? crafting.CurrentRifle : null;
        SetLoadedRounds(rifle ? Mathf.Min(LoadedRifleRounds, rifle.magazineCapacity) : 0);
    }

    private void SetLoadedRounds(int count)
    {
        if (LoadedRifleRounds == count) return;
        LoadedRifleRounds = count;
        RifleMagazineChanged?.Invoke();
    }

    private void OnDisable() => reloadingRifle = null;

    private void OnDestroy()
    {
        if (inventory) inventory.onInventoryRemove -= OnInventoryRemoved;
    }
}
