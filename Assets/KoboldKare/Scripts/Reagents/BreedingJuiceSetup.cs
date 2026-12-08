#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

// KoboldKare Kontinues: creates the breeding tonic reagents and their recipes (reactions), registers them with
// Addressables and adds their names to the string table. Safe to run again: existing assets are updated in place.
// Run from the menu (KoboldKare Kontinues > Create Breeding Tonics) or in batchmode with
// -executeMethod BreedingJuiceSetup.CreateAll
public static class BreedingJuiceSetup {
    private const string reagentFolder = "Assets/KoboldKare/ScriptableObjects/Reagents";
    private const string tonicFolder = reagentFolder + "/Breeding";
    private const string reactionFolder = reagentFolder + "/Reactions/Breeding";
    private const string stringTable = "StringDatabase";

    private class Tonic {
        public string asset;          // asset name, also the Addressables key
        public string english;
        public string german;
        public Color color;
        public Color emission;
        public ReagentConsumptionEvent effect;
        public string[] ingredients;  // reagent asset names in reagentFolder
    }

    [MenuItem("KoboldKare Kontinues/Create Breeding Tonics")]
    public static void CreateAll() {
        var tonics = new List<Tonic>();
        AddGroup(tonics, BreedingTonicConsumption.Group.Dick, "Dick", "Dick", "EggplantJuice", "MushroomDickJuice", new Color(0.55f, 0.25f, 0.65f));
        AddGroup(tonics, BreedingTonicConsumption.Group.Breast, "Breast", "Brust", "MelonJuice", "MushroomBoobJuice", new Color(0.95f, 0.45f, 0.55f));
        AddGroup(tonics, BreedingTonicConsumption.Group.Balls, "Ball", "Eier", "PineappleJuice", "MushroomBallJuice", new Color(0.95f, 0.8f, 0.25f));
        AddGroup(tonics, BreedingTonicConsumption.Group.Size, "Size", "Größen", "GrowthSerum", "MushroomJuice", new Color(0.35f, 0.75f, 0.9f));
        tonics.Add(new Tonic {
            asset = "CalmingTonic",
            english = "Calming Tonic",
            german = "Beruhigungstonikum",
            color = new Color(0.85f, 0.92f, 1f),
            emission = new Color(0.2f, 0.25f, 0.35f),
            effect = new BreedingResetConsumption(),
            ingredients = new[] { "Cum", "Love", "Ice" },
        });

        EnsureFolder(tonicFolder);
        EnsureFolder(reactionFolder);
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var reagentGroup = settings.FindGroup("Default.Reagents");
        var reactionGroup = settings.FindGroup("Default.Reactions");
        var collection = LocalizationEditorSettings.GetStringTableCollection(stringTable);
        if (reagentGroup == null || reactionGroup == null || collection == null) {
            throw new UnityException("Breeding tonics: Addressables groups or string table not found.");
        }

        foreach (var tonic in tonics) {
            long keyId = AddName(collection, $"KONTINUES_REAGENT_{tonic.asset.ToUpperInvariant()}", tonic.english, tonic.german);
            ScriptableReagent reagent = CreateReagent(tonic, collection, keyId);
            Register(settings, reagentGroup, reagent, "Reagent/" + tonic.asset, "Reagent");
            ScriptableReagentReaction reaction = CreateReaction(tonic, reagent);
            Register(settings, reactionGroup, reaction, "Reaction/" + tonic.asset, "Reaction");
        }

        EditorUtility.SetDirty(collection.SharedData);
        foreach (var table in collection.StringTables) {
            EditorUtility.SetDirty(table);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Breeding tonics: created/updated {tonics.Count} tonics.");
    }

    private static void AddGroup(List<Tonic> tonics, BreedingTonicConsumption.Group group, string english, string german,
            string plusJuice, string minusJuice, Color color) {
        Color dark = color * 0.55f;
        dark.a = 1f;
        tonics.Add(MakeTonic($"{english}DominanceTonic", $"{english} Dominance Tonic", $"{german}-Dominanztonikum",
            color, color * 0.35f, group, BreedingTonicConsumption.Kind.Dominance, 1f, "Cum", plusJuice));
        tonics.Add(MakeTonic($"{english}RecessiveTonic", $"{english} Recessive Tonic", $"{german}-Rezessivtonikum",
            dark, Color.black, group, BreedingTonicConsumption.Kind.Dominance, -1f, "Cum", minusJuice));
        tonics.Add(MakeTonic($"{english}GrowthTonic", $"{english} Growth Tonic", $"{german}-Wachstumstonikum",
            Color.Lerp(color, Color.white, 0.4f), color * 0.2f, group, BreedingTonicConsumption.Kind.Trend, 1f, "ScrambledEgg", plusJuice));
        tonics.Add(MakeTonic($"{english}ShrinkTonic", $"{english} Shrink Tonic", $"{german}-Schrumpftonikum",
            Color.Lerp(dark, Color.gray, 0.4f), Color.black, group, BreedingTonicConsumption.Kind.Trend, -1f, "ScrambledEgg", minusJuice));
    }

    private static Tonic MakeTonic(string asset, string english, string german, Color color, Color emission,
            BreedingTonicConsumption.Group group, BreedingTonicConsumption.Kind kind, float direction, string baseReagent, string juice) {
        emission.a = 1f;
        return new Tonic {
            asset = asset,
            english = english,
            german = german,
            color = color,
            emission = emission,
            effect = new BreedingTonicConsumption { group = group, kind = kind, direction = direction },
            ingredients = new[] { baseReagent, juice },
        };
    }

    private static long AddName(StringTableCollection collection, string key, string english, string german) {
        var shared = collection.SharedData;
        var entry = shared.GetEntry(key) ?? shared.AddKey(key);
        foreach (StringTable table in collection.StringTables) {
            // Only German gets its own text; every other language shows the English name.
            bool isGerman = table.LocaleIdentifier.Code.StartsWith("de");
            table.AddEntry(entry.Id, isGerman ? german : english);
        }
        return entry.Id;
    }

    private static ScriptableReagent CreateReagent(Tonic tonic, StringTableCollection collection, long keyId) {
        string path = $"{tonicFolder}/{tonic.asset}.asset";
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
        so.FindProperty("color").colorValue = tonic.color;
        so.FindProperty("emission").colorValue = tonic.emission;
        so.FindProperty("value").floatValue = 4f;
        so.FindProperty("metabolizationHalfLife").floatValue = 40f;
        so.FindProperty("cleaningAgent").boolValue = false;
        so.FindProperty("calories").floatValue = 0.05f;
        so.FindProperty("consumptionEvent").managedReferenceValue = tonic.effect;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reagent);
        return reagent;
    }

