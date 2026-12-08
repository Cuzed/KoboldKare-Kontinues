using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

// KoboldKare Kontinues: gene view.
// Shows the genes of the kobold in the middle of the screen (or your own kobold if you aren't looking at one):
// value, trend and dominance per trait. Toggle with F3 or /geneview; the choice is remembered.
// Creates itself, so no scene setup is needed.
public class GeneInspectorOverlay : MonoBehaviour {
    private const float maxDistance = 20f;
    private const float maxContainerDistance = 5f;
    // Box position in HUD units (800x600 reference, scaled with the window like the game's HUD).
    private const float boxX = 8f;
    private const float boxY = 100f;
    // Size of the box relative to its design size below.
    private const float boxSize = 0.6f;
    public const float ThicknessDisplayScale = 20f;
    private const string visiblePref = "KontinuesGeneViewVisible";

    // Layout in design units.
    private const float pad = 8f;
    private const float lineHeight = 16f;
    private const float groupGap = 3f;
    private const float colValue = 92f;
    private const float colTrend = 200f;
    private const float colDom = 248f;
    private const float domBarWidth = 56f;
    private const float domBarHeight = 7f;
    private const float colDomNumber = 310f;
    private const float contentWidth = 338f;

    private static readonly Color labelColor = new Color(0.8f, 0.8f, 0.8f);
    private static readonly Color dimColor = new Color(0.55f, 0.55f, 0.55f);

    private static GeneInspectorOverlay instance;
    private bool visible = true;
    private Kobold target;
    private bool targetIsSelf;
    private Kobold self;
    private GenericReagentContainer container;
    private GUIStyle textStyle;
    // Localized reagent names, rebuilt when the language changes.
    private readonly Dictionary<byte, string> reagentNames = new Dictionary<byte, string>();
    private Locale namesLocale;
    private readonly List<Reagent> sortedReagents = new List<Reagent>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() {
        if (instance != null) {
            return;
        }
        var obj = new GameObject(nameof(GeneInspectorOverlay));
        DontDestroyOnLoad(obj);
        instance = obj.AddComponent<GeneInspectorOverlay>();
        instance.visible = PlayerPrefs.GetInt(visiblePref, 1) == 1;
    }

    public static bool Toggle() {
        if (instance == null) {
            Create();
        }
        instance.visible = !instance.visible;
        PlayerPrefs.SetInt(visiblePref, instance.visible ? 1 : 0);
        return instance.visible;
    }

    private void Update() {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) {
            Toggle();
        }

        target = null;
        container = null;
        if (!visible) {
            return;
        }

