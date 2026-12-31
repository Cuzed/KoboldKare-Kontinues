using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[System.Serializable]
public class CumConsumption : ReagentConsumptionEvent {
    private const float eggsPerCum = 4f;
    [SerializeField]
    ScriptableReagent eggReagent;
    // KoboldKare Kontinues: cum stays cum. It leaves the belly by running out (BellyFlow), or potassium turns it into
    // egg mass (PotassiumConsumption). Only males (the last bit that doesn't run out) and kobolds whose keyword feeds on
    // cum (Succubus) digest it, for energy.
    public static bool CanMakeEggs(Kobold k) {
        bool isMale = k.GetGenes() != null && k.GetGenes().sex == KoboldGenes.Sex.Male;
        return !isMale && !KoboldKeywordEffects.NoEggsFromCum(k);
    }

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        if (k != null && CanMakeEggs(k)) {
            amountProcessed = 0f;
            return;
        }
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
        if (k == null) {
            addBack.AddMix(eggReagent.GetReagent(amountProcessed * eggsPerCum));
            return;
        }
        k.TakeOwnCumShare(amountProcessed, k.bellyContainer.GetVolumeOf(scriptableReagent));
    }
}
