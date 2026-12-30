#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.Localization;
using UnityEngine;

// KoboldKare Kontinues: creates the Precum reagent (see Precum, PrecumConsumption), registers it with Addressables and
// adds its name to the string table. Safe to run again: the existing asset is updated in place.
// Run from the menu (KoboldKare Kontinues > Create Precum) or in batchmode with -executeMethod PrecumSetup.Create
public static class PrecumSetup {
    [MenuItem("KoboldKare Kontinues/Create Precum")]
    public static void Create() {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var group = settings.FindGroup("Default.Reagents");
        var collection = LocalizationEditorSettings.GetStringTableCollection(BreedingJuiceSetup.stringTable);
        if (group == null || collection == null) {
            throw new UnityException("Precum: Addressables group or string table not found.");
        }
        long keyId = BreedingJuiceSetup.AddName(collection, BreedingJuiceSetup.keyPrefix + "PRECUM", "Precum", "Lusttropfen");

        string path = $"{BreedingJuiceSetup.reagentFolder}/{Precum.reagentName}.asset";
        var reagent = AssetDatabase.LoadAssetAtPath<ScriptableReagent>(path);
        if (reagent == null) {
            reagent = ScriptableObject.CreateInstance<ScriptableReagent>();
            AssetDatabase.CreateAsset(reagent, path);
        }
        var so = new SerializedObject(reagent);
        so.FindProperty("localizedName.m_TableReference.m_TableCollectionName").stringValue =
            "GUID:" + collection.SharedData.TableCollectionNameGuid.ToString("N");
        so.FindProperty("localizedName.m_TableEntryReference.m_KeyId").longValue = keyId;
        so.FindProperty("localizedName.m_TableEntryReference.m_Key").stringValue = "";
        // Clear and a little shiny: mostly see-through, like water but whiter.
        so.FindProperty("color").colorValue = new Color(0.93f, 0.96f, 1f, 0.3f);
        so.FindProperty("emission").colorValue = new Color(0.05f, 0.05f, 0.06f, 1f);
        so.FindProperty("value").floatValue = 2f;
        so.FindProperty("metabolizationHalfLife").floatValue = 10f;
        so.FindProperty("cleaningAgent").boolValue = false;
        so.FindProperty("calories").floatValue = 0.02f;
        so.FindProperty("consumptionEvent").managedReferenceValue = new PrecumConsumption();
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reagent);
        BreedingJuiceSetup.Register(settings, group, reagent, "Reagent/" + Precum.reagentName, "Reagent");

        EditorUtility.SetDirty(collection.SharedData);
        foreach (var table in collection.StringTables) {
            EditorUtility.SetDirty(table);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Precum: created/updated the Precum reagent.");
    }
}
#endif
