// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Shows crafted equipment in first person:
//  - the held item (sword / pickaxe / bow) in the right hand, built from
//    simple low-poly shapes with a different look for each tier
//  - armour as a sleeve on the left arm
// Q switches between the items you own. Left click plays a swing.
[RequireComponent(typeof(CraftingSystem))]
public class EquipmentVisuals : MonoBehaviour
{
    public enum HeldItem { Fists, Sword, Pickaxe, Bow, Torch }

    [Header("Position in front of the camera")]
    [SerializeField] private Vector3 rightHandOffset = new Vector3(0.36f, -0.36f, 0.72f);
    [SerializeField] private Vector3 rightHandRotation = new Vector3(-25f, -10f, -8f);
    [SerializeField] private Vector3 pickaxeOffset = new Vector3(0.28f, -0.32f, 0.78f);
    [SerializeField] private Vector3 pickaxeRotation = new Vector3(-20f, -35f, 8f);
    [SerializeField] private Vector3 bowOffset = new Vector3(0.115f, -0.076f, 0.795f);
    [SerializeField] private Vector3 bowRotation = new Vector3(3f, -30f, -16f);
    [SerializeField] private Vector3 leftArmOffset = new Vector3(-0.42f, -0.44f, 0.5f);
    [SerializeField] private Vector3 leftArmRotation = new Vector3(-12f, 12f, 0f);

    [Header("Swing")]
    [SerializeField] private float swingSeconds = 0.25f;
    [SerializeField] private float swingAngle = 65f;

    public HeldItem Held { get; private set; } = HeldItem.Fists;

    private CraftingSystem crafting;
    private CraftingMenu menu;
    private PlayerController player;
    private Transform cameraTransform;

    private Transform rightHand, leftArm;
    private string shownHeldModel = "", shownArmour = "";
    private float swingTimer;

    // Bow animation (driven by BowShooter): 0 = resting, 1 = fully drawn.
    public float BowPull { get; set; }
    private float bowKickTimer;
    private Transform stringTop, stringBottom, nockedArrow;
    private const float BowHeight = 0.64f, BowBulge = 0.11f, MaxPull = 0.15f;

    // World position/direction of the arrow on the string (for BowShooter).
    public Vector3 NockedArrowTip => nockedArrow ? nockedArrow.TransformPoint(new Vector3(0f, 0f, 0.5f)) : transform.position;

    public void PlayBowRelease() { BowPull = 0f; bowKickTimer = 0.18f; }

    // The weapon pack FBX must sit in a folder called "Resources" so it can be
    // loaded from code (see README). Its sword/pickaxe/bow objects are found
    // by name, so they should be named Sword, Pickaxe and Bow in Blender.
    private const string PackResourceName = "LowPolyWeapons";
    private static GameObject pack;
    private static bool packChecked;

    private static Mesh cube;
    private static Shader shader;
    private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    private void Awake()
    {
        crafting = GetComponent<CraftingSystem>();
        menu = GetComponent<CraftingMenu>();
        player = GetComponent<PlayerController>();
        crafting.Crafted += OnCrafted;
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
        leftArm.localPosition = leftArmOffset;
        leftArm.localRotation = Quaternion.Euler(leftArmRotation);
    }

    private void OnDestroy()
    {
        if (crafting)
            crafting.Crafted -= OnCrafted;
    }

    // Hold whatever was just crafted, so the player sees it straight away.
    private void OnCrafted(string item)
    {
        HeldItem? kind = CategoryOf(item);
        if (kind.HasValue)
            Held = kind.Value;
    }

    private static HeldItem? CategoryOf(string item)
    {
        switch (item)
        {
            case ItemNames.ScrapSword:
            case ItemNames.IceSword:
            case ItemNames.DesertSword: return HeldItem.Sword;
            case ItemNames.ScrapPickaxe:
            case ItemNames.ReinforcedPickaxe:
            case ItemNames.HardenedPickaxe: return HeldItem.Pickaxe;
            case ItemNames.Bow: return HeldItem.Bow;
            case ItemNames.Torch: return HeldItem.Torch;
            default: return null;
        }
    }

