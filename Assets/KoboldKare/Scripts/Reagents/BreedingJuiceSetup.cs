#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

// KoboldKare Kontinues: creates the breeding juice reagents and their recipes (reactions), registers them with
// Addressables and adds their names to the string table. Safe to run again: existing assets are updated in place,
// and anything else in the breeding folders (like the old dominance/trend tonics) is removed.
// Run from the menu (KoboldKare Kontinues > Create Breeding Juices) or in batchmode with
// -executeMethod BreedingJuiceSetup.CreateAll
public static class BreedingJuiceSetup {
    internal const string reagentFolder = "Assets/KoboldKare/ScriptableObjects/Reagents";
    private const string juiceFolder = reagentFolder + "/Breeding";
    private const string reactionFolder = reagentFolder + "/Reactions/Breeding";
    internal const string stringTable = "StringDatabase";
    internal const string keyPrefix = "KONTINUES_REAGENT_";

    private class Juice {
        public string asset;          // asset name, also the Addressables key
        public string english;
        public string german;
        public Color color;
        public Color emission;
        public ReagentConsumptionEvent effect;
        public string[] ingredients;  // reagent asset names in reagentFolder or juiceFolder
    }

    [MenuItem("KoboldKare Kontinues/Create Breeding Juices")]
    public static void CreateAll() {
        var juices = new List<Juice>();
        // Body traits: inherit (cum + ingredient), boost (scrambled egg + ingredient), shrink (boost juice + mushroom juice).
        AddBodyTrait(juices, KoboldGenes.Trait.Breast, "Breast", "Brust", "MelonJuice", new Color(0.95f, 0.45f, 0.55f));
        AddBodyTrait(juices, KoboldGenes.Trait.Dick, "Dick", "Schwanz", "EggplantJuice", new Color(0.55f, 0.25f, 0.65f));
        AddBodyTrait(juices, KoboldGenes.Trait.Balls, "Ball", "Eier", "PineappleJuice", new Color(0.95f, 0.8f, 0.25f));
        AddBodyTrait(juices, KoboldGenes.Trait.Size, "Size", "Größen", "GrowthSerum", new Color(0.35f, 0.75f, 0.9f));
        // No juices for stomach, metabolism and energy: only traits you can see get juices.
        // Only inheritable.
        juices.Add(MakeJuice("ColorInheritJuice", "Color Inherit Juice", "Farb-Erbsaft", new Color(1f, 0.35f, 0.35f),
            KoboldGenes.Trait.Color, KoboldGenes.JuiceMark.Inherit, "Cum", "Love"));
        juices.Add(MakeJuice("DickTypeInheritJuice", "Dick Type Inherit Juice", "Schwanzform-Erbsaft", new Color(0.4f, 0.2f, 0.5f),
            KoboldGenes.Trait.DickType, KoboldGenes.JuiceMark.Inherit, "Cum", "MushroomDickJuice"));
        juices.Add(MakeJuice("SpeciesInheritJuice", "Species Inherit Juice", "Rassen-Erbsaft", new Color(0.75f, 0.9f, 1f),
            KoboldGenes.Trait.Species, KoboldGenes.JuiceMark.Inherit, "Cum", "Ice"));
        // Dick shape: changes the drinker itself, for good (DickShapeConsumption), 1 point per 10 units.
        juices.Add(MakeJuice("DickStretchJuice", "Dick Stretch Juice", "Schwanz-Strecksaft", new Color(0.75f, 0.55f, 0.95f),
            new DickShapeConsumption { pointsPerUnit = 0.1f }, "ScrambledEgg", "MushroomDickJuice"));
        juices.Add(MakeJuice("DickSquashJuice", "Dick Squash Juice", "Schwanz-Stauchsaft", new Color(0.35f, 0.2f, 0.4f),
            new DickShapeConsumption { pointsPerUnit = -0.1f }, "DickStretchJuice", "MushroomJuice"));

        EnsureFolder(juiceFolder);
        EnsureFolder(reactionFolder);
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var reagentGroup = settings.FindGroup("Default.Reagents");
        var reactionGroup = settings.FindGroup("Default.Reactions");
        var collection = LocalizationEditorSettings.GetStringTableCollection(stringTable);
        if (reagentGroup == null || reactionGroup == null || collection == null) {
            throw new UnityException("Breeding juices: Addressables groups or string table not found.");
        }

        RemoveOld(juices, settings, collection);

        // Reagents first: shrink recipes use boost juices as an ingredient.
        var reagents = new List<ScriptableReagent>();
        foreach (var juice in juices) {
            long keyId = AddName(collection, keyPrefix + juice.asset.ToUpperInvariant(), juice.english, juice.german);
            ScriptableReagent reagent = CreateReagent(juice, collection, keyId);
            Register(settings, reagentGroup, reagent, "Reagent/" + juice.asset, "Reagent");
            reagents.Add(reagent);
        }
        for (int i = 0; i < juices.Count; i++) {
            ScriptableReagentReaction reaction = CreateReaction(juices[i], reagents[i]);
            Register(settings, reactionGroup, reaction, "Reaction/" + juices[i].asset, "Reaction");
        }

        EditorUtility.SetDirty(collection.SharedData);
        foreach (var table in collection.StringTables) {
            EditorUtility.SetDirty(table);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Breeding juices: created/updated {juices.Count} juices.");
    }

    private static void AddBodyTrait(List<Juice> juices, KoboldGenes.Trait trait, string english, string german, string ingredient, Color color) {
        juices.Add(MakeJuice($"{english}InheritJuice", $"{english} Inherit Juice", $"{german}-Erbsaft",
            color, trait, KoboldGenes.JuiceMark.Inherit, "Cum", ingredient));
        juices.Add(MakeJuice($"{english}BoostJuice", $"{english} Boost Juice", $"{german}-Boostsaft",
            Color.Lerp(color, Color.white, 0.4f), trait, KoboldGenes.JuiceMark.Boost, "ScrambledEgg", ingredient));
        juices.Add(MakeJuice($"{english}ShrinkJuice", $"{english} Shrink Juice", $"{german}-Schrumpfsaft",
            Color.Lerp(color * 0.55f, Color.gray, 0.4f), trait, KoboldGenes.JuiceMark.Shrink, $"{english}BoostJuice", "MushroomJuice"));
    }

    private static Juice MakeJuice(string asset, string english, string german, Color color,
            KoboldGenes.Trait trait, KoboldGenes.JuiceMark mark, string first, string second) {
        return MakeJuice(asset, english, german, color, new BreedingJuiceConsumption { trait = trait, mark = mark }, first, second);
    }

    private static Juice MakeJuice(string asset, string english, string german, Color color,
            ReagentConsumptionEvent effect, string first, string second) {
        color.a = 1f;
        Color emission = color * 0.3f;
        emission.a = 1f;
        return new Juice {
            asset = asset,
            english = english,
            german = german,
            color = color,
            emission = emission,
            effect = effect,
            ingredients = new[] { first, second },
        };
    }

    // Deletes every reagent/reaction in the breeding folders that isn't one of the current juices, with its
    // Addressables entry and name.
    private static void RemoveOld(List<Juice> juices, AddressableAssetSettings settings, StringTableCollection collection) {
        var keep = new HashSet<string>();
        foreach (var juice in juices) {
            keep.Add(juice.asset);
            keep.Add(juice.asset + "Reaction");
        }
        var removedNames = new List<string>();
        foreach (string folder in new[] { juiceFolder, reactionFolder }) {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { folder })) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".asset")) {
                    continue;
                }
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (keep.Contains(name)) {
                    continue;
                }
                settings.RemoveAssetEntry(guid);
                AssetDatabase.DeleteAsset(path);
                if (folder == juiceFolder) {
                    removedNames.Add(name);
                }
            }
        }
        var shared = collection.SharedData;
        foreach (string name in removedNames) {
            var entry = shared.GetEntry(keyPrefix + name.ToUpperInvariant());
            if (entry == null) {
                continue;
            }
            foreach (StringTable table in collection.StringTables) {
                table.RemoveEntry(entry.Id);
            }
            shared.RemoveKey(entry.Id);
        }
        if (removedNames.Count > 0) {
            Debug.Log($"Breeding juices: removed {removedNames.Count} old reagents: {string.Join(", ", removedNames)}");
        }
    }

    internal static long AddName(StringTableCollection collection, string key, string english, string german) {
        var shared = collection.SharedData;
        var entry = shared.GetEntry(key) ?? shared.AddKey(key);
        foreach (StringTable table in collection.StringTables) {
            // Only German gets its own text; every other language shows the English name.
            bool isGerman = table.LocaleIdentifier.Code.StartsWith("de");
            table.AddEntry(entry.Id, isGerman ? german : english);
        }
        return entry.Id;
    }

    private static ScriptableReagent CreateReagent(Juice juice, StringTableCollection collection, long keyId) {
        string path = $"{juiceFolder}/{juice.asset}.asset";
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
        so.FindProperty("color").colorValue = juice.color;
        so.FindProperty("emission").colorValue = juice.emission;
        so.FindProperty("value").floatValue = 4f;
        so.FindProperty("metabolizationHalfLife").floatValue = 40f;
        so.FindProperty("cleaningAgent").boolValue = false;
        so.FindProperty("calories").floatValue = 0.05f;
        so.FindProperty("consumptionEvent").managedReferenceValue = juice.effect;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reagent);
        return reagent;
    }

    private static ScriptableReagent FindIngredient(string name) {
        foreach (string folder in new[] { reagentFolder, juiceFolder }) {
            var ingredient = AssetDatabase.LoadAssetAtPath<ScriptableReagent>($"{folder}/{name}.asset");
            if (ingredient != null) {
                return ingredient;
            }
        }
        throw new UnityException($"Breeding juices: ingredient {name} not found.");
    }

    private static ScriptableReagentReaction CreateReaction(Juice juice, ScriptableReagent product) {
        string path = $"{reactionFolder}/{juice.asset}Reaction.asset";
        var reaction = AssetDatabase.LoadAssetAtPath<ScriptableReagentReaction>(path);
        if (reaction == null) {
            reaction = ScriptableObject.CreateInstance<ScriptableReagentReaction>();
            AssetDatabase.CreateAsset(reaction, path);
        }
        var reactants = new ScriptableReagentReaction.Reactant[juice.ingredients.Length];
        for (int i = 0; i < reactants.Length; i++) {
            reactants[i] = new ScriptableReagentReaction.Reactant { reactant = FindIngredient(juice.ingredients[i]), coefficient = 1f };
        }
        reaction.reactants = reactants;
        reaction.products = new[] {
            new ScriptableReagentReaction.Reactant { reactant = product, coefficient = reactants.Length },
        };
        var so = new SerializedObject(reaction);
        so.FindProperty("reactions").arraySize = 0;
        // Cum and eggs are in a pregnant kobold's belly: no recipes in there.
        so.FindProperty("notInsideKobolds").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reaction);
        return reaction;
    }

    internal static void Register(AddressableAssetSettings settings, AddressableAssetGroup group, Object asset, string address, string label) {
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
