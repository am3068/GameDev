#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
static class UpgradeTrackSetupTemp
{
    const string Prefab = "Assets/Resources/Crafting Inventory.prefab";
    const string Key = "UpgradeTrackSetupSmoke";
    const string Result = "Library/upgrade-track-result";

    static UpgradeTrackSetupTemp() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Library/upgrade-track-go"))
        {
            File.Delete("Library/upgrade-track-go");
            try { Configure(); }
            catch (Exception e) { File.WriteAllText(Result, e.ToString()); return; }
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || Time.frameCount < 25) return;
        SessionState.SetBool(Key, false);
        try { Verify(); }
        catch (Exception e) { File.WriteAllText(Result, e.ToString()); }
        finally { EditorApplication.isPlaying = false; }
    }

    static void Configure()
    {
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var so = new SerializedObject(root.GetComponent<CraftingInventoryView>());
            var row = (Button)so.FindProperty("recipeRow").objectReferenceValue;
            var craft = (Button)so.FindProperty("craftButton").objectReferenceValue;
            var label = (TMP_Text)so.FindProperty("craftLabel").objectReferenceValue;
            var headingParent = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Equipment Heading").parent;
            var kinds = new[] { "Sword", "Rifle", "Pickaxe", "Armour" };
            var tracks = so.FindProperty("upgradeTracks");
            tracks.arraySize = kinds.Length;

            for (int i = 0; i < kinds.Length; i++)
            {
                var container = headingParent.Find(kinds[i] + " Upgrade");
                if (!container) throw new Exception("Missing " + kinds[i]);
                if (container.TryGetComponent<Button>(out var oldButton))
                    UnityEngine.Object.DestroyImmediate(oldButton);
                container.GetComponent<Image>().raycastTarget = false;
                var old = container.Find("Upgrade Path");
                if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var track = container.Find("Tier Track") as RectTransform;
                if (!track)
                {
                    track = MakeRect(container, "Tier Track", 112, 1, 467, 35);
                    var flow = track.gameObject.AddComponent<HorizontalLayoutGroup>();
                    flow.childControlWidth = flow.childControlHeight = false;
                    flow.childForceExpandWidth = flow.childForceExpandHeight = false;
                    flow.childAlignment = TextAnchor.MiddleLeft;
                }
                tracks.GetArrayElementAtIndex(i).objectReferenceValue = track;
            }

            var templateRoot = root.transform.Find("Upgrade Templates");
            if (!templateRoot)
            {
                templateRoot = MakeRect(root.transform, "Upgrade Templates", 0, 0, 0, 0);
                var node = UnityEngine.Object.Instantiate(row, templateRoot);
                node.name = "Upgrade Tier";
                node.gameObject.SetActive(false);
                var rect = (RectTransform)node.transform;
                rect.sizeDelta = new Vector2(139, 31);
                var name = node.GetComponentInChildren<TMP_Text>(true);
                name.name = "Tier Name";
                name.text = "Equipment name";
                Place(name.rectTransform, 4, 1, 131, 15);
                name.fontSize = 13;
                name.enableAutoSizing = true;
                name.fontSizeMin = 10;
                name.fontSizeMax = 13;

                var status = UnityEngine.Object.Instantiate(name, node.transform);
                status.name = "Tier Status";
                status.text = "TIER 1";
                status.enableAutoSizing = false;
                status.fontSize = 9;
                status.color = new Color(.76f, .73f, .65f);
                Place(status.rectTransform, 4, 16, 131, 13);

                var link = MakeRect(templateRoot, "Tier Connector", 0, 0, 15, 31);
                var line = MakeRect(link, "Line", 0, 15, 15, 1).gameObject.AddComponent<Image>();
                line.color = new Color(.56f, .49f, .35f);
                line.raycastTarget = false;
                link.gameObject.SetActive(false);
                AddOutline(node);
            }

            so.FindProperty("upgradeNode").objectReferenceValue = templateRoot.Find("Upgrade Tier").GetComponent<Button>();
            so.FindProperty("upgradeLink").objectReferenceValue = templateRoot.Find("Tier Connector");
            so.FindProperty("craftableColor").colorValue = new Color(.54f, .73f, .42f);
            so.FindProperty("blockedColor").colorValue = new Color(.76f, .36f, .32f);
            so.ApplyModifiedPropertiesWithoutUndo();
            AddOutline(row);
            AddOutline(craft);
            label.color = new Color(.13f, .10f, .06f);
            var colors = craft.colors;
            colors.disabledColor = new Color(.61f, .54f, .40f);
            craft.colors = colors;
            if (!PrefabUtility.SaveAsPrefabAsset(root, Prefab)) throw new Exception("Prefab save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void AddOutline(Button button)
    {
        var outline = button.GetComponent<Outline>();
        if (!outline) outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(.48f, .46f, .40f);
        outline.effectDistance = new Vector2(1.35f, -1.35f);
        outline.useGraphicAlpha = false;
    }

    static RectTransform MakeRect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        Place(rect, x, y, w, h);
        return rect;
    }

    static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    static void Verify()
    {
        var menu = UnityEngine.Object.FindFirstObjectByType<CraftingMenu>();
        typeof(CraftingMenu).GetMethod("Open", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menu, null);
        var view = UnityEngine.Object.FindFirstObjectByType<CraftingInventoryView>();
        var buttons = view.GetComponentsInChildren<Button>();
        var sword = buttons.Single(b => b.name == "Scrap Sword");
        var ice = buttons.Single(b => b.name == "Ice Sword");
        var rifle = buttons.Single(b => b.name == "Rifle");
        var form = new SerializedObject(view);
        var craft = (Button)form.FindProperty("craftButton").objectReferenceValue;
        var title = (TMP_Text)form.FindProperty("recipeName").objectReferenceValue;
        var templates = form.FindProperty("upgradeTracks");
        var swordTrack = (RectTransform)templates.GetArrayElementAtIndex(0).objectReferenceValue;
        Assert(swordTrack.childCount == 5, "Sword should have three nodes and two links");

        rifle.onClick.Invoke();
        Assert(!craft.interactable && title.text == "Rifle", "Rifle recipe pending");
        ice.onClick.Invoke();
        Assert(!craft.interactable && title.text == "Ice Sword", "Tier can be inspected before owning prerequisites");
        sword.onClick.Invoke();
        var normal = sword.colors.normalColor;
        Assert(!craft.interactable && sword.GetComponent<Outline>().effectColor.r > sword.GetComponent<Outline>().effectColor.g, "Missing ingredients red outline");
        var inventory = menu.GetComponent<InventorySystem>();
        inventory.AddItem(ItemCatalog.Current.FindItem(ItemNames.Wood), 1);
        inventory.AddItem(ItemCatalog.Current.FindItem(ItemNames.MetalScraps), 2);
        Assert(craft.interactable && sword.colors.normalColor == normal &&
            sword.GetComponent<Outline>().effectColor.g > sword.GetComponent<Outline>().effectColor.r, "Ready ingredients green outline, neutral fill");
        craft.onClick.Invoke();
        Assert(inventory.ContainsItem(ItemCatalog.Current.FindItem(ItemNames.ScrapSword)), "Crafting selected tier");
        Assert(sword.transform.Find("Tier Status").GetComponent<TMP_Text>().text.Contains("OWNED"), "Owned state");
        File.WriteAllText(Result, "PASS: connected tier nodes, inspect locked and pending tiers, stable dark fills, red and green outlines, craft and owned state.");
    }

    static void Assert(bool pass, string description)
    {
        if (!pass) throw new Exception(description);
    }
}
#endif
