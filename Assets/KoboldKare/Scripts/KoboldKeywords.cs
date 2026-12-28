using System;
using UnityEngine;

// KoboldKare Kontinues: keywords are rare traits a kobold can only get by mutation (see KoboldGenes.Mix).
// - A mutation triggers a keyword in keywordChance of the cases; all keywords are equally likely. The keyword then
//   decides that mutation (its dick rule, body boost, minimum, new colour) instead of the usual random one.
// - A kobold has at most one keyword; a new one replaces the old.
// - It is only passed on between clones: when the child copies the keyword parent and both parents differ by less
//   than cloneDistance (dick type not counted). Otherwise the child has none.
// - Minimums only apply at the mutation itself; later juices may move the value anywhere.
// Each keyword is described once in `definitions` (mutation part); what it does in play (live part) is in
// KoboldKeywordEffects. To add a keyword: add it to the enum, give it a definition, and add its live effect there.
public enum KoboldKeyword : byte {
    None = 0,
    Inflator,
    Inflatee,
    Cannon,
    Swell,
    Chameleon,
    Sensitive,
    Echo,
    Hot,
    Aphrodisiac,
    Nourishing,
    Hyper,
    Leaker,
}

public static class KoboldKeywords {
    public enum DickRule { Keep, Ensure, Remove }

    public class Definition {
        public string name;
        public string description;              // short, for the gene view
        public string color = "#7FE0FF";         // gene view tag colour
        public DickRule dick = DickRule.Keep;
        public KoboldGenes.Trait? boostTrait;    // body trait the mutation boosts (always grows)
        public int boostTier;                    // 1 noticeable, 2 strong, 3 extreme
        public float minimum;                    // boostTrait is at least this after the mutation
        public bool newColor;
    }

    // --- Tuning ---
    public static float keywordChance = 0.6f;    // share of mutations that trigger a keyword
    public static float cloneDistance = 0.08f;   // parents closer than this (without dick type) count as clones

    private static readonly Definition[] definitions = {
        null, // None
        new Definition { name = "Inflator", description = "cums so much it stretches the partner's stomach", color = "#FF9F43",
            dick = DickRule.Ensure, boostTrait = KoboldGenes.Trait.Balls, boostTier = 3, minimum = 30f },
        new Definition { name = "Inflatee", description = "breasts swell with what's in the belly", color = "#FF7FD0",
            dick = DickRule.Remove, boostTrait = KoboldGenes.Trait.Stomach, boostTier = 3, minimum = 40f },
        new Definition { name = "Cannon", description = "cums in one long, strong stream", color = "#FF5E5E",
            dick = DickRule.Ensure, boostTrait = KoboldGenes.Trait.Dick, boostTier = 3, minimum = 30f },
        new Definition { name = "Swell", description = "dick grows with arousal, more with bigger balls", color = "#FFB347",
            dick = DickRule.Ensure },
        new Definition { name = "Chameleon", description = "takes on the last partner's colour", color = "#7CFC9A",
            newColor = true },
        new Definition { name = "Sensitive", description = "gets aroused by being held", color = "#FFC0CB",
            boostTrait = KoboldGenes.Trait.Breast, boostTier = 1 },
        new Definition { name = "Echo", description = "partners cum along", color = "#B39DFF" },
        new Definition { name = "Hot", description = "arouses kobolds nearby", color = "#FF6F3C" },
        new Definition { name = "Aphrodisiac", description = "cum arouses the receiver", color = "#E17FFF",
            dick = DickRule.Ensure, boostTrait = KoboldGenes.Trait.Balls, boostTier = 1 },
        new Definition { name = "Nourishing", description = "cum gives the receiver energy", color = "#9EE06B",
            dick = DickRule.Ensure, boostTrait = KoboldGenes.Trait.Balls, boostTier = 1 },
        new Definition { name = "Hyper", description = "bigger loads the longer since cumming", color = "#FFE066",
            dick = DickRule.Ensure, boostTrait = KoboldGenes.Trait.Balls, boostTier = 2 },
        new Definition { name = "Leaker", description = "leaks cum into the partner during sex", color = "#BFE9FF",
            dick = DickRule.Ensure },
    };

    public static int Count => definitions.Length - 1;

    public static Definition Get(KoboldKeyword keyword) {
        int i = (int)keyword;
        return i > 0 && i < definitions.Length ? definitions[i] : null;
    }

    public static string Name(KoboldKeyword keyword) {
        return Get(keyword)?.name ?? "None";
    }

    public static KoboldKeyword Random() {
        return (KoboldKeyword)UnityEngine.Random.Range(1, definitions.Length);
    }

    // By name, case ignored (for saves and /sculpt).
    public static bool TryParse(string text, out KoboldKeyword keyword) {
        keyword = KoboldKeyword.None;
        if (string.IsNullOrEmpty(text)) {
            return false;
        }
        return Enum.TryParse(text, true, out keyword) && Enum.IsDefined(typeof(KoboldKeyword), keyword);
    }

    // Tag for the gene view, e.g. "<color=#FF9F43>Inflator</color> (cums so much ...)".
    public static string RichText(KoboldKeyword keyword) {
        Definition d = Get(keyword);
        return d == null ? "" : $"<color={d.color}>{d.name}</color> ({d.description})";
    }
}
