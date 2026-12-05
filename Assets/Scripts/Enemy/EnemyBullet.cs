
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    private float bulletMoveSpeed = 10f;
    private float bulletLifetime = 3f;
    private Vector3 moveDirection;

    public void Initialize(float speed, float lifetime)
    {
        bulletMoveSpeed = speed;
        bulletLifetime = lifetime;
        moveDirection = transform.forward;

        Destroy(gameObject, bulletLifetime);
    }

    private void Update()
    {
        transform.position +=
            moveDirection * bulletMoveSpeed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerSurvival survival =
            other.GetComponentInParent<PlayerSurvival>();

        if (survival != null)
        {
            // Crafting (AI-generated, owner: Shuayb, see README): armour reduces damage.
            var crafting = survival.GetComponent<CraftingSystem>();
            float damage = 10f * (crafting ? crafting.DamageTakenMultiplier : 1f);
            survival.TakeDamage(damage);
            Debug.Log("PLAYER HIT! " + damage + " DAMAGE DEALT!");
            Destroy(gameObject);
            return;
        }

        if (other is TerrainCollider || other.gameObject.layer == LayerMask.NameToLayer("Obstacle") ||
            other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            Destroy(gameObject);
        }
    }
}
