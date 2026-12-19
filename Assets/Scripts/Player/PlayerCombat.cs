
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public Camera playerCamera;
    public float attackRange = 2f;
    public float attackDamage = 25f;
    private PlayerController player;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        if (!playerCamera)
            playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        if (Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked &&
            !CraftingMenu.IsOpen &&
            (!player || (player.isActiveAndEnabled && !player.IsReadingBook)) &&
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Attack();
        }
    }

    void Attack()
    {
        if (playerCamera == null)
            return;

        // Crafting (AI-generated, owner: Shuayb, see README): the bow shoots
        // arrows instead (BowShooter), so don't also punch.
        var held = GetComponent<EquipmentVisuals>();
        if (held && held.Held == EquipmentVisuals.HeldItem.Bow)
            return;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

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
}
