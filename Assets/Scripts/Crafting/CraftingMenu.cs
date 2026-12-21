// AI-assisted (Claude Opus 5.5) - owner: Shuayb Mohamed - see README

using UnityEngine;
using UnityEngine.InputSystem;

// Tab opens/closes the crafting menu. Drawn with OnGUI (like the book and
// interaction prompts), so it needs no Canvas or prefab in the scene.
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

    private Vector2 scroll;
    private string message;
    private float messageUntil;

    private GUIStyle titleStyle, nameStyle, smallStyle, haveStyle, missingStyle, buttonStyle, hintStyle;

    private const float PanelWidth = 640f;
    private const float PanelHeight = 480f;
    private const float RowHeight = 50f;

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
            Close(false);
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

    private bool CanOpen() => CanStayOpen();

    private void Open()
    {
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close(bool relockCursor)
    {
        IsOpen = false;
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

        BuildStyles();

        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 600f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (IsOpen)
            DrawPanel(width, height);
        else if (CanStayOpen())
            GUI.Label(new Rect(12f, height - 92f, 400f, 22f), "[Tab] Crafting    [Q] Switch item    [F] Consume Food", hintStyle);

        if (!string.IsNullOrEmpty(message) && Time.unscaledTime < messageUntil)
        {
            float w = hintStyle.CalcSize(new GUIContent(message)).x + 28f;
            var area = new Rect((width - w) / 2f, height * 0.22f, w, 32f);
            Fill(area, new Color(0.05f, 0.05f, 0.04f, 0.86f));
            GUI.Label(area, message, hintStyle);
        }

        GUI.matrix = previous;
    }

    private void DrawPanel(float width, float height)
    {
        var panel = new Rect((width - PanelWidth) / 2f, (height - PanelHeight) / 2f, PanelWidth, PanelHeight);
        Fill(panel, new Color(0.08f, 0.09f, 0.11f, 0.94f));

        GUI.Label(new Rect(panel.x + 20f, panel.y + 12f, 300f, 34f), "Crafting", titleStyle);
        GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 22f), "[Tab] or [Esc] Close", smallStyle);

        // What the player currently has equipped.
        string sword = crafting.CurrentSword ?? "None";
        string armour = crafting.CurrentArmour ?? "None";
        string pickaxe = CraftingSystem.PickaxeName(crafting.PickaxeTier);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 48f, PanelWidth - 40f, 22f),
            $"Sword: {sword}    Pickaxe: {pickaxe}    Armour: {armour}", smallStyle);

        var listArea = new Rect(panel.x + 12f, panel.y + 78f, PanelWidth - 24f, PanelHeight - 90f);
        var content = new Rect(0f, 0f, listArea.width - 20f, crafting.Recipes.Count * RowHeight);
        scroll = GUI.BeginScrollView(listArea, scroll, content);

        for (int i = 0; i < crafting.Recipes.Count; i++)
            DrawRow(crafting.Recipes[i], new Rect(0f, i * RowHeight, content.width, RowHeight - 4f), i);

        GUI.EndScrollView();
    }

    private void DrawRow(CraftingRecipeOld recipeOld, Rect row, int index)
    {
        Fill(row, index % 2 == 0 ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.02f));

        string title = recipeOld.outputAmount > 1 ? $"{recipeOld.output} (x{recipeOld.outputAmount})" : recipeOld.output;
        GUI.Label(new Rect(row.x + 10f, row.y + 3f, 200f, 22f), title, nameStyle);
        GUI.Label(new Rect(row.x + 10f, row.y + 24f, 200f, 20f), recipeOld.purpose, smallStyle);

        // Ingredients: green if you have enough, red if not.
        float x = row.x + 215f;
        float lineY = row.y + 3f;
        foreach (var ingredient in recipeOld.ingredients)
        {
            int have = crafting.CountWithAlternative(ingredient);
            string label = $"{Mathf.Min(have, ingredient.amount)}/{ingredient.amount} {ingredient.item}";
            if (!string.IsNullOrEmpty(ingredient.alternative))
                label += "*";
            var style = have >= ingredient.amount ? haveStyle : missingStyle;
            float w = style.CalcSize(new GUIContent(label)).x + 4f;
            if (x + w > row.xMax - 95f && x > row.x + 215f)
            {
                // Wrap long ingredient lists onto the second line.
                x = row.x + 215f;
                lineY = row.y + 24f;
            }
            GUI.Label(new Rect(x, lineY, w, 20f), label, style);
            x += w + 10f;
        }

        string blocked = crafting.GetCraftBlockReason(recipeOld);
        bool owned = blocked == "Already owned";
        GUI.enabled = blocked == null;
        if (GUI.Button(new Rect(row.xMax - 88f, row.y + 9f, 80f, 28f), owned ? "Owned" : "Craft", buttonStyle))
        {
            crafting.TryCraft(recipeOld, out string result);
            ShowMessage(result);
        }
        GUI.enabled = true;
    }

    private void BuildStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = Color.white } };
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = false, clipping = TextClipping.Overflow, normal = { textColor = new Color(0.78f, 0.8f, 0.84f) } };
        haveStyle = new GUIStyle(smallStyle) { normal = { textColor = new Color(0.55f, 0.9f, 0.55f) } };
        missingStyle = new GUIStyle(smallStyle) { normal = { textColor = new Color(0.95f, 0.5f, 0.45f) } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
        hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
    }

    private static void Fill(Rect area, Color colour)
    {
        Color previous = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // F9 (editor/development builds only): adds enough materials to test
    // every recipe. Inventory holds 10 different items, so it adds one
    // biome's worth at a time: press repeatedly to cycle through them.
    private int testStage;

    private void GiveTestMaterials()
    {
        string[][] stages =
        {
            new[] { ItemNames.MetalScraps, ItemNames.Wood, ItemNames.Stone, ItemNames.Wool, ItemNames.RustedPowerCore, ItemNames.MedicalSupplies },
            new[] { ItemNames.IceCrystal, ItemNames.FrozenPowerCore, ItemNames.MechanicalGear, ItemNames.PolarBearHide, ItemNames.SnowShard },
            new[] { ItemNames.DesertOre, ItemNames.DesertPowerCore, ItemNames.MechanicalGear, ItemNames.CamelHide, ItemNames.DesertShard },
        };
        string[] names = { "Starting/Forest", "Snow", "Desert" };

        int skipped = 0;
        foreach (string item in stages[testStage])
            if (!inventory.AddItem(item, 5))
                skipped++;

        ShowMessage(skipped == 0
            ? $"Test materials added: {names[testStage]}"
            : $"Test materials added: {names[testStage]} ({skipped} skipped, inventory full)");
        testStage = (testStage + 1) % stages.Length;
    }
#endif
}
