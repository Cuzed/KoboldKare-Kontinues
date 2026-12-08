using UnityEngine;

// KoboldKare Kontinues: breeding tonics. Drinking one shifts the drinker's dominance or trend for one trait group,
// permanently (it is part of the genes, so it is inherited). Tonics only get you so far (see the limits below);
// everything beyond that has to be bred.
[System.Serializable]
public class BreedingTonicConsumption : ReagentConsumptionMetabolize {
    public enum Group { Dick, Breast, Balls, Size }
    public enum Kind { Dominance, Trend }

    // One portion = one fruit's juice (20) plus the same amount of base (cum or scrambled egg) = 40 units of tonic.
    public const float portion = 40f;
    public const float dominancePerPortion = 10f;
    public const float trendPerPortion = 0.1f;
    // Tonics never push past these; higher (or lower) values can only be bred.
    public const float maxTonicDominance = 200f;
    public const float minTonicDominance = 56f;
    public const float maxTonicTrend = 0.6f;

    public override bool IsPermanent => true;

    public Group group;
    public Kind kind;
    [Tooltip("+1 raises, -1 lowers.")]
    public float direction = 1f;

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
        if (amountProcessed <= 0f || genes == null) {
            return;
        }
        float portions = amountProcessed / portion;
        genes = genes.With();
        if (kind == Kind.Dominance) {
            ref byte dominance = ref DominanceOf(genes);
            dominance = MoveDominance(dominance, direction * dominancePerPortion * portions,
                direction > 0f ? maxTonicDominance : minTonicDominance);
        } else {
            ref float trend = ref TrendOf(genes);
            trend = MoveTrend(trend, direction * trendPerPortion * portions, direction > 0f ? maxTonicTrend : -maxTonicTrend);
        }
    }

    private ref byte DominanceOf(KoboldGenes genes) {
        switch (group) {
            case Group.Dick: return ref genes.dickDominance;
            case Group.Breast: return ref genes.breastDominance;
            case Group.Balls: return ref genes.ballDominance;
            default: return ref genes.sizeDominance;
        }
    }

    private ref float TrendOf(KoboldGenes genes) {
        switch (group) {
            case Group.Dick: return ref genes.dickTrend;
            case Group.Breast: return ref genes.breastTrend;
            case Group.Balls: return ref genes.ballTrend;
            default: return ref genes.sizeTrend;
        }
    }

    // Moves towards the limit, but never past it, and never pulls back a value that was bred beyond it.
    private static float MoveTrend(float trend, float delta, float limit) {
        if (delta > 0f) {
            return trend >= limit ? trend : Mathf.Min(trend + delta, limit);
        }
        return trend <= limit ? trend : Mathf.Max(trend + delta, limit);
    }

    private static byte MoveDominance(byte dominance, float delta, float limit) {
        if (delta > 0f) {
            return dominance >= limit ? dominance : (byte)Mathf.Min(dominance + RoundRandom(delta), limit);
        }
        return dominance <= limit ? dominance : (byte)Mathf.Max(dominance + RoundRandom(delta), limit);
    }

    // Kobolds digest a little at a time, so each step is often less than 1 dominance point. Rounding randomly
    // (0.3 -> 1 with 30% chance) keeps the average right instead of rounding every small step away.
    public static int RoundRandom(float value) {
        int whole = Mathf.FloorToInt(value);
        return whole + (Random.Range(0f, 1f) < value - whole ? 1 : 0);
    }
}

// KoboldKare Kontinues: calming tonic. Moves every trend towards 0 and every dominance towards neutral
// in fixed steps per portion, so enough of it resets a kobold exactly.
[System.Serializable]
public class BreedingResetConsumption : ReagentConsumptionMetabolize {
    // One portion = 20 cum + 20 love + 20 ice.
    public const float portion = 60f;
    public const float trendStepPerPortion = 0.2f;
    public const float dominanceStepPerPortion = 25f;

    public override bool IsPermanent => true;

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
        if (amountProcessed <= 0f || genes == null) {
            return;
        }
        float portions = amountProcessed / portion;
        float trendStep = trendStepPerPortion * portions;
        float dominanceStep = dominanceStepPerPortion * portions;
        genes = genes.With();

        genes.hueTrend = Mathf.MoveTowards(genes.hueTrend, 0f, trendStep);
        genes.brightnessTrend = Mathf.MoveTowards(genes.brightnessTrend, 0f, trendStep);
        genes.saturationTrend = Mathf.MoveTowards(genes.saturationTrend, 0f, trendStep);
        genes.breastTrend = Mathf.MoveTowards(genes.breastTrend, 0f, trendStep);
        genes.dickTrend = Mathf.MoveTowards(genes.dickTrend, 0f, trendStep);
        genes.thicknessTrend = Mathf.MoveTowards(genes.thicknessTrend, 0f, trendStep);
        genes.ballTrend = Mathf.MoveTowards(genes.ballTrend, 0f, trendStep);
        genes.sizeTrend = Mathf.MoveTowards(genes.sizeTrend, 0f, trendStep);
        genes.fatTrend = Mathf.MoveTowards(genes.fatTrend, 0f, trendStep);

        genes.colorDominance = Neutralize(genes.colorDominance, dominanceStep);
        genes.sizeDominance = Neutralize(genes.sizeDominance, dominanceStep);
        genes.fatDominance = Neutralize(genes.fatDominance, dominanceStep);
        genes.breastDominance = Neutralize(genes.breastDominance, dominanceStep);
        genes.dickDominance = Neutralize(genes.dickDominance, dominanceStep);
        genes.dickTypeDominance = Neutralize(genes.dickTypeDominance, dominanceStep);
        genes.ballDominance = Neutralize(genes.ballDominance, dominanceStep);
    }

    private static byte Neutralize(byte dominance, float step) {
        int amount = BreedingTonicConsumption.RoundRandom(step);
        return (byte)Mathf.RoundToInt(Mathf.MoveTowards(dominance, KoboldGenes.DefaultDominance, amount));
    }
}