        self = PhotonNetwork.LocalPlayer?.TagObject as Kobold;
        FindLookedAt(self, out Kobold looked, out container);
        target = looked != null ? looked : self;
        targetIsSelf = target != null && target == self;
    }

    // The nearest kobold (other than you) or container (bucket, fruit, ...) under the crosshair.
    private static void FindLookedAt(Kobold self, out Kobold kobold, out GenericReagentContainer foundContainer) {
        kobold = null;
        foundContainer = null;
        Camera cam = Camera.main;
        if (cam == null) {
            return;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance);
        Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
        foreach (RaycastHit hit in hits) {
            Kobold k = hit.collider.GetComponentInParent<Kobold>();
            if (k != null) {
                if (k != self) {
                    kobold = k;
                    return;
                }
                continue;
            }
            if (hit.distance <= maxContainerDistance) {
                GenericReagentContainer c = hit.collider.GetComponentInParent<GenericReagentContainer>();
                if (c != null) {
                    foundContainer = c;
                    return;
                }
            }
        }
    }

    private void OnGUI() {
        // Nothing to show outside of a game (main menu etc.).
        if (!visible) {
            return;
        }
        bool showContainer = container != null;
        if (!showContainer && (target == null || target.GetGenes() == null)) {
            return;
        }

        textStyle ??= new GUIStyle(GUI.skin.label) {
            fontSize = 11,
            richText = true,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

        GUI.depth = -1000;
        // Scale exactly like the game's HUD canvas (CanvasScaler 800x600, match 0.5), so the box keeps
        // its place below the stamina bars at any window size.
        float hudScale = Mathf.Sqrt(Screen.width / 800f * (Screen.height / 600f));
        float boxScale = hudScale * boxSize;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(boxX * hudScale, boxY * hudScale, 0f), Quaternion.identity, new Vector3(boxScale, boxScale, 1f));

        if (showContainer) {
            float height = LayoutContainer(container, false);
            GUI.Box(new Rect(0f, 0f, contentWidth + pad * 2f, height), GUIContent.none);
            LayoutContainer(container, true);
        } else {
            KoboldGenes genes = target.GetGenes();
            KoboldGenes mine = !targetIsSelf && self != null ? self.GetGenes() : null;
            float height = Layout(genes, mine, false);
            GUI.Box(new Rect(0f, 0f, contentWidth + pad * 2f, height), GUIContent.none);
            Layout(genes, mine, true);
        }

        GUI.matrix = oldMatrix;
    }

    // Lays the table out; draws it if paint is set. Returns the total height.
    private float Layout(KoboldGenes g, KoboldGenes mine, bool paint) {
        float y = pad;

        void Text(float x, float width, string text, Color color) {
            if (paint) {
                GUI.contentColor = color;
                GUI.Label(new Rect(pad + x, y, width, lineHeight), text, textStyle);
                GUI.contentColor = Color.white;
            }
        }

        void Row(string label, string value, float? trend) {
            Text(0f, colValue, label, labelColor);
            Text(colValue, colTrend - colValue, value, Color.white);
            if (trend.HasValue) {
                Text(colTrend, colDom - colTrend, TrendText(trend.Value), Color.white);
            }
            y += lineHeight;
        }

        // One dominance bar per group, vertically centred on the group's rows.
        void Group(byte dominance, Action rows) {
            float top = y;
            rows();
            if (paint) {
                DrawDominance(pad, (top + y) * 0.5f, dominance);
            }
            y += groupGap;
        }

        Text(0f, contentWidth, $"<b>{(targetIsSelf ? "You" : "Kobold")}</b>", Color.white);
        Text(contentWidth - 70f, 70f, "F3 to hide", dimColor);
        y += lineHeight;
        Text(colValue, 80f, "Value", dimColor);
        Text(colTrend, colDom - colTrend, "Trend", dimColor);
        Text(colDom, 80f, "Dominance", dimColor);
        y += lineHeight;

        Group(g.breastDominance, () => Row("Breast", Value(g.breastSize, g.breastBoost, 1f), g.breastTrend));
        Group(g.dickDominance, () => {
            // dickSize scales the whole dick. dickThickness is really a shape ratio (0..1): higher = longer and thinner.
            // It is shown x20 so it reads on the same scale as the other values (fresh kobolds: ~10).
            Row("Dick size", Value(g.dickSize, g.dickBoost, 1f), g.dickTrend);
            Row("Dick shape", Value(g.dickThickness, g.thicknessBoost, ThicknessDisplayScale), g.thicknessTrend);
        });
        Group(g.dickTypeDominance, () => Row("Dick type", DickName(g.dickEquip), null));
        Group(g.ballDominance, () => Row("Balls", Value(g.ballSize, g.ballBoost, 1f), g.ballTrend));
        Group(g.sizeDominance, () => Row("Size", Value(g.baseSize, g.sizeBoost, 1f), g.sizeTrend));
        Group(g.fatDominance, () => Row("Fat", $"{g.fatSize:0.00}", g.fatTrend));
        Group(g.colorDominance, () => {
            Row("Hue", $"{g.hue}", g.hueTrend);
            Row("Brightness", $"{g.brightness}", g.brightnessTrend);
            Row("Saturation", $"{g.saturation}", g.saturationTrend);
        });

        Text(0f, contentWidth, $"Energy {g.maxEnergy:0.0} · Grabs {g.grabCount}", dimColor);
        y += lineHeight;

        // What is inside the kobold: belly (cum, eggs, drinks being digested) and the metabolism.
        y += groupGap;
        ReagentContents belly = target.bellyContainer != null ? target.bellyContainer.GetContents() : null;
        if (belly != null) {
            Text(0f, contentWidth, $"Belly {belly.volume:0.0} / {Capacity(belly.GetMaxVolume())}", labelColor);
            y += lineHeight;
            ReagentRows(belly, paint, ref y);
        }
        ReagentContents metabolism = target.metabolizedContents;
        if (metabolism != null) {
            float permanent = metabolism.volume - TemporaryBodyEffects.TemporaryVolume(metabolism);
            string permanentText = permanent >= 0.05f ? $" · {permanent:0.0} permanent" : "";
            Text(0f, contentWidth, $"Metabolism {metabolism.volume:0.0} / {Capacity(metabolism.GetMaxVolume())}{permanentText}", labelColor);
            y += lineHeight;
        }

        if (mine != null) {
            float distance = KoboldGenes.GeneticDistance(mine, g);
            float factor = KoboldGenes.CrossMutationFactor(distance);
            // Red = too close to be worth much, green = a lot of variation in the children.
            Color color = distance < 0.15f ? new Color(1f, 0.5f, 0.5f) : distance >= 0.4f ? new Color(0.49f, 0.99f, 0.49f) : Color.white;
            Text(0f, contentWidth, $"Difference to you {distance:P0} · child mutation x{factor:0.00}", color);
            y += lineHeight;
        }
        return y + pad - groupGap;
    }

    // Contents of a bucket, fruit, trough, ... : name, fill level and every reagent, biggest first.
    private float LayoutContainer(GenericReagentContainer c, bool paint) {
        float y = pad;
        ReagentContents contents = c.GetContents();
        DrawText(0f, y, contentWidth, $"<b>{ContainerName(c)}</b>", Color.white, paint);
        DrawText(contentWidth - 70f, y, 70f, "F3 to hide", dimColor, paint);
        y += lineHeight;
        DrawText(0f, y, contentWidth, $"{contents.volume:0.0} / {Capacity(contents.GetMaxVolume())}", labelColor, paint);
        y += lineHeight;
        ReagentRows(contents, paint, ref y);
        return y + pad;
    }

    // One row per reagent: colour dot, name, amount. Shows "empty" if there is nothing.
    private void ReagentRows(ReagentContents contents, bool paint, ref float y) {
        sortedReagents.Clear();
        foreach (Reagent reagent in contents) {
            if (reagent.volume >= 0.05f) {
                sortedReagents.Add(reagent);
            }
        }
        if (sortedReagents.Count == 0) {
            DrawText(12f, y, contentWidth, "empty", dimColor, paint);
            y += lineHeight;
            return;
        }
        sortedReagents.Sort((a, b) => b.volume.CompareTo(a.volume));
        foreach (Reagent reagent in sortedReagents) {
            if (paint && ReagentDatabase.TryGetAsset(reagent.id, out var asset)) {
                Color dot = asset.GetColor();
                dot.a = 1f;
                GUI.DrawTexture(new Rect(pad + 2f, y + lineHeight * 0.5f - 3f, 6f, 6f), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0f, dot, 0f, 3f);
            }
            DrawText(14f, y, colTrend - 14f, ReagentName(reagent.id), Color.white, paint);
            DrawText(colTrend, y, colDom - colTrend, $"{reagent.volume:0.0}", labelColor, paint);
            y += lineHeight;
        }
    }

    private void DrawText(float x, float y, float width, string text, Color color, bool paint) {
        if (!paint) {
            return;
        }
        GUI.contentColor = color;
        GUI.Label(new Rect(pad + x, y, width, lineHeight), text, textStyle);
        GUI.contentColor = Color.white;
    }

    private string ReagentName(byte id) {
        Locale locale = LocalizationSettings.SelectedLocale;
        if (locale != namesLocale) {
            reagentNames.Clear();
            namesLocale = locale;
        }
        if (reagentNames.TryGetValue(id, out string cached)) {
            return cached;
        }
        string name = $"#{id}";
        if (ReagentDatabase.TryGetAsset(id, out var asset)) {
            name = asset.name;
            try {
                string localized = asset.GetLocalizedName()?.GetLocalizedString();
                if (!string.IsNullOrEmpty(localized)) {
                    name = localized;
                }
            } catch (Exception) {
                // Not localized (yet): keep the asset name.
            }
        }
        reagentNames[id] = name;
        return name;
    }

    private static string ContainerName(GenericReagentContainer c) {
        PhotonView view = c.GetComponentInParent<PhotonView>();
        string name = view != null ? view.gameObject.name : c.gameObject.name;
        return name.Replace("(Clone)", "").Trim();
    }

    private static string Capacity(float max) => max >= 100000f ? "∞" : $"{max:0.0}";

    private void DrawDominance(float x, float centerY, byte dominance) {
        float barY = centerY - domBarHeight * 0.5f;
        Rect back = new Rect(x + colDom, barY, domBarWidth, domBarHeight);
        Color fill = dominance >= 150 ? new Color(0.49f, 0.99f, 0.49f) : dominance <= 106 ? new Color(1f, 0.5f, 0.5f) : Color.white;
        GUI.DrawTexture(back, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.6f), 0f, 0f);
        GUI.DrawTexture(new Rect(back.x, back.y, domBarWidth * dominance / 255f, domBarHeight), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, 0f);
        // Tick at neutral.
        float neutralX = back.x + domBarWidth * KoboldGenes.DefaultDominance / 255f;
        GUI.DrawTexture(new Rect(neutralX - 0.5f, back.y - 2f, 1f, domBarHeight + 4f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.7f), 0f, 0f);

        GUI.contentColor = dimColor;
        GUI.Label(new Rect(x + colDomNumber, centerY - lineHeight * 0.5f, 30f, lineHeight), dominance.ToString(), textStyle);
        GUI.contentColor = Color.white;
    }

    // Bred value (what is inherited), plus in purple what fruits etc. currently add on top of it.
    private static string Value(float shown, float boost, float displayScale) {
        string bred = $"{(shown - boost) * displayScale:0.00}";
        if (Mathf.Abs(boost * displayScale) < 0.05f) {
            return bred;
        }
        return $"{bred} <color=#C8A0FF>{(boost > 0f ? "+" : "")}{boost * displayScale:0.0}</color>";
    }

    // Trend as a number (-1..1). Blue up, orange down (neither is good or bad by itself), grey = hardly any trend;
    // bold from 0.5 on.
    private static string TrendText(float trend) {
        string number = $"{(trend >= 0f ? "+" : "")}{trend:0.00}";
        if (Mathf.Abs(trend) < 0.1f) {
            return $"<color=#777777>{number}</color>";
        }
        string text = $"<color={(trend > 0f ? "#8FD8FF" : "#FFB070")}>{number}</color>";
        return Mathf.Abs(trend) >= 0.5f ? $"<b>{text}</b>" : text;
    }

    private static string DickName(short dickEquip) {
        if (dickEquip == CommandDick.unEquipID) {
            return "none";
        }
        var infos = GameManager.GetPenisDatabase().GetValidPrefabReferenceInfos();
        int index = dickEquip - 1;
        return index >= 0 && index < infos.Count ? infos[index].GetKey() : $"#{dickEquip}";
    }
}