    private bool Owns(HeldItem kind)
    {
        switch (kind)
        {
            case HeldItem.Sword: return crafting.CurrentSword != null;
            case HeldItem.Pickaxe: return crafting.PickaxeTier > 0;
            case HeldItem.Bow: return crafting.HasItem(ItemNames.Bow);
            case HeldItem.Torch: return crafting.HasItem(ItemNames.Torch);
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

        if (CanAct && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
            swingTimer <= 0f && Held != HeldItem.Bow && Held != HeldItem.Torch)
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
            next = (HeldItem)(((int)next + 1) % 5);
        } while (!Owns(next) && next != start);

        if (next == start)
            return;

        Held = next;
        if (menu)
            menu.ShowMessage("Holding: " + (CurrentModelName() ?? "Fists"));
    }

    private string CurrentModelName()
    {
        switch (Held)
        {
            case HeldItem.Sword: return crafting.CurrentSword;
            case HeldItem.Pickaxe: return CraftingSystem.PickaxeName(crafting.PickaxeTier);
            case HeldItem.Bow: return ItemNames.Bow;
            case HeldItem.Torch: return ItemNames.Torch;
            default: return null;
        }
    }

    private void RefreshModels()
    {
        string heldModel = CurrentModelName() ?? "";
        if (Held == HeldItem.Bow && crafting.HasItem(ItemNames.Arrow))
            heldModel += "+arrow";
        if (heldModel != shownHeldModel)
        {
            shownHeldModel = heldModel;
            Clear(rightHand);
            stringTop = stringBottom = nockedArrow = null;
            BuildHeldItem(heldModel);
        }

        string armour = crafting.CurrentArmour ?? "";
        if (armour != shownArmour)
        {
            shownArmour = armour;
            Clear(leftArm);
            BuildArmourSleeve(armour);
        }
    }

    private void AnimateSwing()
    {
        float swing = 0f;
        if (swingTimer > 0f)
        {
            swingTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(swingTimer / swingSeconds);
            swing = Mathf.Sin(t * Mathf.PI) * swingAngle;
        }

        Vector3 offset = rightHandOffset, rotation = rightHandRotation;
        if (Held == HeldItem.Torch) { offset = new Vector3(0.34f, -0.32f, 0.65f); rotation = new Vector3(-8f, 0f, -8f); }
        if (Held == HeldItem.Pickaxe) { offset = pickaxeOffset; rotation = pickaxeRotation; }
        if (Held == HeldItem.Bow) { offset = bowOffset; rotation = bowRotation; }

        // Small backwards kick when an arrow is released.
        if (bowKickTimer > 0f)
        {
            bowKickTimer -= Time.deltaTime;
            offset += new Vector3(0f, 0.01f, -0.05f) * Mathf.Sin(Mathf.Clamp01(bowKickTimer / 0.18f) * Mathf.PI);
        }

        rightHand.localPosition = offset;
        rightHand.localRotation = Quaternion.Euler(rotation) * Quaternion.Euler(swing, 0f, 0f);
        UpdateBowString();
    }

    // ------------------------------------------------------------------ models

