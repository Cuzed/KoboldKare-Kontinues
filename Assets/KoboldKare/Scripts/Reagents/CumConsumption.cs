using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[System.Serializable]
public class CumConsumption : ReagentConsumptionEvent {
    private const float eggsPerCum = 4f;
    [SerializeField]
    ScriptableReagent eggReagent;
    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
        if (k == null) {
            addBack.AddMix(eggReagent.GetReagent(amountProcessed * eggsPerCum));
            return;
        }
        // KoboldKare Kontinues: a kobold's own cum only gives energy, no egg mass. Partner cum becomes egg mass,
        // booked to the partner it came from (see BellyFathers).
        float left = k.bellyContainer.GetVolumeOf(scriptableReagent);
        float ownShare = k.TakeOwnCumShare(amountProcessed, left);
        float foreignProcessed = amountProcessed * (1f - ownShare);
        k.fathers.Digest(foreignProcessed, Mathf.Max(left - k.OwnCumInBelly, 0f), eggsPerCum);
        addBack.AddMix(eggReagent.GetReagent(foreignProcessed * eggsPerCum));
    }
}
