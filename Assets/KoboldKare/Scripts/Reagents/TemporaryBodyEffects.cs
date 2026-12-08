using System.Collections.Generic;
using UnityEngine;

// KoboldKare Kontinues: makes what body juices (fruits, mushrooms, growth serum, ...) do to a kobold temporary.
// - Whatever a meal changes on breast, dick size, dick shape, balls or body size is recorded as a boost
//   on top of the bred value (KoboldGenes.*Boost); only the bred value is inherited.
// - The metabolism (Kobold.metabolizedContents) empties again at a fixed rate, except for permanent reagents
//   (breeding tonics), which keep their space forever. All boosts shrink in the same proportion as the
//   temporary part of the metabolism, so they reach exactly 0 when it is empty.
public static class TemporaryBodyEffects {
    private const string decayPref = "KontinuesMetabolismDecayPerMinute";
    public const float defaultDecayPerMinute = 2f;
    private const float epsilon = 0.001f;

    // Units of metabolism freed per minute of play. Adjustable with /metabolism, remembered between sessions.
    public static float DecayPerMinute {
        get => PlayerPrefs.GetFloat(decayPref, defaultDecayPerMinute);
        set => PlayerPrefs.SetFloat(decayPref, Mathf.Max(0f, value));
    }

    public struct BodySnapshot {
        public float breast, dick, thickness, balls, size;
    }

    public static BodySnapshot Snapshot(KoboldGenes genes) {
        return new BodySnapshot {
            breast = genes.breastSize,
            dick = genes.dickSize,
            thickness = genes.dickThickness,
            balls = genes.ballSize,
            size = genes.baseSize,
        };
    }

    // Everything that changed since the snapshot counts as a temporary boost.
    public static KoboldGenes RecordBoosts(KoboldGenes genes, BodySnapshot before) {
        if (genes.breastSize == before.breast && genes.dickSize == before.dick && genes.dickThickness == before.thickness
            && genes.ballSize == before.balls && genes.baseSize == before.size) {
            return genes;
        }
        KoboldGenes g = genes.With();
        g.breastBoost += g.breastSize - before.breast;
        g.dickBoost += g.dickSize - before.dick;
        g.thicknessBoost += g.dickThickness - before.thickness;
        g.ballBoost += g.ballSize - before.balls;
        g.sizeBoost += g.baseSize - before.size;
        return g;
    }

    public static bool IsPermanent(byte reagentId) {
        return ReagentDatabase.TryGetAsset(reagentId, out var reagent)
               && reagent.GetConsumptionEvent() is ReagentConsumptionMetabolize metabolize
               && metabolize.IsPermanent;
    }

    public static float TemporaryVolume(ReagentContents metabolized) {
        float volume = 0f;
        foreach (var reagent in metabolized) {
            if (!IsPermanent(reagent.id)) {
                volume += reagent.volume;
            }
        }
        return volume;
    }

    // Frees deltaTime worth of metabolism and fades the boosts by the same share. Returns the new genes.
    public static KoboldGenes Decay(KoboldGenes genes, ReagentContents metabolized, float deltaTime) {
        float amount = DecayPerMinute / 60f * deltaTime;
        if (amount <= 0f || genes == null) {
            return genes;
        }
        float temporary = TemporaryVolume(metabolized);
        bool boosted = genes.HasBoosts();
        if (temporary <= epsilon && !boosted) {
            return genes;
        }

        // Share of the temporary metabolism freed this step. Without any temporary metabolism left
        // (old saves, mods changing the body without using metabolism) boosts fade as if it were full.
        float share = temporary > epsilon
            ? Mathf.Clamp01(amount / temporary)
            : Mathf.Clamp01(amount / Mathf.Max(metabolized.GetMaxVolume(), 1f));

        if (temporary > epsilon) {
            var ids = new List<byte>();
            foreach (var reagent in metabolized) {
                if (!IsPermanent(reagent.id) && reagent.volume > 0f) {
                    ids.Add(reagent.id);
                }
            }
            foreach (byte id in ids) {
                float left = metabolized.GetVolumeOf(id) * (1f - share);
                metabolized.OverrideReagent(id, left < epsilon ? 0f : left);
            }
            metabolized.changed?.Invoke(metabolized);
        }

        if (!boosted) {
            return genes;
        }
        KoboldGenes g = genes.With();
        Fade(ref g.breastSize, ref g.breastBoost, share);
        Fade(ref g.dickSize, ref g.dickBoost, share);
        Fade(ref g.dickThickness, ref g.thicknessBoost, share);
        Fade(ref g.ballSize, ref g.ballBoost, share);
        Fade(ref g.baseSize, ref g.sizeBoost, share);
        return g;
    }

    private static void Fade(ref float value, ref float boost, float share) {
        float removed = Mathf.Abs(boost) < epsilon ? boost : boost * share;
        value -= removed;
        boost -= removed;
    }
}