    private void BuildHeldItem(string item)
    {
        if (string.IsNullOrEmpty(item))
            return;

        Color wood = new Color(0.36f, 0.23f, 0.12f);
        Color skin = new Color(0.86f, 0.68f, 0.55f);

        // A small leather-gloved fist wrapped around the handle.
        Color glove = new Color(0.32f, 0.22f, 0.15f);
        Part(rightHand, glove, new Vector3(0f, 0.01f, 0f), new Vector3(0.065f, 0.075f, 0.065f));
        Part(rightHand, skin * 0.9f, new Vector3(0f, -0.045f, 0f), new Vector3(0.055f, 0.04f, 0.055f)); // wrist

        switch (item)
        {
            case ItemNames.Torch:
                BuildTorch();
                break;
            // Each case tries the imported model first, then falls back to blocks.
            case ItemNames.ScrapSword:
                if (!TryPackModel("sword", new Color(0.55f, 0.5f, 0.46f), Color.black, 0.62f, 0.12f))
                    Sword(new Color(0.48f, 0.45f, 0.42f), new Color(0.5f, 0.3f, 0.17f), Color.black, wood);
                break;
            case ItemNames.IceSword:
                if (!TryPackModel("sword", new Color(0.66f, 0.84f, 0.95f), new Color(0.04f, 0.1f, 0.16f), 0.66f, 0.12f))
                    Sword(new Color(0.62f, 0.86f, 1f), new Color(0.85f, 0.93f, 1f), new Color(0.15f, 0.4f, 0.65f), wood);
                break;
            case ItemNames.DesertSword:
                if (!TryPackModel("sword", new Color(0.9f, 0.73f, 0.38f), new Color(0.1f, 0.06f, 0.01f), 0.7f, 0.12f))
                    Sword(new Color(0.93f, 0.74f, 0.36f), new Color(0.55f, 0.35f, 0.14f), new Color(0.35f, 0.22f, 0.05f), wood);
                break;
            // Pickaxes are hand-built (the pack's pickaxe is rotated differently
            // inside the file and showed up huge and sideways).
            case ItemNames.ScrapPickaxe:
                Pickaxe(new Color(0.5f, 0.47f, 0.44f), new Color(0.45f, 0.27f, 0.15f), Color.black);
                break;
            case ItemNames.ReinforcedPickaxe:
                Pickaxe(new Color(0.62f, 0.77f, 0.9f), new Color(0.82f, 0.9f, 0.98f), new Color(0.03f, 0.08f, 0.13f));
                break;
            case ItemNames.HardenedPickaxe:
                Pickaxe(new Color(0.27f, 0.25f, 0.26f), new Color(0.92f, 0.73f, 0.35f), new Color(0.08f, 0.05f, 0.01f));
                break;
            case ItemNames.Bow:
                // Hand-built: the pack's bow is a flat plank and doesn't read well.
                Bow();
                break;
        }
    }

