using TMPro;
using UnityEngine;
using UnityEngine.UI;

// KoboldKare Kontinues: the numbers at the start of a HUD bar ("3.2/5"), right after its icon, on top of the bar.
// Created in code on the bar (energy, belly, metabolism, cum), so the prefab needs no setup. White with a dark
// outline, so it can be read on any fill colour.
public class BarValueLabel : MonoBehaviour {
    private const string labelName = "ValueLabel";
    private const float left = 26f;        // HUD units from the bar's left end: just after the icon
    private const float labelWidth = 90f;
    private const float fontSize = 10f;

    private TextMeshProUGUI text;
    private float shownValue = float.NaN;
    private float shownMax = float.NaN;

    // The label of `bar` (the bar's root object, which holds icon, background and fill); made on first use.
    public static BarValueLabel Attach(Transform bar) {
        Transform existing = bar.Find(labelName);
        if (existing != null && existing.TryGetComponent(out BarValueLabel found)) {
            return found;
        }
        var obj = new GameObject(labelName, typeof(RectTransform));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(bar, false);
        rect.SetAsLastSibling();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(left, 0f);
        rect.sizeDelta = new Vector2(labelWidth, 0f);
        obj.AddComponent<LayoutElement>().ignoreLayout = true;

        var label = obj.AddComponent<BarValueLabel>();
        label.text = obj.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) {
            label.text.font = TMP_Settings.defaultFontAsset;
        }
        label.text.fontSize = fontSize;
        label.text.color = Color.white;
        label.text.alignment = TextAlignmentOptions.MidlineLeft;
        label.text.enableWordWrapping = false;
        label.text.overflowMode = TextOverflowModes.Overflow;
        label.text.raycastTarget = false;
        label.text.outlineWidth = 0.25f;
        label.text.outlineColor = new Color32(0, 0, 0, 220);
        return label;
    }

    // Shows "value/max", value with one decimal, max without decimals if it is whole.
    public void Set(float value, float max) {
        value = Mathf.Round(value * 10f) / 10f;
        max = Mathf.Round(max * 10f) / 10f;
        if (text == null || (value == shownValue && max == shownMax)) {
            return;
        }
        shownValue = value;
        shownMax = max;
        text.text = max >= 100000f ? $"{value:0.0}" : $"{value:0.0}/{max:0.#}";
    }
}
