using UnityEngine;

public class PortalInteraction : MonoBehaviour, IInteractable
{
    public enum Gem { None, Forest, Snow, Desert, Volcano }

    [SerializeField] private Transform viewer;
    [SerializeField] private Renderer[] geometry;
    [SerializeField] private Terrain island;
    [SerializeField] private Renderer islandBeacon;
    [SerializeField] private Gem requiredGem;
    private Transform glow;
    private PortalTeleport teleporter;
    private Collider teleportTrigger;

    public bool IsActivated { get; private set; }
    public Vector3 InteractionMarkerPosition => transform.TransformPoint(new Vector3(0f, 1.15f, -.4f));
    private ItemData GemItem => ItemCatalog.Current ? ItemCatalog.Current.FindItem(requiredGem + " Gem") : null;
    private string GemName => GemItem ? GemItem.itemName : requiredGem + " Gem";
    private ItemData ShardItem => ItemCatalog.Current ? ItemCatalog.Current.FindItem(requiredGem + " Crystal Shard") : null;
    private bool UsesShards => requiredGem != Gem.None && requiredGem != Gem.Forest;
    private bool HasDestination => teleporter && teleporter.destination;
    private const int ShardsPerGem = 3;

    private void Awake()
    {
        glow = transform.Find("Portal Glow");
        teleporter = GetComponentInChildren<PortalTeleport>(true);
        teleportTrigger = teleporter ? teleporter.GetComponent<Collider>() : null;
        SetActivation(false);
    }

    private void Start()
    {
        if (!islandBeacon)
            return;

        var appearance = new MaterialPropertyBlock();
        islandBeacon.GetPropertyBlock(appearance);
        appearance.SetFloat("_Vertical", 1f);
        appearance.SetFloat("_Range", 245f);
        appearance.SetFloat("_Intensity", 1.4f);
        islandBeacon.SetPropertyBlock(appearance);
        var frame = GetComponent<MeshFilter>();
        if (frame && frame.sharedMesh)
        {
            var position = islandBeacon.transform.localPosition;
            position.y = frame.sharedMesh.bounds.max.y + .38f + islandBeacon.transform.localScale.y * .5f;
            islandBeacon.transform.localPosition = position;
        }
        islandBeacon.enabled = IsActivated;
    }

    public float GetApproachDistanceSquared(Vector3 playerPosition)
    {
        if (!isActiveAndEnabled || transform.InverseTransformPoint(playerPosition).z > .35f)
            return float.PositiveInfinity;

        Vector3 approach = transform.TransformPoint(new Vector3(0f, .75f, -.35f));
        return (playerPosition - approach).sqrMagnitude;
    }

    public bool CanInteract(PlayerInteractor player, out string prompt)
    {
        const float range = 2f;
        prompt = null;
        if (IsActivated || GetApproachDistanceSquared(player.transform.position) >= range * range)
            return false;

        var inventory = player.Inventory;
        prompt = GetInteractionPrompt(inventory);
        return requiredGem == Gem.None || (HasDestination && inventory &&
            (inventory.CountItem(GemItem) > 0 || (UsesShards && inventory.CountItem(ShardItem) >= ShardsPerGem)));
    }

    public bool Interact(PlayerInteractor player) =>
        CanInteract(player, out _) && TryActivate(player.Inventory);

    public string GetInteractionPrompt(InventorySystem inventory)
    {
        if (IsActivated)
            return null;

        if (requiredGem != Gem.None)
        {
            bool hasGem = inventory && inventory.CountItem(GemItem) > 0;
            int shards = UsesShards && inventory ? inventory.CountItem(ShardItem) : 0;
            if (!hasGem && shards < ShardsPerGem)
                return UsesShards
                    ? $"[E] Portal locked. Missing {GemName} ({shards}/{ShardsPerGem} shards)"
                    : $"[E] Portal locked. Missing {GemName}";

            if (!HasDestination)
                return "Portal locked. Destination unavailable";
            if (!hasGem)
                return $"[E] Craft and use {GemName}";
        }
        return requiredGem == Gem.None ? "[E] Activate portal" : $"[E] Use {GemName}";
    }

    public bool TryActivate(InventorySystem inventory)
    {
        if (IsActivated)
            return true;

        if (requiredGem != Gem.None && (!HasDestination || !inventory ||
            (!inventory.RemoveFromInventory(GemItem, 1) && (!UsesShards || !inventory.RemoveFromInventory(ShardItem, ShardsPerGem)))))
            return false;

        SetActivation(true);
        if (HasDestination)
        {
            var returnPortal = teleporter.destination.GetComponentInParent<PortalInteraction>();
            if (returnPortal && !returnPortal.IsActivated)
                returnPortal.SetActivation(true);
        }
        return true;
    }

    private void SetActivation(bool active)
    {
        IsActivated = active;
        if (glow)
            glow.gameObject.SetActive(active);
        if (teleportTrigger)
            teleportTrigger.enabled = active;
        if (islandBeacon)
            islandBeacon.enabled = active;

        if (geometry == null)
            return;

        var appearance = new MaterialPropertyBlock();
        foreach (var part in geometry)
        {
            if (!part)
                continue;

            var materials = part.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (!material || !material.HasProperty("_EmissionColor"))
                    continue;

                part.GetPropertyBlock(appearance, i);
                appearance.SetColor("_EmissionColor", active ? material.GetColor("_EmissionColor") : Color.black);
                if (part.transform == transform && i == 1 && material.HasProperty("_Color"))
                {
                    Color tint = material.color;
                    appearance.SetColor("_Color", active ? tint : new Color(tint.r * .28f, tint.g * .28f, tint.b * .28f, tint.a));
                }
                part.SetPropertyBlock(appearance, i);
            }
        }
    }

    private void LateUpdate()
    {
        if (!viewer || geometry == null)
            return;

        bool useFogLimit = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear;
        float rangeSquared = RenderSettings.fogEndDistance * RenderSettings.fogEndDistance;
        foreach (var part in geometry)
            if (part)
                part.forceRenderingOff = useFogLimit && part.bounds.SqrDistance(viewer.position) > rangeSquared;

        if (islandBeacon && island)
        {
            Vector3 offset = viewer.position - island.transform.position;
            Vector3 size = island.terrainData.size;
            islandBeacon.forceRenderingOff = offset.x < 0 || offset.x > size.x || offset.z < 0 || offset.z > size.z;
        }
    }

    private void OnDisable()
    {
        if (islandBeacon)
            islandBeacon.forceRenderingOff = true;

        if (geometry == null)
            return;
        foreach (var part in geometry)
            if (part)
                part.forceRenderingOff = false;
    }
}
