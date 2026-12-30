using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

// KoboldKare Kontinues: gene view.
// Shows the genes of the kobold in the middle of the screen (or your own kobold if you aren't looking at one):
// value per trait, the breeding juice it is under and what mutated at birth. Toggle with F3 or /geneview;
// the choice is remembered.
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
    private const float colJuice = 200f;     // juice column; also the amount column of reagent lists
    private const float colMutated = 285f;
    private const float contentWidth = 395f;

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
    public static void FindLookedAt(Kobold self, out Kobold kobold, out GenericReagentContainer foundContainer) {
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
        using var _ = PerfLog.Measure(PerfLog.Section.GeneView);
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

        void Row(KoboldGenes.Trait trait, string value) {
            Text(0f, colValue, KoboldGenes.traitNames[(int)trait], labelColor);
            Text(colValue, colJuice - colValue, value, Color.white);
            Text(colJuice, colMutated - colJuice, JuiceText(g.GetMark(trait), g.GetStrength(trait)), Color.white);
            if (g.IsMutated(trait)) {
                // Colour by how strong the mutation was: noticeable gold, strong orange, extreme magenta;
                // an arrow shows whether it grew or shrank (none for older mutants).
                int direction = g.GetMutationDirection(trait);
                string arrow = direction > 0 ? " ▲" : direction < 0 ? " ▼" : "";
                switch (g.GetMutationTier(trait)) {
                    case 2: Text(colMutated, contentWidth - colMutated, $"<b>★★ strong{arrow}</b>", new Color(1f, 0.55f, 0.2f)); break;
                    case 3: Text(colMutated, contentWidth - colMutated, $"<b>★★★ extreme{arrow}</b>", new Color(1f, 0.3f, 0.85f)); break;
                    default: Text(colMutated, contentWidth - colMutated, $"<b>★ mutated{arrow}</b>", new Color(1f, 0.85f, 0.3f)); break;
                }
            }
            y += lineHeight;
        }

        Text(0f, contentWidth, $"<b>{(targetIsSelf ? "You" : "Kobold")}</b>", Color.white);
        Text(colValue, colMutated - colValue, AutoThrustText(target), dimColor);
        Text(contentWidth - 70f, 70f, "F3 to hide", dimColor);
        y += lineHeight;
        Text(colValue, 80f, "Value", dimColor);
        Text(colJuice, colMutated - colJuice, "Juice", dimColor);
        y += lineHeight;

        // The purple bonus is everything that goes away again: fruits etc. plus what the keyword adds for show.
        KoboldKeywordEffects keywordFx = target.keywordEffects;
        float breastExtra = g.breastBoost + (keywordFx != null ? keywordFx.breastBonus : 0f);
        float dickExtra = g.dickBoost + (keywordFx != null ? keywordFx.dickBonus : 0f);
        float ballExtra = g.ballBoost + (keywordFx != null ? keywordFx.ballBonus : 0f);
        Row(KoboldGenes.Trait.Breast, Value(g.breastSize - g.breastBoost + breastExtra, breastExtra, 1f));
        Row(KoboldGenes.Trait.Dick, Value(g.dickSize - g.dickBoost + dickExtra, dickExtra, 1f));
        Row(KoboldGenes.Trait.Balls, Value(g.ballSize - g.ballBoost + ballExtra, ballExtra, 1f));
        Row(KoboldGenes.Trait.Size, Value(g.baseSize, g.sizeBoost, 1f));
        Row(KoboldGenes.Trait.Stomach, $"{g.bellySize:0.0}");
        Row(KoboldGenes.Trait.Metabolism, $"{g.metabolizeCapacitySize:0.0}");
        Row(KoboldGenes.Trait.Energy, $"{g.maxEnergy:0}");
        // The colour the body shows right now, if a keyword changes it (Chameleon): purple, like the other bonuses.
        byte shownHue = g.hue, shownBrightness = g.brightness, shownSaturation = g.saturation;
        keywordFx?.GetShownColor(g, out shownHue, out shownBrightness, out shownSaturation);
        Row(KoboldGenes.Trait.Color, $"hue {g.hue}{Shown(g.hue, shownHue)}");
        Row(KoboldGenes.Trait.DickType, DickName(g.dickEquip));
        Row(KoboldGenes.Trait.Species, SpeciesName(g.species));

        // Inherited with the rest of the kobold, but not changed by juices or mutations.
        y += groupGap;
        Text(0f, contentWidth, $"Brightness {g.brightness}{Shown(g.brightness, shownBrightness)} · Saturation {g.saturation}{Shown(g.saturation, shownSaturation)} · Dick shape {Value(g.dickThickness, g.thicknessBoost, ThicknessDisplayScale)}", dimColor);
        y += lineHeight;
        // Held back by a Tease partner: purple, like the other temporary bonuses.
        string heldBack = keywordFx != null ? keywordFx.heldBack.Status : null;
        string heldBackText = string.IsNullOrEmpty(heldBack) ? "" : $" · <color=#C8A0FF>{heldBack}</color>";
        // Drunk precum: purple, like the other temporary bonuses.
        float precumBonus = PrecumConsumption.ArousalBonus(target);
        if (precumBonus >= 0.005f) {
            heldBackText += $" · <color=#C8A0FF>{precumBonus:P0} more arousable (precum)</color>";
        }
        Text(0f, contentWidth, $"{g.sex} · {ArousalText(target)}{heldBackText} · <color=#FFD84D>Fat {g.fatSize:0.0}</color> · Grabs {g.grabCount}{(g.breeder && g.sex != KoboldGenes.Sex.Male && g.keyword != KoboldKeyword.Clutch ?" · <color=#FFB6E0>Breeder</color> (many small eggs)" : "")}", dimColor);
        y += lineHeight;
        if (g.keyword != KoboldKeyword.None) {
            string status = target.keywordEffects != null ? target.keywordEffects.Status(g.keyword) : null;
            string statusText = string.IsNullOrEmpty(status) ? "" : $" · <color=#C8A0FF>{status}</color>";
            Text(0f, contentWidth, (g.HasNewKeyword ? "★ " : "") + KoboldKeywords.RichText(g.keyword) + statusText, dimColor);
            y += lineHeight;
        }

        // What is inside the kobold: belly (cum, eggs, drinks being digested) and the metabolism.
        y += groupGap;
        ReagentContents belly = target.bellyContainer != null ? target.bellyContainer.GetContents() : null;
        if (belly != null) {
            float held = target.bellyFlow != null ? target.bellyFlow.VaginaHeld : 0f;
            string heldText = held >= 0.05f ? $" <color=#C8A0FF>+{held:0.0} held in the vagina</color>" : "";
            Text(0f, contentWidth, $"Belly {belly.volume:0.0} / {Capacity(belly.GetMaxVolume())}{heldText}", labelColor);
            y += lineHeight;
            ReagentRows(belly, paint, ref y);
        }
        ReagentContents metabolism = target.metabolizedContents;
        if (metabolism != null) {
            float permanent = metabolism.volume - TemporaryBodyEffects.TemporaryVolume(metabolism);
            string permanentText = permanent >= 0.05f ? $" · {permanent:0.0} juices" : "";
            Text(0f, contentWidth, $"Metabolism {metabolism.volume:0.0} / {Capacity(metabolism.GetMaxVolume())}{permanentText}", labelColor);
            y += lineHeight;
        }

        if (mine != null) {
            float distance = KoboldGenes.GeneticDistance(mine, g);
            float mutantChance = KoboldGenes.MutantChance(distance);
            // Grey = same line (hardly ever a mutant), green = good chance of mutants.
            Color color = mutantChance < 0.02f ? dimColor : mutantChance >= 0.08f ? new Color(0.49f, 0.99f, 0.49f) : Color.white;
            Text(0f, contentWidth, $"Difference to you {distance:P0} · mutant chance {mutantChance:P0}", color);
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
            DrawText(14f, y, colJuice - 14f, ReagentName(reagent.id), Color.white, paint);
            DrawText(colJuice, y, colMutated - colJuice, $"{reagent.volume:0.0}", labelColor, paint);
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

    // Bred value (what is inherited), plus in purple what fruits etc. currently add on top of it.
    private static string Value(float shown, float boost, float displayScale) {
        string bred = $"{(shown - boost) * displayScale:0.00}";
        if (Mathf.Abs(boost * displayScale) < 0.05f) {
            return bred;
        }
        return $"{bred} <color=#C8A0FF>{(boost > 0f ? "+" : "")}{boost * displayScale:0.0}</color>";
    }

    // How aroused the kobold is: its stimulation against what it needs to cum ("Arousal 7.2/10"), or "recovering"
    // after cumming (stimulation below 0). Only exact for your own kobolds: stimulation isn't synced.
    // Whether the kobold moves its hips on its own (AutoThrust): your own with F5, the others with F6.
    private string AutoThrustText(Kobold k) {
        bool on = targetIsSelf ? AutoThrust.ForOwnKobold : k.autoThrust;
        return $"Auto thrust {(on ? "on" : "off")} ({(targetIsSelf ? "F5" : "F6")})";
    }

    private static string ArousalText(Kobold k) {
        if (k.stimulation < 0f) {
            return "Arousal recovering";
        }
        return $"Arousal {k.stimulation:0.0}/{k.stimulationMax:0}";
    }

    // " → 200" in purple when the body shows another value than the gene right now; empty otherwise.
    private static string Shown(byte bred, byte shown) {
        return bred == shown ? "" : $" <color=#C8A0FF>→ {shown}</color>";
    }

    // The breeding juice a trait is under right now, with its strength: green inherit, blue boost, orange shrink.
    private static string JuiceText(KoboldGenes.JuiceMark mark, float strength) {
        string percent = $"{Mathf.RoundToInt(strength * 100f)}%";
        switch (mark) {
            case KoboldGenes.JuiceMark.Inherit: return $"<color=#7DFC7D>inherit {percent}</color>";
            case KoboldGenes.JuiceMark.Boost: return $"<color=#8FD8FF>boost ▲ {percent}</color>";
            case KoboldGenes.JuiceMark.Shrink: return $"<color=#FFB070>shrink ▼ {percent}</color>";
            default: return "";
        }
    }

    private static string SpeciesName(byte species) {
        var infos = GameManager.GetPlayerDatabase().GetValidPrefabReferenceInfos();
        return species < infos.Count ? infos[species].GetKey() : $"#{species}";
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
