using UnityEngine;
using UnityEditor;

public class IndustrialPrefabReplacer : EditorWindow
{
    private GameObject replacementPrefab;

    [MenuItem("Tools/Desert/Replace Buildings")]
    public static void OpenWindow()
    {
        GetWindow<IndustrialPrefabReplacer>(
            "Building Replacer");
    }

    private void OnGUI()
    {
        GUILayout.Label(
            "Industrial Building Replacer",
            EditorStyles.boldLabel);

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Select the buildings you want to replace " +
            "in the Hierarchy, then assign the new prefab.",
            MessageType.Info);

        replacementPrefab =
            (GameObject)EditorGUILayout.ObjectField(
                "Replacement Prefab",
                replacementPrefab,
                typeof(GameObject),
                false);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            "Selected Objects",
            Selection.gameObjects.Length.ToString());

        EditorGUILayout.Space();

        GUI.enabled =
            replacementPrefab != null &&
            Selection.gameObjects.Length > 0;

        if (GUILayout.Button(
            "Replace Selected Buildings",
            GUILayout.Height(35)))
        {
            ReplaceBuildings();
        }

        GUI.enabled = true;
    }

    private void ReplaceBuildings()
    {
        if (replacementPrefab == null)
        {
            Debug.LogError("Assign a replacement prefab.");
            return;
        }

        if (!PrefabUtility.IsPartOfPrefabAsset(
            replacementPrefab))
        {
            Debug.LogError(
                "The replacement must be a prefab asset.");
            return;
        }

        GameObject[] selectedObjects =
            Selection.gameObjects;

        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("No buildings selected.");
            return;
        }

        // Prevent accidentally replacing a parent
        // and its children at the same time.
        foreach (GameObject selected in selectedObjects)
        {
            foreach (GameObject other in selectedObjects)
            {
                if (selected != other &&
                    selected.transform.IsChildOf(
                        other.transform))
                {
                    Debug.LogError(
                        "Select building roots only, " +
                        "not their children.");
                    return;
                }
            }
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "Replace Buildings",
            "Replace " + selectedObjects.Length +
            " selected object(s) with " +
            replacementPrefab.name + "?",
            "Replace",
            "Cancel");

        if (!confirmed)
            return;

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Replace Industrial Buildings");

        int replacedCount = 0;

        foreach (GameObject oldBuilding in selectedObjects)
        {
            if (oldBuilding == null ||
                EditorUtility.IsPersistent(oldBuilding))
                continue;

            Transform oldTransform =
                oldBuilding.transform;

            Transform parent = oldTransform.parent;

            Vector3 localPosition =
                oldTransform.localPosition;

            Quaternion localRotation =
                oldTransform.localRotation;

            Vector3 localScale =
                oldTransform.localScale;

            int siblingIndex =
                oldTransform.GetSiblingIndex();

            string oldName = oldBuilding.name;

            bool wasActive = oldBuilding.activeSelf;

            GameObject newBuilding =
                PrefabUtility.InstantiatePrefab(
                    replacementPrefab,
                    oldBuilding.scene) as GameObject;

            if (newBuilding == null)
                continue;

            Undo.RegisterCreatedObjectUndo(
                newBuilding, "Create Replacement");

            Undo.SetTransformParent(
                newBuilding.transform,
                parent,
                "Set Building Parent");

            newBuilding.transform.localPosition =
                localPosition;

            newBuilding.transform.localRotation =
                localRotation;

            newBuilding.transform.localScale =
                localScale;

            newBuilding.transform.SetSiblingIndex(
                siblingIndex);

            newBuilding.name = oldName;

            newBuilding.SetActive(wasActive);

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                newBuilding.transform);

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                newBuilding);

            Undo.DestroyObjectImmediate(oldBuilding);

            UnityEditor.SceneManagement.EditorSceneManager
                .MarkSceneDirty(newBuilding.scene);

            replacedCount++;
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Successfully replaced " +
            replacedCount + " industrial building(s).");
    }
}
