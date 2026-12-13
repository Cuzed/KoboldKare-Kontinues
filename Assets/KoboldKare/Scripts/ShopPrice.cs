using System.Text.RegularExpressions;
using UnityEngine;

// KoboldKare Kontinues: an item for the random shop slots that sets its own price (and a label shown above it),
// instead of the slot's price. Used by the filled shop buckets (cake, juices, ...).
public class ShopPrice : MonoBehaviour {
    public float price = 100f;
    public string label;

    // The name shown above an item in the shop: its label if it has one, otherwise made readable from the prefab
    // name ("LVNipplePatches" -> "LV Nipple Patches", "!AnkhaDZTBLA" -> "Ankha DZTBLA").
    public static string DisplayName(GameObject prefab) {
        if (prefab.TryGetComponent(out ShopPrice shopPrice) && !string.IsNullOrEmpty(shopPrice.label)) {
            return shopPrice.label;
        }
        string name = Regex.Replace(prefab.name, "[^A-Za-z0-9]+", " ");
        name = Regex.Replace(name, "(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?<=[A-Za-z])(?=[0-9])", " ");
        return Regex.Replace(name, " +", " ").Trim();
    }
}
