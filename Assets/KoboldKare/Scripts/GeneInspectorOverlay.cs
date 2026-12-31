using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

// KoboldKare Kontinues: gene view.
// Shows the genes of the kobold in the middle of the screen (or your own kobold if you aren't looking at one).
// Two levels, F3 (or /geneview) goes default -> details -> hidden -> default; the choice is remembered:
//   default: breasts, dick and balls (value, bonus, juice and mutation as coloured signs), sex, breeder, fat, grabs,
//     arousal and the keyword with its status; no descriptions;
//   details: every trait with juice and mutation written out, colour/shape genes, arousal, auto thrust, the keyword
//     with its description, belly and metabolism contents, and the difference to you.
// Long lines wrap inside the box. Looking at a container (bucket, fruit, ...) shows its contents instead.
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
    private const string visiblePref = "KontinuesGeneViewVisible";   // older setting: shown or not
    private const string modePref = "KontinuesGeneViewMode";

    // Layout in design units.
    private const float pad = 8f;
    private const float lineHeight = 16f;
    private const float groupGap = 3f;
    private const float colValue = 92f;
    private const float colJuice = 200f;     // juice column; also the amount column of reagent lists
    private const float colMutated = 285f;
    private const float contentWidth = 395f;     // details and containers
    // Default level: a narrower box.
    private const float compactValue = 72f;
    private const float compactJuice = 150f;
    private const float compactMutated = 168f;
    private const float compactWidth = 250f;

    private static readonly Color labelColor = new Color(0.8f, 0.8f, 0.8f);
    private static readonly Color dimColor = new Color(0.55f, 0.55f, 0.55f);
    // Body traits in their own colours: boobs light green, dick eggplant, balls pineapple, size a darker green.
    private static readonly Color boobsColor = new Color(0.55f, 0.95f, 0.45f);
    private static readonly Color dickColor = new Color(0.61f, 0.36f, 0.98f);
    private static readonly Color ballsColor = new Color(0.96f, 0.72f, 0.24f);
    private static readonly Color sizeColor = new Color(0.18f, 0.66f, 0.29f);
    private static readonly Color fatColor = new Color(1f, 0.85f, 0.3f);
    private const string grabsColor = "#FF5E78";   // watermelon

    public enum Mode { Hidden, Default, Details }

    private static GeneInspectorOverlay instance;
    private Mode mode = Mode.Default;
    private bool visible => mode != Mode.Hidden;
    private float width = contentWidth;   // of the box being laid out
    private GUIStyle wrapStyle;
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
        Mode fallback = PlayerPrefs.GetInt(visiblePref, 1) == 1 ? Mode.Default : Mode.Hidden;
        instance.mode = (Mode)PlayerPrefs.GetInt(modePref, (int)fallback);
    }

    // Default -> details -> hidden -> default. Returns the new level.
    public static Mode Toggle() {
        if (instance == null) {
            Create();
        }
        instance.mode = instance.mode == Mode.Default ? Mode.Details : instance.mode == Mode.Details ? Mode.Hidden : Mode.Default;
        PlayerPrefs.SetInt(modePref, (int)instance.mode);
        return instance.mode;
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
        wrapStyle ??= new GUIStyle(textStyle) {
            wordWrap = true,
            clipping = TextClipping.Clip,
            alignment = TextAnchor.UpperLeft,
        };

        GUI.depth = -1000;
        // Scale exactly like the game's HUD canvas (CanvasScaler 800x600, match 0.5), so the box keeps
        // its place below the stamina bars at any window size.
        float hudScale = Mathf.Sqrt(Screen.width / 800f * (Screen.height / 600f));
        float boxScale = hudScale * boxSize;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(boxX * hudScale, boxY * hudScale, 0f), Quaternion.identity, new Vector3(boxScale, boxScale, 1f));

        if (showContainer) {
            width = contentWidth;
            float height = LayoutContainer(container, false);
            GUI.Box(new Rect(0f, 0f, width + pad * 2f, height), GUIContent.none);
            LayoutContainer(container, true);
        } else if (mode == Mode.Default) {
            width = compactWidth;
            KoboldGenes genes = target.GetGenes();
            float height = LayoutDefault(genes, false);
            GUI.Box(new Rect(0f, 0f, width + pad * 2f, height), GUIContent.none);
            LayoutDefault(genes, true);
        } else {
            width = contentWidth;
            KoboldGenes genes = target.GetGenes();
            KoboldGenes mine = !targetIsSelf && self != null ? self.GetGenes() : null;
            float height = Layout(genes, mine, false);
            GUI.Box(new Rect(0f, 0f, width + pad * 2f, height), GUIContent.none);
            Layout(genes, mine, true);
        }

        GUI.matrix = oldMatrix;
    }

    // Default level: the few things you look at all the time. Draws it if paint is set; returns the total height.
    private float LayoutDefault(KoboldGenes g, bool paint) {
        float y = pad;

        void Text(float x, float w, string text, Color color) => DrawText(x, y, w, text, color, paint);

        void Row(KoboldGenes.Trait trait, float shown, float bonus) {
            Text(0f, compactValue, TraitName(trait), TraitColor(trait));
            Text(compactValue, compactJuice - compactValue, Value(shown, bonus, 1f), Color.white);
            Text(compactJuice, compactMutated - compactJuice, JuiceSign(g.GetMark(trait)), Color.white);
            Text(compactMutated, width - compactMutated, MutationSign(g, trait), Color.white);
            y += lineHeight;
        }

        Text(0f, width, $"<b>{(targetIsSelf ? "You" : "Kobold")}</b>", Color.white);
        Text(width - 90f, 90f, "F3: details", dimColor);
        y += lineHeight;

        KoboldKeywordEffects keywordFx = target.keywordEffects;
        float breastExtra = g.breastBoost + (keywordFx != null ? keywordFx.breastBonus : 0f);
        float dickExtra = g.dickBoost + (keywordFx != null ? keywordFx.dickBonus : 0f);
        float ballExtra = g.ballBoost + (keywordFx != null ? keywordFx.ballBonus : 0f);
        Row(KoboldGenes.Trait.Breast, g.breastSize - g.breastBoost + breastExtra, breastExtra);
        Row(KoboldGenes.Trait.Dick, g.dickSize - g.dickBoost + dickExtra, dickExtra);
        Row(KoboldGenes.Trait.Balls, g.ballSize - g.ballBoost + ballExtra, ballExtra);
        Row(KoboldGenes.Trait.Size, g.baseSize, g.sizeBoost);
        Text(0f, compactValue, "Fat", fatColor);
        Text(compactValue, compactJuice - compactValue, $"{g.fatSize:0.00}", Color.white);
        y += lineHeight;

        y += groupGap;
        Wrapped(0f, ref y, width, SexBreederGrabs(g, false), dimColor, paint);
        Wrapped(0f, ref y, width, ArousalText(target), dimColor, paint);
        if (g.keyword != KoboldKeyword.None) {
            Wrapped(0f, ref y, width, KeywordName(g) + KeywordStatus(g), dimColor, paint);
        }
        y += groupGap;
        BellyRows(paint, ref y);
        return y + pad;
    }

    // Details: everything. Draws it if paint is set; returns the total height.
    private float Layout(KoboldGenes g, KoboldGenes mine, bool paint) {
        float y = pad;

        void Text(float x, float w, string text, Color color) => DrawText(x, y, w, text, color, paint);

        void Row(KoboldGenes.Trait trait, string value) {
            Text(0f, colValue, TraitName(trait), TraitColor(trait));
            Text(colValue, colJuice - colValue, value, Color.white);
            Text(colJuice, colMutated - colJuice, JuiceText(g.GetMark(trait), g.GetStrength(trait)), Color.white);
            if (g.IsMutated(trait)) {
                // Colour by how strong the mutation was: noticeable gold, strong orange, extreme magenta;
                // an arrow shows whether it grew or shrank (none for older mutants).
                int direction = g.GetMutationDirection(trait);
                string arrow = direction > 0 ? " ▲" : direction < 0 ? " ▼" : "";
                switch (g.GetMutationTier(trait)) {
                    case 2: Text(colMutated, width - colMutated, $"<b>★★ strong{arrow}</b>", new Color(1f, 0.55f, 0.2f)); break;
                    case 3: Text(colMutated, width - colMutated, $"<b>★★★ extreme{arrow}</b>", new Color(1f, 0.3f, 0.85f)); break;
                    default: Text(colMutated, width - colMutated, $"<b>★ mutated{arrow}</b>", new Color(1f, 0.85f, 0.3f)); break;
                }
            }
            y += lineHeight;
        }

        Text(0f, width, $"<b>{(targetIsSelf ? "You" : "Kobold")}</b>", Color.white);
        Text(colValue, colMutated - colValue, AutoThrustText(target), labelColor);
        Text(width - 70f, 70f, "F3: hide", labelColor);
        y += lineHeight;
        Text(colValue, 80f, "Value", labelColor);
        Text(colJuice, colMutated - colJuice, "Juice", labelColor);
        Text(colMutated, width - colMutated, "Mutation", labelColor);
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
        Text(0f, colValue, "Fat", fatColor);
        Text(colValue, colJuice - colValue, $"{g.fatSize:0.00}", Color.white);
        y += lineHeight;
        Row(KoboldGenes.Trait.Metabolism, $"{g.metabolizeCapacitySize:0.0}");
        Row(KoboldGenes.Trait.Stomach, $"{g.bellySize:0.0}");
        Row(KoboldGenes.Trait.Energy, $"{g.maxEnergy:0}");
        // The colour the body shows right now, if a keyword changes it (Chameleon): purple, like the other bonuses.
        byte shownHue = g.hue, shownBrightness = g.brightness, shownSaturation = g.saturation;
        keywordFx?.GetShownColor(g, out shownHue, out shownBrightness, out shownSaturation);
        Row(KoboldGenes.Trait.Color, $"hue {g.hue}{Shown(g.hue, shownHue)}");
        Row(KoboldGenes.Trait.DickType, DickName(g.dickEquip));
        Row(KoboldGenes.Trait.Species, SpeciesName(g.species));

        // Inherited with the rest of the kobold, but not changed by juices or mutations.
        y += groupGap;
        Wrapped(0f, ref y, width, $"Brightness {g.brightness}{Shown(g.brightness, shownBrightness)} · Saturation {g.saturation}{Shown(g.saturation, shownSaturation)} · Dick shape {Value(g.dickThickness, g.thicknessBoost, ThicknessDisplayScale)}", labelColor, paint);
        Wrapped(0f, ref y, width, SexBreederGrabs(g, true), labelColor, paint);
        // Held back by a Tease partner, drunk precum: purple, like the other temporary bonuses.
        string arousal = ArousalText(target);
        string heldBack = keywordFx != null ? keywordFx.heldBack.Status : null;
        if (!string.IsNullOrEmpty(heldBack)) {
            arousal += $" · <color=#C8A0FF>{heldBack}</color>";
        }
        float precumBonus = PrecumConsumption.ArousalBonus(target);
        if (precumBonus >= 0.005f) {
            arousal += $" · <color=#C8A0FF>{precumBonus:P0} more arousable (precum)</color>";
        }
        Wrapped(0f, ref y, width, arousal, labelColor, paint);
        if (g.keyword != KoboldKeyword.None) {
            Wrapped(0f, ref y, width, KeywordName(g) + KeywordStatus(g), labelColor, paint);
            KeywordBase keyword = KoboldKeywords.Get(g.keyword);
            if (keyword != null) {
                Wrapped(12f, ref y, width - 12f, keyword.Description, labelColor, paint);
            }
        }

        // What is inside the kobold: belly (cum, eggs, drinks being digested) and the metabolism.
        y += groupGap;
        BellyRows(paint, ref y);
        ReagentContents metabolism = target.metabolizedContents;
        if (metabolism != null) {
            float permanent = metabolism.volume - TemporaryBodyEffects.TemporaryVolume(metabolism);
            string permanentText = permanent >= 0.05f ? $" · {permanent:0.0} juices" : "";
            Text(0f, width, $"Metabolism {metabolism.volume:0.0} / {Capacity(metabolism.GetMaxVolume())}{permanentText}", labelColor);
            y += lineHeight;
        }

        if (mine != null) {
            float distance = KoboldGenes.GeneticDistance(mine, g);
            float mutantChance = KoboldGenes.MutantChance(distance);
            // Grey = same line (hardly ever a mutant), green = good chance of mutants.
            Color color = mutantChance < 0.02f ? labelColor : mutantChance >= 0.08f ? new Color(0.49f, 0.99f, 0.49f) : Color.white;
            Text(0f, width, $"Difference to you {distance:P0} · mutant chance {mutantChance:P0}", color);
            y += lineHeight;
        }
        return y + pad - groupGap;
    }

    // Contents of a bucket, fruit, trough, ... : name, fill level and every reagent, biggest first.
    private float LayoutContainer(GenericReagentContainer c, bool paint) {
        float y = pad;
        ReagentContents contents = c.GetContents();
        DrawText(0f, y, width, $"<b>{ContainerName(c)}</b>", Color.white, paint);
        DrawText(width - 70f, y, 70f, "F3", dimColor, paint);
        y += lineHeight;
        DrawText(0f, y, width, $"{contents.volume:0.0} / {Capacity(contents.GetMaxVolume())}", labelColor, paint);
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
            DrawText(12f, y, width, "empty", dimColor, paint);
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

    private void DrawText(float x, float y, float w, string text, Color color, bool paint) {
        if (!paint) {
            return;
        }
        GUI.contentColor = color;
        GUI.Label(new Rect(pad + x, y, w, lineHeight), text, textStyle);
        GUI.contentColor = Color.white;
    }

    // A line that wraps onto more lines if it is too long for `w`; moves y down past it.
    private void Wrapped(float x, ref float y, float w, string text, Color color, bool paint) {
        float height = Mathf.Max(lineHeight, wrapStyle.CalcHeight(new GUIContent(text), w));
        if (paint) {
            GUI.contentColor = color;
            GUI.Label(new Rect(pad + x, y + 1f, w, height), text, wrapStyle);
            GUI.contentColor = Color.white;
        }
        y += height;
    }

    // "Futa · Breeder · Grabs 2": sex in its colour, breeder (with what it means in the details) only where it does
    // something (not males, not Clutch), grabs.
    private static string SexBreederGrabs(KoboldGenes g, bool details) {
        string sex;
        switch (g.sex) {
            case KoboldGenes.Sex.Female: sex = "<color=#FF9EC4>Female</color>"; break;
            case KoboldGenes.Sex.Male: sex = "<color=#6EC6FF>Male</color>"; break;
            default: sex = "<color=#D9B3FF>Futa</color>"; break;
        }
        string breeder = "";
        if (g.breeder && g.sex != KoboldGenes.Sex.Male && g.keyword != KoboldKeyword.Clutch) {
            breeder = details ? " · <color=#FFB6E0>Breeder</color> (many small eggs, laid anywhere)" : " · <color=#FFB6E0>Breeder</color>";
        }
        return $"{sex}{breeder} · <color={grabsColor}>Grabs {g.grabCount}</color>";
    }

    // The belly: how full (with what the vagina holds on top) and everything in it.
    private void BellyRows(bool paint, ref float y) {
        ReagentContents belly = target.bellyContainer != null ? target.bellyContainer.GetContents() : null;
        if (belly == null) {
            return;
        }
        string heldText = HeldText(BellyStream.Hole.Vagina, "vagina") + HeldText(BellyStream.Hole.Anus, "anus")
            + HeldText(BellyStream.Hole.Mouth, "mouth");
        Wrapped(0f, ref y, width, $"Belly {belly.volume:0.0} / {Capacity(belly.GetMaxVolume())}{heldText}", labelColor, paint);
        ReagentRows(belly, paint, ref y);
    }

    // Too much cum a hole holds back (BellyFlow), or nothing.
    private string HeldText(BellyStream.Hole hole, string holeName) {
        float held = target.bellyFlow != null ? target.bellyFlow.HeldIn(hole) : 0f;
        return held >= 0.05f ? $" <color=#C8A0FF>+{held:0.0} held in the {holeName}</color>" : "";
    }

    // Names and colours of the rows in both levels.
    private static string TraitName(KoboldGenes.Trait trait) {
        switch (trait) {
            case KoboldGenes.Trait.Breast: return "Boobs";
            case KoboldGenes.Trait.Dick: return "Dick";
            default: return KoboldGenes.traitNames[(int)trait];
        }
    }

    private static Color TraitColor(KoboldGenes.Trait trait) {
        switch (trait) {
            case KoboldGenes.Trait.Breast: return boobsColor;
            case KoboldGenes.Trait.Dick: return dickColor;
            case KoboldGenes.Trait.Balls: return ballsColor;
            case KoboldGenes.Trait.Size: return sizeColor;
            default: return labelColor;
        }
    }

    // The keyword's name in its colour, with a star if the kobold got it as a mutant just now.
    private static string KeywordName(KoboldGenes g) {
        KeywordBase keyword = KoboldKeywords.Get(g.keyword);
        string name = keyword != null ? $"<color={keyword.Color}>{keyword.Name}</color>" : g.keyword.ToString();
        return (g.HasNewKeyword ? "★ " : "") + name;
    }

    // " · heat 23 · wave 40 %": what the keyword shows about itself right now, purple; empty if nothing.
    private string KeywordStatus(KoboldGenes g) {
        string status = target.keywordEffects != null ? target.keywordEffects.Status(g.keyword) : null;
        return string.IsNullOrEmpty(status) ? "" : $" · <color=#C8A0FF>{status}</color>";
    }

    // Default level: the breeding juice as a coloured sign (green inherit, blue boost, orange shrink).
    private static string JuiceSign(KoboldGenes.JuiceMark mark) {
        switch (mark) {
            case KoboldGenes.JuiceMark.Inherit: return "<color=#7DFC7D>●</color>";
            case KoboldGenes.JuiceMark.Boost: return "<color=#8FD8FF>▲</color>";
            case KoboldGenes.JuiceMark.Shrink: return "<color=#FFB070>▼</color>";
            default: return "";
        }
    }

    // Default level: the mutation as stars in the colour of its strength, with the direction.
    private static string MutationSign(KoboldGenes g, KoboldGenes.Trait trait) {
        if (!g.IsMutated(trait)) {
            return "";
        }
        int direction = g.GetMutationDirection(trait);
        string arrow = direction > 0 ? "▲" : direction < 0 ? "▼" : "";
        switch (g.GetMutationTier(trait)) {
            case 2: return $"<color=#FF8C33><b>★★{arrow}</b></color>";
            case 3: return $"<color=#FF4DD9><b>★★★{arrow}</b></color>";
            default: return $"<color=#FFD94D><b>★{arrow}</b></color>";
        }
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
