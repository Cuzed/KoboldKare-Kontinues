using UnityEngine;

// KoboldKare Kontinues: breeding juices. A juice is absorbed into the drinker's metabolism and stays there for good
// (it keeps its metabolism space, so the metabolism decides how many juices a kobold can carry). It marks one trait
// for all of the drinker's children (see KoboldGenes.Mix):
//   Inherit - this trait comes from me (chance = strength), whichever parent the rest of the child copies.
//   Boost   - my value plus (share x strength) of the partner's value.
//   Shrink  - my value minus an amount that is bigger the smaller the partner's value is (x strength).
// Strength = absorbed amount / fullDose. A kobold takes up at most fullDose of each juice; the rest stays in the belly.
// Children start without juices.
[System.Serializable]
public class BreedingJuiceConsumption : ReagentConsumptionMetabolize {
    // One portion of ingredient (20) plus one of base (20).
    public const float fullDose = 40f;
    // Less than this much in the metabolism doesn't count.
    public const float minActiveVolume = 0.5f;

    public KoboldGenes.Trait trait;
    public KoboldGenes.JuiceMark mark = KoboldGenes.JuiceMark.Inherit;

    public override bool IsPermanent => true;

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        // Only up to a full dose is absorbed; what isn't processed stays in the belly.
        float absorbed = k.metabolizedContents.GetVolumeOf((byte)ReagentDatabase.GetID(scriptableReagent));
        amountProcessed = Mathf.Min(amountProcessed, Mathf.Max(fullDose - absorbed, 0f));
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
    }

    private static readonly float[] strongest = new float[KoboldGenes.TraitCount];

    // Sets the genes' juice marks and strengths from what is in the metabolism. If two juices for the same trait
    // are in there, the one with more volume counts.
    public static KoboldGenes UpdateMarks(KoboldGenes genes, ReagentContents metabolized) {
        if (genes == null || metabolized == null) {
            return genes;
        }
        uint marks = 0;
        ulong strengths = 0;
        System.Array.Clear(strongest, 0, strongest.Length);
        foreach (var reagent in metabolized) {
            if (reagent.volume < minActiveVolume || !ReagentDatabase.TryGetAsset(reagent.id, out var asset)) {
                continue;
            }
            if (asset.GetConsumptionEvent() is BreedingJuiceConsumption juice && reagent.volume > strongest[(int)juice.trait]) {
                strongest[(int)juice.trait] = reagent.volume;
                marks = KoboldGenes.SetMark(marks, juice.trait, juice.mark);
                strengths = KoboldGenes.SetStrength(strengths, juice.trait, reagent.volume / fullDose);
            }
        }
        if (marks == genes.juiceMarks && strengths == genes.juiceStrengths) {
            return genes;
        }
        KoboldGenes g = genes.With();
        g.juiceMarks = marks;
        g.juiceStrengths = strengths;
        return g;
    }
}
