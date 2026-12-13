using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// KoboldKare Kontinues: shop menu (F4). Lists everything the random shop slots can sell, grouped by mod, with a
// checkbox per mod and per item. Unchecked items no longer show up in the shop (see ShopFilter). The mouse is
// freed while the menu is open. Creates itself, so no scene setup is needed.
public class ShopFilterOverlay : MonoBehaviour {
    // The databases the random shop slots pick from.
    private static readonly string[] shopDatabases = { "EquipmentStoreDatabase", "CosmeticDatabase" };
    private const float width = 520f;
    private const float height = 560f;

    private static ShopFilterOverlay instance;
    private bool open;
    private bool lockedBefore;
    private Vector2 scroll;
    private readonly HashSet<string> expanded = new HashSet<string>(); // mods start folded in
    private SortedDictionary<string, List<string>> itemsByMod;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() {
        if (instance != null) {
            return;
        }
        var obj = new GameObject(nameof(ShopFilterOverlay));
        DontDestroyOnLoad(obj);
        instance = obj.AddComponent<ShopFilterOverlay>();
    }

    private void Update() {
        if (Keyboard.current == null) {
            return;
        }
        if (Keyboard.current.f4Key.wasPressedThisFrame) {
            SetOpen(!open);
        } else if (open && Keyboard.current.escapeKey.wasPressedThisFrame) {
            SetOpen(false);
        }
    }

    private void SetOpen(bool value) {
        open = value;
        if (open) {
            itemsByMod = CollectItems();
            lockedBefore = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        } else if (lockedBefore) {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private static SortedDictionary<string, List<string>> CollectItems() {
        var result = new SortedDictionary<string, List<string>>();
        foreach (string name in shopDatabases) {
            PrefabDatabase database = PrefabDatabaseDatabase.GetDatabase(name);
            if (database == null) {
                continue;
            }
            foreach (var info in database.GetValidPrefabReferenceInfos()) {
                string mod = ShopFilter.ModOf(info);
                if (!result.TryGetValue(mod, out var items)) {
                    result[mod] = items = new List<string>();
                }
                if (!items.Contains(info.GetKey())) {
                    items.Add(info.GetKey());
                }
            }
        }
        foreach (var items in result.Values) {
            items.Sort();
        }
        return result;
    }

    private void OnGUI() {
        if (!open || itemsByMod == null) {
            return;
        }
        Rect area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        GUI.Box(area, GUIContent.none);
        GUI.Box(area, GUIContent.none);
        GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 8f, width - 20f, height - 16f));
        GUILayout.Label("<b>Shop</b>  ·  unchecked items no longer show up in the shop  ·  F4 / Esc to close",
            new GUIStyle(GUI.skin.label) { richText = true });
        if (GUILayout.Button("Reroll shop (all random slots that have something on offer)")) {
            GenericPurchasable.RerollAll();
        }
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (var pair in itemsByMod) {
            string mod = pair.Key;
            bool modAllowed = !ShopFilter.IsModBlocked(mod);
            GUILayout.BeginHorizontal();
            bool isCollapsed = !expanded.Contains(mod);
            if (GUILayout.Button(isCollapsed ? "+" : "−", GUILayout.Width(24f))) {
                if (isCollapsed) {
                    expanded.Add(mod);
                } else {
                    expanded.Remove(mod);
                }
            }
            bool newModAllowed = GUILayout.Toggle(modAllowed, $" <b>{mod}</b>  ({pair.Value.Count})",
                new GUIStyle(GUI.skin.toggle) { richText = true });
            GUILayout.EndHorizontal();
            if (newModAllowed != modAllowed) {
                ShopFilter.SetModBlocked(mod, !newModAllowed);
            }
            if (isCollapsed) {
                continue;
            }
            GUI.enabled = newModAllowed;
            foreach (string key in pair.Value) {
                bool allowed = !ShopFilter.IsItemBlocked(key);
                GUILayout.BeginHorizontal();
                GUILayout.Space(40f);
                bool newAllowed = GUILayout.Toggle(allowed, " " + key);
                GUILayout.EndHorizontal();
                if (newAllowed != allowed) {
                    ShopFilter.SetItemBlocked(key, !newAllowed);
                }
            }
            GUI.enabled = true;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
