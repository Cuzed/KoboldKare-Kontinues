#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// KoboldKare Kontinues: adds the cum bar (CumBarDisplayUI) to the player HUD. It copies the metabolism bar, puts the copy
// right below it, swaps the reagent display for the cum bar script and gives it the erection icon. Safe to run again:
// an existing cum bar is replaced. Afterwards the bar can be moved and styled in the prefab like any other UI object.
// Run from the menu (KoboldKare Kontinues > Create Cum Bar) or in batchmode with -executeMethod CumBarSetup.Create
public static class CumBarSetup {
    private const string prefabPath = "Assets/KoboldKare/Prefabs/PlayerController.prefab";
    private const string iconPath = "Assets/KoboldKare/Textures/ico_erection.png";
    private const string sourceName = "MetabolizeBar";
    private const string barName = "CumBar";

    [MenuItem("KoboldKare Kontinues/Create Cum Bar")]
    public static void Create() {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try {
            Transform source = Find(root.transform, sourceName);
            if (source == null) {
                Debug.LogError($"[CumBarSetup] {sourceName} not found in {prefabPath}");
                return;
            }
            Transform old = source.parent.Find(barName);
            if (old != null) {
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject bar = Object.Instantiate(source.gameObject, source.parent);
            bar.name = barName;
            bar.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);

            ReagentContentsDisplayUI reagentDisplay = bar.GetComponentInChildren<ReagentContentsDisplayUI>(true);
            RectTransform fill = (RectTransform)reagentDisplay.transform;
            RectTransform background = (RectTransform)new SerializedObject(reagentDisplay).FindProperty("background").objectReferenceValue;
            Object.DestroyImmediate(reagentDisplay);
            foreach (LayoutGroup group in fill.GetComponents<LayoutGroup>()) {
                Object.DestroyImmediate(group);
            }
            for (int i = fill.childCount - 1; i >= 0; i--) {
                Object.DestroyImmediate(fill.GetChild(i).gameObject);
            }
            fill.sizeDelta = new Vector2(0f, fill.sizeDelta.y);

            Transform icon = bar.transform.Find("Icon");
            Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            if (icon != null && iconSprite != null) {
                icon.GetComponent<Image>().sprite = iconSprite;
            }

            if (bar.GetComponent<LayoutElement>() == null) {
                bar.AddComponent<LayoutElement>();
            }
            CumBarDisplayUI display = bar.AddComponent<CumBarDisplayUI>();
            SerializedObject so = new SerializedObject(display);
            so.FindProperty("fill").objectReferenceValue = fill;
            so.FindProperty("background").objectReferenceValue = background;
            so.FindProperty("volumeToPixels").floatValue = 3f;
            SerializedProperty hide = so.FindProperty("hideWithoutDick");
            hide.arraySize = bar.transform.childCount;
            for (int i = 0; i < bar.transform.childCount; i++) {
                hide.GetArrayElementAtIndex(i).objectReferenceValue = bar.transform.GetChild(i).gameObject;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"[CumBarSetup] Added {barName} below {sourceName} in {prefabPath}");
        } finally {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform Find(Transform parent, string name) {
        foreach (Transform child in parent) {
            if (child.name == name) {
                return child;
            }
            Transform found = Find(child, name);
            if (found != null) {
                return found;
            }
        }
        return null;
    }
}
#endif
