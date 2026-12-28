// Cannon: cums in a few huge spurts (a third as many pulses, each three times as much and slower) with a bigger load.
public class CannonKeyword : KeywordBase {
    private const int pulseFactor = 3;
    private const float loadMultiplier = 1.5f;

    public override KoboldKeyword Id => KoboldKeyword.Cannon;
    public override string Name => "Cannon";
    public override string Description => "cums in a few huge spurts";
    public override string Color => "#FF5E5E";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Dick;
    public override int BoostTier => 3;
    public override float Minimum => 30f;

    public override int PulseFactor => pulseFactor;
    public override float LoadMultiplier(float minutesSinceLastOrgasm) => loadMultiplier;
}
