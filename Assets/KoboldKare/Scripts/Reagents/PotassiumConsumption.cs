using UnityEngine;

// KoboldKare Kontinues: potassium (bananas) turns cum in the belly into egg mass, the only way cum becomes eggs:
// 1 potassium + 1 cum = 4 egg mass, as it is digested. A banana (20) makes 80 egg mass. Potassium digested without cum
// in the belly is simply gone.
// - Costs energy: 1 per 5 cum. It never takes the last 1 energy; then it only goes on as fast as resting would bring
//   energy back, and the potassium waits.
// - Only partners' cum, booked to the partner it came from (see BellyFathers). A kobold's own cum, males and kobolds
//   whose keyword feeds on cum (Succubus) make no eggs.
// - Egg mass takes four times the space of the cum it came from: in a full belly it pushes cum out
//   (Kobold.ProcessReagents, BellyFlow.Displace).
[System.Serializable]
public class PotassiumConsumption : ReagentConsumptionEvent {
    private const float eggsPerCum = 4f;
    private const float energyPerCum = 0.2f;
    private const float keepsEnergy = 1f;
    private const float restEnergy = 0.025f;   // per digestion (2 s), like resting (Kobold.ProcessReagents)

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
        if (k == null || !CumConsumption.CanMakeEggs(k) || !ReagentDatabase.TryGetAsset("Cum", out var cum)
            || !ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            return;
        }
        float inBelly = k.bellyContainer.GetVolumeOf(cum);
        float partners = Mathf.Max(inBelly + k.CumBeingDigested - k.OwnCumInBelly, 0f);
        float wanted = Mathf.Min(amountProcessed, partners, inBelly);
        if (wanted <= 0f) {
            return;
        }
        float spare = Mathf.Max(energy - keepsEnergy, 0f);
        float turned = Mathf.Min(wanted, (spare + restEnergy) / energyPerCum);
        energy -= Mathf.Min(turned * energyPerCum, spare);
        amountProcessed -= wanted - turned;   // the potassium there was no energy for stays in the belly
        k.bellyContainer.OverrideReagent(cum, inBelly - turned);
        k.fathers.Digest(turned, partners - turned, eggsPerCum);
        addBack.AddMix(egg.GetReagent(turned * eggsPerCum));
    }
}
