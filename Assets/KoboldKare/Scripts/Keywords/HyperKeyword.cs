using UnityEngine;

// Hyper: the longer since it last came, the bigger the load.
public class HyperKeyword : KeywordBase {
    private const float perMinute = 0.1f;      // +10 % per minute ...
    private const float maxMultiplier = 3f;    // ... up to x3

    public override KoboldKeyword Id => KoboldKeyword.Hyper;
    public override string Name => "Hyper";
    public override string Description => "bigger loads the longer since cumming";
    public override string Color => "#FFE066";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 2;

    public override float LoadMultiplier(float minutesSinceLastOrgasm) {
        return Mathf.Min(1f + perMinute * minutesSinceLastOrgasm, maxMultiplier);
    }
}
