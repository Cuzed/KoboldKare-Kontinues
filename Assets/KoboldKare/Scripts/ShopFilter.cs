using System;
using System.Collections.Generic;
using UnityEngine;

// KoboldKare Kontinues: which items may show up in the random shop slots. Set in the shop menu (F4) per mod or per
// item, and stored in PlayerPrefs, so it applies to every save and map.
public static class ShopFilter {
    private const string blockedItemsPref = "KontinuesShopBlockedItems";
    private const string blockedModsPref = "KontinuesShopBlockedMods";
    public const string baseGameTitle = "KoboldKare";

    private static HashSet<string> blockedItems;
    private static HashSet<string> blockedMods;

    // Raised when something is blocked or allowed again, so shop slots can swap out what they show.
    public static event Action changed;

    public static string ModOf(PrefabDatabase.PrefabReferenceInfo info) {
        return info.GetModTitle() ?? baseGameTitle;
    }

    public static bool IsAllowed(PrefabDatabase.PrefabReferenceInfo info) {
        return !IsModBlocked(ModOf(info)) && !IsItemBlocked(info.GetKey());
    }

    public static bool IsModBlocked(string mod) {
        Load();
        return blockedMods.Contains(mod);
    }

    public static bool IsItemBlocked(string key) {
        Load();
        return blockedItems.Contains(key);
    }

    public static void SetModBlocked(string mod, bool blocked) {
        Load();
        if (blocked ? blockedMods.Add(mod) : blockedMods.Remove(mod)) {
            Store();
        }
    }

    public static void SetItemBlocked(string key, bool blocked) {
        Load();
        if (blocked ? blockedItems.Add(key) : blockedItems.Remove(key)) {
            Store();
        }
    }

    private static void Load() {
        if (blockedItems != null) {
            return;
        }
        blockedItems = Read(blockedItemsPref);
        blockedMods = Read(blockedModsPref);
    }

    private static HashSet<string> Read(string pref) {
        return new HashSet<string>(PlayerPrefs.GetString(pref, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    private static void Store() {
        PlayerPrefs.SetString(blockedItemsPref, string.Join("\n", blockedItems));
        PlayerPrefs.SetString(blockedModsPref, string.Join("\n", blockedMods));
        PlayerPrefs.Save();
        changed?.Invoke();
    }
}
