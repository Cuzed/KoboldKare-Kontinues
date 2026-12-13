#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

// KoboldKare Kontinues: creates the filled shop containers as variants of the bucket and trough, and registers them
// with Addressables under the EquipmentStoreItem label, so the random equipment shop slots (the main shop on
// MainMap++) sell them on any map. Only one label: the game loads a prefab into the database of the first label
// only, so a second one (e.g. Cosmetic) would keep them out of the equipment slots, so other labels are removed. The items:
// - food (cake, banana split, popsicle) in bulk: a bucket of 100 and a trough of 600 units,
// - every breeding juice: a bucket of 40 units (one full dose).
// Each sets its own price (ShopPrice), twice what its contents sell for (juices a bit more), so reselling doesn't
// pay. Safe to run again: existing items are updated, ones no longer in the list removed.
// Run from the menu (KoboldKare Kontinues > Create Shop Buckets) or in batchmode with
// -executeMethod ShopBucketSetup.CreateAll
public static class ShopBucketSetup {
    private const string bucketPath = "Assets/KoboldKare/NetworkedPrefabs/Bucket.prefab";
    private const string troughPath = "Assets/KoboldKare/NetworkedPrefabs/Trough.prefab";
    private const string shopFolder = "Assets/KoboldKare/NetworkedPrefabs/Shop";
    private const string reagentFolder = "Assets/KoboldKare/ScriptableObjects/Reagents";
    private const string juiceFolder = reagentFolder + "/Breeding";
    private const float juiceVolume = 40f;
    private const float juicePrice = 400f;
    private static readonly string[] foods = { "Cake", "BananaSplit", "PineapplePopsicle" };

    private struct Item {
        public ScriptableReagent reagent;
        public string container;   // prefab path of the bucket or trough
        public string suffix;      // added to the prefab name and label ("" for buckets)
        public float volume;
        public float price;
    }

    [MenuItem("KoboldKare Kontinues/Create Shop Buckets")]
    public static void CreateAll() {
        var items = new List<Item>();
        foreach (string food in foods) {
            var reagent = LoadReagent($"{reagentFolder}/{food}.asset");
            items.Add(new Item { reagent = reagent, container = bucketPath, suffix = "", volume = 100f, price = FoodPrice(reagent, 100f) });
            items.Add(new Item { reagent = reagent, container = troughPath, suffix = "Trough", volume = 600f, price = FoodPrice(reagent, 600f) });
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableReagent", new[] { juiceFolder })) {
            var reagent = LoadReagent(AssetDatabase.GUIDToAssetPath(guid));
            items.Add(new Item { reagent = reagent, container = bucketPath, suffix = "", volume = juiceVolume, price = juicePrice });
        }

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var group = settings.FindGroup("Default.Prefabs");
        if (group == null) {
            throw new UnityException("Shop buckets: Addressables group Default.Prefabs not found.");
        }
        if (!AssetDatabase.IsValidFolder(shopFolder)) {
            AssetDatabase.CreateFolder(Path.GetDirectoryName(shopFolder), Path.GetFileName(shopFolder));
        }

        var created = new HashSet<string>();
        foreach (var item in items) {
            string name = $"Shop{item.reagent.name}{item.suffix}";
            string prefabPath = $"{shopFolder}/{name}.prefab";
            CreateItem(item, prefabPath);
            created.Add(prefabPath);

            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(prefabPath), group, false, false);
            entry.address = "Prefab/" + name;
            foreach (string label in new List<string>(entry.labels)) {
                entry.SetLabel(label, false, false, false);
            }
            entry.SetLabel("EquipmentStoreItem", true, true, false);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { shopFolder })) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!created.Contains(path)) {
                settings.RemoveAssetEntry(guid);
                AssetDatabase.DeleteAsset(path);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Shop buckets: {created.Count} items created or updated.");
    }

    private static ScriptableReagent LoadReagent(string path) {
        var reagent = AssetDatabase.LoadAssetAtPath<ScriptableReagent>(path);
        if (reagent == null) {
            throw new UnityException($"Shop buckets: reagent not found: {path}");
        }
        return reagent;
    }

    // Twice what the contents sell for, rounded to 50.
    private static float FoodPrice(ScriptableReagent reagent, float volume) {
        return Mathf.Max(50f, Mathf.Round(reagent.GetValue() * volume * 2f / 50f) * 50f);
    }

    private static void CreateItem(Item item, string prefabPath) {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(item.container);
        if (source == null) {
            throw new UnityException($"Shop buckets: container prefab not found: {item.container}");
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        try {
            var container = instance.GetComponent<GenericReagentContainer>();
            container.startingReagents = new[] {
                new GenericReagentContainer.InspectorReagent { reagent = item.reagent, volume = item.volume }
            };
            var shopPrice = instance.AddComponent<ShopPrice>();
            shopPrice.price = item.price;
            string label = Regex.Replace(item.reagent.name, "(?<=[a-z])(?=[A-Z])", " ");
            shopPrice.label = item.suffix == "" ? $"{label} ({item.volume:0})" : $"{label} trough ({item.volume:0})";
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        } finally {
            Object.DestroyImmediate(instance);
        }
    }
}
#endif
