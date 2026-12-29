using System.Collections;
using TMPro;
using UnityEngine;

public sealed class RifleView : MonoBehaviour
{
    [SerializeField] private Transform muzzle;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject ammoHudPrefab;
    [SerializeField, Min(1f)] private float bulletSpeed = 150f;
    [SerializeField, Min(.1f)] private float tracerLength = 4f;
    [SerializeField] private Color rifleTracer = new(1f, .78f, .38f);
    [SerializeField] private Color iceTracer = new(.32f, .75f, 1f);
    [SerializeField] private Color desertTracer = new(1f, .42f, .16f);

    private InventorySystem inventory;
    private PlayerCombat combat;
    private ItemData ammunition;
    private GameObject ammoHud;
    private TMP_Text ammoLabel;
    private Color tracerColor;

    public void Bind(InventorySystem source, PlayerCombat playerCombat, EquipmentItemData rifle)
    {
        if (rifle.item3DMaterial)
            GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = rifle.item3DMaterial;

        inventory = source;
        combat = playerCombat;
        ammunition = rifle.ammunition;
        tracerColor = rifle.tier switch { 2 => iceTracer, 3 => desertTracer, _ => rifleTracer };
        ammoHud = Instantiate(ammoHudPrefab);
        ammoLabel = ammoHud.GetComponentInChildren<TMP_Text>();
        inventory.onInventoryAdd += RefreshAmmo;
        inventory.onInventoryRemove += RefreshAmmo;
        if (combat) combat.RifleMagazineChanged += RefreshAmmo;
        RefreshAmmo();
    }

    public void PlayShot(MonoBehaviour flightHost, Vector3 destination)
    {
        Vector3 direction = destination - muzzle.position;
        if (Vector3.Dot(direction, muzzle.forward) <= 0f) return;

        Vector3 origin = muzzle.position;
        float distance = direction.magnitude;
        var bullet = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(direction));
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", tracerColor);
        properties.SetColor("_EmissionColor", tracerColor * 2f);
        bullet.GetComponent<Renderer>().SetPropertyBlock(properties);
        Destroy(bullet, distance / bulletSpeed + .25f);
        flightHost.StartCoroutine(Travel(bullet.transform, origin, direction / distance, distance, bulletSpeed, tracerLength));
    }

    private static IEnumerator Travel(Transform bullet, Vector3 origin, Vector3 direction, float distance, float speed, float length)
    {
        float start = Time.time;
        Vector3 scale = bullet.localScale;
        while (bullet)
        {
            float elapsed = Time.time - start;
            float head = Mathf.Min(distance, .35f + elapsed * speed);
            float segment = Mathf.Min(head, length);
            bullet.position = origin + direction * (head - segment * .5f);
            bullet.localScale = new Vector3(scale.x, scale.y, segment);
            if (elapsed >= distance / speed + .045f) break;
            yield return null;
        }
        if (bullet) Destroy(bullet.gameObject);
    }

    private void RefreshAmmo() =>
        ammoLabel.text = $"{(combat ? combat.LoadedRifleRounds : 0)}/{inventory.CountItem(ammunition)}";

    private void OnDisable()
    {
        if (combat) combat.RifleMagazineChanged -= RefreshAmmo;
        if (inventory)
        {
            inventory.onInventoryAdd -= RefreshAmmo;
            inventory.onInventoryRemove -= RefreshAmmo;
        }
        if (ammoHud)
        {
            ammoHud.SetActive(false);
            Destroy(ammoHud);
        }
    }
}
