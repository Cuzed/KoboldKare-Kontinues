using System;
using System.Collections.Generic;
using UnityEngine;

// KoboldKare Kontinues: keywords are rare traits a kobold can only get by mutation (see KoboldGenes.Mix).
// - A mutant gets only a normal mutation, only a keyword, or both, a third of the time each (KoboldGenes.Mix);
//   all keywords are equally likely. The keyword brings its own changes (dick rule, body boost, minimum, colour).
// - A kobold has at most one keyword; a new one replaces the old.
// - It is only passed on between close relatives ("clones" in the code): when the child copies the keyword parent
//   and both parents differ by less than cloneDistance (dick type not counted). Otherwise the child has none.
// - Minimums only apply at the mutation itself; later juices may move the value anywhere.
//
// Each keyword lives in its own file in this folder (a KeywordBase subclass). To add one:
//   1. add it to the KoboldKeyword enum below (at the end; saves store the name, so the order may change),
//   2. write its class (copy a similar keyword),
//   3. add it to `all` below.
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
    Tight,
    Tease,
    Succubus,
    Throb,
    Mirror,
    Thick,
    Bottomless,
    Dairy,
    Gusher,
    Clutch,
    Furnace,
}

public static class KoboldKeywords {
    // --- Tuning ---
    public static float cloneDistance = 0.25f;   // parents closer than this (without dick type) pass the keyword on

    // Makes a fresh instance of each keyword.
    private static readonly Func<KeywordBase>[] all = {
        () => new InflatorKeyword(),
        () => new InflateeKeyword(),
        () => new CannonKeyword(),
        () => new SwellKeyword(),
        () => new ChameleonKeyword(),
        () => new SensitiveKeyword(),
        () => new EchoKeyword(),
        () => new HotKeyword(),
        () => new AphrodisiacKeyword(),
        () => new NourishingKeyword(),
        () => new HyperKeyword(),
        () => new LeakerKeyword(),
        () => new TightKeyword(),
        () => new TeaseKeyword(),
        () => new SuccubusKeyword(),
        () => new ThrobKeyword(),
        () => new MirrorKeyword(),
        () => new ThickKeyword(),
        () => new BottomlessKeyword(),
        () => new DairyKeyword(),
        () => new GusherKeyword(),
        () => new ClutchKeyword(),
        () => new FurnaceKeyword(),
    };

    private static Dictionary<KoboldKeyword, Func<KeywordBase>> factories;
    private static Dictionary<KoboldKeyword, KeywordBase> shared;
    private static List<KoboldKeyword> available;

    private static void Build() {
        if (shared != null) {
            return;
        }
        factories = new Dictionary<KoboldKeyword, Func<KeywordBase>>();
        shared = new Dictionary<KoboldKeyword, KeywordBase>();
        available = new List<KoboldKeyword>();
        foreach (var create in all) {
            KeywordBase keyword = create();
            if (shared.ContainsKey(keyword.Id)) {
                Debug.LogError($"[Keywords] {keyword.Id} is registered twice.");
                continue;
            }
            factories[keyword.Id] = create;
            shared[keyword.Id] = keyword;
            available.Add(keyword.Id);
        }
        foreach (KoboldKeyword id in Enum.GetValues(typeof(KoboldKeyword))) {
            if (id != KoboldKeyword.None && !shared.ContainsKey(id)) {
                Debug.LogError($"[Keywords] {id} has no class in KoboldKeywords.all.");
            }
        }
    }

    // The shared instance: for mutation questions, names, and effects on others. Null for None.
    public static KeywordBase Get(KoboldKeyword keyword) {
        Build();
        return shared.TryGetValue(keyword, out var k) ? k : null;
    }

    // A new instance for one kobold. Null for None.
    public static KeywordBase Create(KoboldKeyword keyword, Kobold kobold) {
        Build();
        if (!factories.TryGetValue(keyword, out var create)) {
            return null;
        }
        KeywordBase instance = create();
        instance.Attach(kobold);
        return instance;
    }

    public static int Count => (int)Enum.GetValues(typeof(KoboldKeyword)).Length - 1;

    public static string Name(KoboldKeyword keyword) {
        return Get(keyword)?.Name ?? "None";
    }

    public static KoboldKeyword Random() {
        Build();
        return available[UnityEngine.Random.Range(0, available.Count)];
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
        KeywordBase k = Get(keyword);
        return k == null ? "" : $"<color={k.Color}>{k.Name}</color> ({k.Description})";
    }
}
