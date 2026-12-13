#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

// KoboldKare Kontinues: creates the filled shop buckets (cake, banana split, popsicle and every breeding juice) as
// variants of the bucket, and registers them with Addressables under the EquipmentStoreItem label, so the random
// equipment shop slots can sell them on any map. Each bucket sets its own price (ShopPrice), well above what its
// contents sell for. Safe to run again: existing buckets are updated, ones no longer in the list removed.
// Run from the menu (KoboldKare Kontinues > Create Shop Buckets) or in batchmode with
// -executeMethod ShopBucketSetup.CreateAll
public static class ShopBucketSetup {
    private const string bucketPath = "Assets/KoboldKare/NetworkedPrefabs/Bucket.prefab";
    private const string shopFolder = "Assets/KoboldKare/NetworkedPrefabs/Shop";
    private const string reagentFolder = "Assets/KoboldKare/ScriptableObjects/Reagents";
    private const string juiceFolder = reagentFolder + "/Breeding";
    private const float volume = 40f;
    private const float juicePrice = 400f;

    [MenuItem("KoboldKare Kontinues/Create Shop Buckets")]
    public static void CreateAll() {
        var items = new List<(string path, float price)> {
            (reagentFolder + "/Cake.asset", 400f),
            (reagentFolder + "/BananaSplit.asset", 300f),
            (reagentFolder + "/PineapplePopsicle.asset", 200f),
        };
        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableReagent", new[] { juiceFolder })) {
            items.Add((AssetDatabase.GUIDToAssetPath(guid), juicePrice));
        }

        GameObject bucket = AssetDatabase.LoadAssetAtPath<GameObject>(bucketPath);
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var group = settings.FindGroup("Default.Prefabs");
        if (bucket == null || group == null) {
            throw new UnityException("Shop buckets: bucket prefab or Addressables group not found.");
        }
        if (!AssetDatabase.IsValidFolder(shopFolder)) {
            AssetDatabase.CreateFolder(Path.GetDirectoryName(shopFolder), Path.GetFileName(shopFolder));
        }

        var created = new HashSet<string>();
        foreach (var (path, price) in items) {
            var reagent = AssetDatabase.LoadAssetAtPath<ScriptableReagent>(path);
            if (reagent == null) {
                throw new UnityException($"Shop buckets: reagent not found: {path}");
            }
            string prefabPath = $"{shopFolder}/Shop{reagent.name}.prefab";
            CreateBucket(bucket, reagent, price, prefabPath);
            created.Add(prefabPath);

            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(prefabPath), group, false, false);
            entry.address = "Prefab/Shop" + reagent.name;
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
        Debug.Log($"Shop buckets: {created.Count} buckets created or updated.");
    }

    private static void CreateBucket(GameObject bucket, ScriptableReagent reagent, float price, string prefabPath) {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(bucket);
        try {
            var container = instance.GetComponent<GenericReagentContainer>();
            container.startingReagents = new[] {
                new GenericReagentContainer.InspectorReagent { reagent = reagent, volume = volume }
            };
            var shopPrice = instance.AddComponent<ShopPrice>();
            shopPrice.price = price;
            shopPrice.label = Regex.Replace(reagent.name, "(?<=[a-z])(?=[A-Z])", " ");
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        } finally {
            Object.DestroyImmediate(instance);
        }
    }
}
#endif