    private void BuildTorch()
    {
        var prefab = Resources.Load<GameObject>("HeldTorch");
        if (!prefab) return;
        var torch = Instantiate(prefab, rightHand, false);
        torch.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        foreach (var collider in torch.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        var lightObject = new GameObject("Torch Light");
        lightObject.transform.SetParent(torch.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.58f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.64f, 0.28f);
        light.range = 10f;
        light.intensity = 2f;
    }
    private void Sword(Color blade, Color guard, Color glow, Color handle)
    {
        Part(rightHand, handle, new Vector3(0f, 0.06f, 0f), new Vector3(0.035f, 0.2f, 0.035f));
        Part(rightHand, guard, new Vector3(0f, 0.17f, 0f), new Vector3(0.17f, 0.03f, 0.05f));
        Part(rightHand, blade, new Vector3(0f, 0.44f, 0f), new Vector3(0.055f, 0.52f, 0.014f), glow);
        Part(rightHand, blade, new Vector3(0f, 0.7f, 0f), new Vector3(0.039f, 0.039f, 0.014f), glow,
            Quaternion.Euler(0f, 0f, 45f));
        Part(rightHand, guard, new Vector3(0f, -0.05f, 0f), new Vector3(0.05f, 0.04f, 0.05f)); // pommel
    }

    private void Pickaxe(Color head, Color socket, Color glow)
    {
        Color wood = new Color(0.45f, 0.29f, 0.15f);
        Color leather = new Color(0.22f, 0.15f, 0.1f);

        // Tapered wooden handle with a wrapped leather grip.
        Part(rightHand, wood * 0.85f, new Vector3(0f, 0.06f, 0f), new Vector3(0.042f, 0.26f, 0.042f));
        Part(rightHand, wood, new Vector3(0f, 0.31f, 0f), new Vector3(0.036f, 0.28f, 0.036f));
        Part(rightHand, leather, Vector3.zero, new Vector3(0.05f, 0.12f, 0.05f));
        Part(rightHand, leather * 0.8f, new Vector3(0f, 0.065f, 0f), new Vector3(0.052f, 0.012f, 0.052f));

        // Metal collar holding the head on.
        Part(rightHand, socket, new Vector3(0f, 0.47f, 0f), new Vector3(0.07f, 0.09f, 0.07f));
        Part(rightHand, socket, new Vector3(0f, 0.525f, 0f), new Vector3(0.075f, 0.02f, 0.075f));

        // Crescent-shaped pick head: thick in the middle, curving down to two points.
        const int segments = 12;
        const float halfWidth = 0.23f, droop = 0.11f, headY = 0.49f;
        Vector3 Point(float t) => new Vector3(t * halfWidth, headY - droop * t * t, 0f);
        for (int i = 0; i < segments; i++)
        {
            float t0 = -1f + 2f * i / segments, t1 = -1f + 2f * (i + 1) / segments;
            Vector3 a = Point(t0), b = Point(t1);
            float taper = 1f - Mathf.Abs((t0 + t1) * 0.5f);   // 1 in the middle, ~0 at the points
            Part(rightHand, head, (a + b) * 0.5f,
                new Vector3(Vector3.Distance(a, b) * 1.15f,
                    Mathf.Lerp(0.014f, 0.062f, Mathf.Pow(taper, 0.8f)),
                    Mathf.Lerp(0.018f, 0.05f, taper)),
                glow, Quaternion.FromToRotation(Vector3.right, b - a));
        }
    }

    // Bow limb shape with the grip at the origin: limbs curve forward (+Z),
    // the string runs between the tips behind the grip.
    private static Vector3 BowPoint(float t) =>
        new Vector3(0f, t * BowHeight * 0.5f,
            BowBulge * (1f - t * t) * 0.9f + BowBulge * 0.1f * (1f - Mathf.Abs(t)) - BowBulge);

    private void Bow()
    {
        Color wood = new Color(0.47f, 0.29f, 0.14f);
        Color darkWood = new Color(0.36f, 0.22f, 0.11f);
        Color leather = new Color(0.22f, 0.15f, 0.1f);
        Color stringColour = new Color(0.92f, 0.9f, 0.82f);

        const int segments = 14;
        for (int i = 0; i < segments; i++)
        {
            float t0 = -1f + 2f * i / segments, t1 = -1f + 2f * (i + 1) / segments;
            Vector3 a = BowPoint(t0), b = BowPoint(t1);
            float thickness = 0.036f - 0.02f * Mathf.Abs((t0 + t1) * 0.5f);
            Part(rightHand, i % 2 == 0 ? wood : darkWood, (a + b) * 0.5f,
                new Vector3(thickness * 0.9f, Vector3.Distance(a, b) * 1.1f, thickness * 1.25f), default,
                Quaternion.FromToRotation(Vector3.up, b - a));
        }

        // Leather grip, tip caps, and the Rusted Power Core on the side.
        Part(rightHand, leather, Vector3.zero, new Vector3(0.04f, 0.11f, 0.048f));
        Part(rightHand, new Color(0.85f, 0.42f, 0.15f), new Vector3(0.024f, 0f, 0f),
            new Vector3(0.012f, 0.03f, 0.03f), new Color(0.3f, 0.1f, 0.02f));
        Part(rightHand, darkWood, BowPoint(1f), new Vector3(0.022f, 0.03f, 0.022f));
        Part(rightHand, darkWood, BowPoint(-1f), new Vector3(0.022f, 0.03f, 0.022f));

        // String in two halves so it can be pulled back to a point.
        stringTop = Part(rightHand, stringColour, Vector3.zero, Vector3.one * 0.004f);
        stringBottom = Part(rightHand, stringColour, Vector3.zero, Vector3.one * 0.004f);

        // The arrow resting on the string, if the player has any.
        nockedArrow = null;
        if (crafting.HasItem(ItemNames.Arrow))
        {
            nockedArrow = new GameObject("Nocked Arrow").transform;
            nockedArrow.SetParent(rightHand, false);
            BuildArrow(nockedArrow);
        }
        UpdateBowString();
    }

    // Moves the string halves and nocked arrow to match BowPull.
    private void UpdateBowString()
    {
        if (!stringTop || !stringBottom)
            return;

        Vector3 nock = new Vector3(0f, 0f, -BowBulge - Mathf.Clamp01(BowPull) * MaxPull);
        PlaceString(stringTop, BowPoint(1f), nock);
        PlaceString(stringBottom, BowPoint(-1f), nock);
        if (nockedArrow)
            nockedArrow.localPosition = nock + new Vector3(0.012f, 0f, 0f);
    }

    private static void PlaceString(Transform piece, Vector3 tip, Vector3 nock)
    {
        piece.localPosition = (tip + nock) * 0.5f;
        piece.localRotation = Quaternion.FromToRotation(Vector3.up, tip - nock);
        piece.localScale = new Vector3(0.004f, Vector3.Distance(tip, nock), 0.004f);
    }

    // Builds an arrow pointing along +Z (shared with ArrowProjectile).
    public static void BuildArrow(Transform parent)
    {
        Color shaft = new Color(0.55f, 0.38f, 0.2f);
        Color tip = new Color(0.45f, 0.45f, 0.48f);
        Color feather = new Color(0.92f, 0.92f, 0.9f);
        Part(parent, shaft, new Vector3(0f, 0f, 0.22f), new Vector3(0.008f, 0.008f, 0.5f));
        Part(parent, tip, new Vector3(0f, 0f, 0.48f), new Vector3(0.022f, 0.006f, 0.04f), default,
            Quaternion.Euler(0f, 45f, 0f));
        Part(parent, feather, new Vector3(0f, 0.008f, 0.0f), new Vector3(0.002f, 0.018f, 0.07f));
        Part(parent, new Color(0.85f, 0.3f, 0.25f), new Vector3(-0.008f, -0.004f, 0.0f), new Vector3(0.018f, 0.002f, 0.07f),
            default, Quaternion.Euler(0f, 0f, -30f));
    }

    private void BuildArmourSleeve(string armour)
    {
        Color sleeve, band;
        switch (armour)
        {
            case ItemNames.BasicArmour: sleeve = new Color(0.84f, 0.8f, 0.7f); band = new Color(0.48f, 0.45f, 0.42f); break;
            case ItemNames.WinterArmour: sleeve = new Color(0.96f, 0.97f, 1f); band = new Color(0.55f, 0.78f, 0.95f); break;
            case ItemNames.DesertArmour: sleeve = new Color(0.82f, 0.66f, 0.42f); band = new Color(0.55f, 0.35f, 0.14f); break;
            default: return;
        }

        Part(leftArm, sleeve, new Vector3(0f, 0f, -0.12f), new Vector3(0.13f, 0.13f, 0.42f));
        Part(leftArm, band, new Vector3(0f, 0f, 0.08f), new Vector3(0.145f, 0.145f, 0.05f));
        Part(leftArm, band, new Vector3(0f, 0f, -0.25f), new Vector3(0.145f, 0.145f, 0.05f));
        Part(leftArm, new Color(0.32f, 0.22f, 0.15f), new Vector3(0f, 0f, 0.14f), new Vector3(0.085f, 0.085f, 0.085f)); // gloved fist
    }

    // ------------------------------------------------------ imported models

    // Finds a mesh in the weapon pack whose object name contains the keyword.
    private static Mesh FindPackMesh(string keyword)
    {
        if (!packChecked)
        {
            packChecked = true;
            pack = Resources.Load<GameObject>(PackResourceName);
            if (!pack)
                Debug.Log($"EquipmentVisuals: '{PackResourceName}' not found in a Resources folder, using block models.");
        }
        if (!pack)
            return null;

        foreach (var filter in pack.GetComponentsInChildren<MeshFilter>(true))
            if (filter.sharedMesh && filter.name.ToLowerInvariant().Contains(keyword))
                return filter.sharedMesh;

        var names = new List<string>();
        foreach (var filter in pack.GetComponentsInChildren<MeshFilter>(true))
            names.Add(filter.name);
        Debug.LogWarning($"EquipmentVisuals: no object containing '{keyword}' in {PackResourceName}. " +
            "Objects found: " + string.Join(", ", names) + ". Rename it in Blender and re-export.");
        return null;
    }

    // Every weapon stood upright in the Blender file, so they all share one
    // "up" axis. The sword is long and thin, so its longest side tells us
    // which axis that is. Falls back to this mesh's own longest side.
    private static int? uprightAxis;

    private static int UprightAxis(Mesh mesh)
    {
        if (!uprightAxis.HasValue)
        {
            Mesh reference = FindPackMesh("sword");
            if (reference)
                uprightAxis = LongestAxis(reference.bounds.size);
        }
        return uprightAxis ?? LongestAxis(mesh.bounds.size);
    }

    private static int LongestAxis(Vector3 size)
    {
        int longest = 0;
        for (int i = 1; i < 3; i++)
            if (size[i] > size[longest]) longest = i;
        return longest;
    }

    // Places an imported mesh in the hand: its longest side points up, its
    // second-longest side points sideways, it is scaled to 'length' metres and
    // held at 'grip' (0 = bottom end, 1 = top end). Tinted with the tier colour.
    private bool TryPackModel(string keyword, Color colour, Color glow, float length, float grip)
    {
        Mesh mesh = FindPackMesh(keyword);
        if (!mesh)
            return false;

        Bounds bounds = mesh.bounds;
        Vector3 size = bounds.size;
        int longest = UprightAxis(mesh);
        int second = longest == 0 ? 1 : 0;
        for (int i = 0; i < 3; i++)
            if (i != longest && size[i] > size[second]) second = i;

        // Models are usually built standing on their origin, so the end
        // furthest from the origin is the top (blade tip / pick head).
        float direction = bounds.center[longest] < 0f ? -1f : 1f;
        Vector3 longAxis = Vector3.zero;
        longAxis[longest] = direction;
        Vector3 sideAxis = Vector3.zero;
        sideAxis[second] = 1f;

        Quaternion upright = Quaternion.FromToRotation(longAxis, Vector3.up);
        Vector3 side = upright * sideAxis;
        side.y = 0f;
        Quaternion turn = side.sqrMagnitude > 1e-6f
            ? Quaternion.AngleAxis(Vector3.SignedAngle(side, Vector3.right, Vector3.up), Vector3.up)
            : Quaternion.identity;
        Quaternion rotation = turn * upright;

        float scale = length / Mathf.Max(0.0001f, size[longest]);
        Vector3 gripPoint = bounds.center;
        float bottom = direction > 0f ? bounds.min[longest] : bounds.max[longest];
        gripPoint[longest] = bottom + direction * grip * size[longest];

        var model = new GameObject(keyword + " model");
        model.transform.SetParent(rightHand, false);
        model.transform.localRotation = rotation;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = -(rotation * (gripPoint * scale));
        model.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = model.AddComponent<MeshRenderer>();
        var shared = new Material[Mathf.Max(1, mesh.subMeshCount)];
        for (int i = 0; i < shared.Length; i++)
            shared[i] = GetMaterial(colour, glow);
        renderer.sharedMaterials = shared;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return true;
    }

    // ----------------------------------------------------------------- helpers

    private static Transform Part(Transform parent, Color colour, Vector3 position, Vector3 size,
        Color glow = default, Quaternion? rotation = null)
    {
        if (!cube)
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        var part = new GameObject("Part");
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation ?? Quaternion.identity;
        part.transform.localScale = size;
        part.AddComponent<MeshFilter>().sharedMesh = cube;

        // No collider: the held item must never block raycasts for attacking or interacting.
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial(colour, glow);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return part.transform;
    }

    private static Material GetMaterial(Color colour, Color glow)
    {
        // Cache by colour+glow so each tier only creates its materials once.
        Color key = new Color(colour.r + glow.r * 10f, colour.g + glow.g * 10f, colour.b + glow.b * 10f, 1f);
        if (materials.TryGetValue(key, out Material existing) && existing)
            return existing;

        if (!shader)
            shader = Shader.Find("Standard");

        var material = new Material(shader) { color = colour };
        material.SetFloat("_Glossiness", 0.25f);
        if (glow != default && glow != Color.black)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow);
        }
        materials[key] = material;
        return material;
    }

    private static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }
}
