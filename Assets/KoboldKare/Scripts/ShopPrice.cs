using UnityEngine;

// KoboldKare Kontinues: an item for the random shop slots that sets its own price (and a label shown above it),
// instead of the slot's price. Used by the filled shop buckets (cake, juices, ...).
public class ShopPrice : MonoBehaviour {
    public float price = 100f;
    public string label;
}