    private static ScriptableReagentReaction CreateReaction(Tonic tonic, ScriptableReagent product) {
        string path = $"{reactionFolder}/{tonic.asset}Reaction.asset";
        var reaction = AssetDatabase.LoadAssetAtPath<ScriptableReagentReaction>(path);
        if (reaction == null) {
            reaction = ScriptableObject.CreateInstance<ScriptableReagentReaction>();
            AssetDatabase.CreateAsset(reaction, path);
        }
        var reactants = new ScriptableReagentReaction.Reactant[tonic.ingredients.Length];
        for (int i = 0; i < reactants.Length; i++) {
            string ingredientPath = $"{reagentFolder}/{tonic.ingredients[i]}.asset";
            var ingredient = AssetDatabase.LoadAssetAtPath<ScriptableReagent>(ingredientPath);
            if (ingredient == null) {
                throw new UnityException($"Breeding tonics: ingredient {ingredientPath} not found.");
            }
            reactants[i] = new ScriptableReagentReaction.Reactant { reactant = ingredient, coefficient = 1f };
        }
        reaction.reactants = reactants;
        reaction.products = new[] {
            new ScriptableReagentReaction.Reactant { reactant = product, coefficient = reactants.Length },
        };
        var so = new SerializedObject(reaction);
        so.FindProperty("reactions").arraySize = 0;
        so.FindProperty("notInsideKobolds").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reaction);
        return reaction;
    }

    private static void Register(AddressableAssetSettings settings, AddressableAssetGroup group, Object asset, string address, string label) {
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
        var entry = settings.CreateOrMoveEntry(guid, group, false, false);
        entry.address = address;
        entry.SetLabel(label, true, true, false);
        entry.SetLabel("default", true, true, false);
        settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
    }

    private static void EnsureFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) {
            return;
        }
        int slash = path.LastIndexOf('/');
        EnsureFolder(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
#endif
