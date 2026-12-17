using UnityEngine;

// KoboldKare Kontinues: dick stretch / squash juice. Changes the drinker's bred dick shape directly and for good, so
// its children inherit it: 1 point (as shown in the gene view, 0..20) per 10 units, longer and thinner (stretch) or
// shorter and thicker (squash). The juice is used up, it doesn't stay in the metabolism.
[System.Serializable]
public class DickShapeConsumption : ReagentConsumptionEvent {
    // Shape points per unit, in gene view points (1 point = 1/20 of the 0..1 range). Negative = squash.
    public float pointsPerUnit = 0.1f;
    private const float pointsToShape = 1f / 20f;

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        // Change the bred value (shape without the temporary boost from other food) and keep the boost as it is.
        // Lowering the boost by the same amount cancels out TemporaryBodyEffects.RecordBoosts, which would
        // otherwise count this change as temporary.
        float bred = genes.dickThickness - genes.thicknessBoost;
        float newBred = Mathf.Clamp01(bred + amountProcessed * pointsPerUnit * pointsToShape);
        genes.dickThickness += newBred - bred;
        genes.thicknessBoost -= newBred - bred;
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
    }
}
