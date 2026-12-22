// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Tab opens the combined crafting and inventory prefab.
[RequireComponent(typeof(CraftingSystem))]
public class CraftingMenu : MonoBehaviour
{
    // PlayerController reads this so a mouse click on a Craft button
    // doesn't re-lock the cursor.
    public static bool IsOpen { get; private set; }

    [SerializeField] private float messageSeconds = 2.5f;

    private CraftingSystem crafting;
    private InventorySystem inventory;
    private PlayerSurvival survival;
    private PlayerController player;

    private CraftingInventoryView view;
    private GameObject ownedEventSystem;
    private string message;
    private float messageUntil;

    private GUIStyle hintStyle;

    private void Awake()
    {
        crafting = GetComponent<CraftingSystem>();
        inventory = GetComponent<InventorySystem>();
        survival = GetComponent<PlayerSurvival>();
        player = GetComponent<PlayerController>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.tabKey.wasPressedThisFrame)
        {
            if (IsOpen) Close(true);
            else if (CanOpen()) Open();
        }
        else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close(true);
        }

        // Close automatically if the player dies or the game pauses.
        if (IsOpen && !CanStayOpen())
            Close(false);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Testing shortcut: most materials aren't in the world yet.
        if (keyboard.f9Key.wasPressedThisFrame)
            GiveTestMaterials();
#endif
    }

    private bool CanStayOpen()
    {
        return Time.timeScale > 0f && (!survival || !survival.IsDead) &&
            (!player || (player.isActiveAndEnabled && !player.IsReadingBook));
    }

    private bool CanOpen() => CanStayOpen() && (!player || !player.IsUsingConsumablesWheel);

    private void Open()
    {
        if (!view)
        {
            var prefab = Resources.Load<CraftingInventoryView>("Crafting Inventory");
            if (!prefab)
            {
                ShowMessage("Crafting screen unavailable");
                return;
            }

            if (!EventSystem.current)
                ownedEventSystem = new GameObject("Crafting Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));

            view = Instantiate(prefab);
            view.Bind(inventory, crafting, () => Close(true), ShowMessage);
        }
        view.gameObject.SetActive(true);
        view.Refresh();
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close(bool relockCursor)
    {
        IsOpen = false;
        if (view) view.gameObject.SetActive(false);
        if (relockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnDisable()
    {
        if (IsOpen)
            Close(false);
    }

    private void OnDestroy()
    {
        if (view) Destroy(view.gameObject);
        if (ownedEventSystem) Destroy(ownedEventSystem);
    }

    public void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + messageSeconds;
    }

    // ---------------------------------------------------------------------- UI

    private void OnGUI()
    {
        if (!crafting || !inventory)
            return;

        if (hintStyle == null)
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };

        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 600f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (!IsOpen && CanStayOpen())
            GUI.Label(new Rect(12f, height - 92f, 640f, 22f), "[Tab] Crafting & Inventory    [Q] Switch item    [F] Eat    [Hold X] Consumables", hintStyle);

        if (!string.IsNullOrEmpty(message) && Time.unscaledTime < messageUntil)
        {
            float w = hintStyle.CalcSize(new GUIContent(message)).x + 28f;
            var area = new Rect((width - w) / 2f, height * 0.22f, w, 32f);
            Fill(area, new Color(0.05f, 0.05f, 0.04f, 0.86f));
            GUI.Label(area, message, hintStyle);
        }

        GUI.matrix = previous;
    }

    private static void Fill(Rect area, Color colour)
    {
        Color previous = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // F9 fills the resource stacks to their ItemData limits in one press.
    private void GiveTestMaterials()
    {
        var catalog = ItemCatalog.Current;
        if (!catalog)
        {
            ShowMessage("Item catalog unavailable");
            return;
        }

        var medicalSupplies = catalog.FindItem(ItemNames.MedicalSupplies);
        var resources = catalog.Items
            .Where(item => item && (item.itemCategory == ItemData.ItemCategories.Resource || item == medicalSupplies))
            .Distinct()
            .ToArray();
        ShowMessage(inventory.FillTestStacks(resources)
            ? $"Maxed out {resources.Length} resource stacks"
            : "Could not fill resource stacks");
    }
#endif
}
