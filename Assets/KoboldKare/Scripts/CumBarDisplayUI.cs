using UnityEngine;
using UnityEngine.UI;

// KoboldKare Kontinues: HUD bar under the metabolism bar that shows the cum load (Kobold.GetCumLoad).
// 3 pixels per unit (balls are small next to belly and metabolism), so the frame grows with the balls. It fills with arousal
// and empties pulse by pulse while the kobold cums. Without a dick it has a fixed length and shows how close the kobold
// is to cumming (see Kobold.GetCumLoad).
// Created in the player prefab by CumBarSetup.
public class CumBarDisplayUI : MonoBehaviour {
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform background;
    [SerializeField] private GameObject[] hideWithoutDick;
    [SerializeField] private float volumeToPixels = 3f;
    [SerializeField] private float smoothing = 10f;
    private const float maxPixels = 3000f;

    private Kobold kobold;
    private LayoutElement layoutElement;
    private bool colorSet;
    private bool? shown;
    private BarValueLabel label;   // "6.0/12" at the start of the bar

    private void Awake() {
        layoutElement = GetComponent<LayoutElement>();
    }

    private void OnEnable() {
        kobold = GetComponentInParent<Kobold>();
    }

    private void Update() {
        if (kobold == null) {
            kobold = GetComponentInParent<Kobold>();
            if (kobold == null) {
                return;
            }
        }
        if (!colorSet && ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            Color color = cum.GetColor();
            color.a = 1f;
            fill.GetComponent<Image>().color = color;
            colorSet = true;
        }

        float load = kobold.GetCumLoad(out float capacity);
        SetShown(capacity > 0f);
        label ??= BarValueLabel.Attach(background.parent);
        // With a dick: the load against the ball size. Without: arousal against what it takes to cum (the bar has a
        // fixed length then, so its own numbers would mean nothing).
        if (kobold.activeDicks.Count > 0) {
            label.Set(load, capacity);
        } else {
            label.Set(Mathf.Max(kobold.stimulation, 0f), kobold.stimulationMax);
        }
        float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        SetWidth(fill, Mathf.Min(load * volumeToPixels, maxPixels), t);
        SetWidth(background, Mathf.Min(capacity * volumeToPixels, maxPixels), t);
    }

    private void SetShown(bool show) {
        if (shown == show) {
            return;
        }
        shown = show;
        foreach (GameObject obj in hideWithoutDick) {
            obj.SetActive(show);
        }
        if (layoutElement != null) {
            layoutElement.ignoreLayout = !show;
        }
    }

    private static void SetWidth(RectTransform rect, float width, float t) {
        rect.sizeDelta = new Vector2(Mathf.Lerp(rect.sizeDelta.x, width, t), rect.sizeDelta.y);
    }
}
