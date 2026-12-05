// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using UnityEngine;

// A flying arrow: moves with gravity, checks what it passed through each
// frame, damages the first enemy it hits, and sticks into anything else.
public class ArrowProjectile : MonoBehaviour
{
    private Vector3 velocity;
    private float damage;
    private Transform shooter;
    private bool stuck;

    public static void Fire(Vector3 position, Vector3 velocity, float damage, Transform shooter)
    {
        var go = new GameObject("Arrow");
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
        EquipmentVisuals.BuildArrow(go.transform);
        var arrow = go.AddComponent<ArrowProjectile>();
        arrow.velocity = velocity;
        arrow.damage = damage;
        arrow.shooter = shooter;
        Destroy(go, 8f);
    }

    private void Update()
    {
        if (stuck)
            return;

        velocity += Physics.gravity * 0.35f * Time.deltaTime;   // gentle drop
        Vector3 step = velocity * Time.deltaTime;

        var hits = Physics.RaycastAll(transform.position, step.normalized, step.magnitude + 0.45f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (shooter && hit.transform.IsChildOf(shooter))
                continue;   // don't hit the player who fired it

            var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy)
            {
                enemy.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            // Stick into the ground / tree / rock.
            transform.position = hit.point - step.normalized * 0.4f;
            stuck = true;
            Destroy(gameObject, 4f);
            return;
        }

        transform.position += step;
        if (velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(velocity);
    }
}
