// Cannon: cums in one long, strong stream (many short pulses over the same time) with a bigger load.
public class CannonKeyword : KeywordBase {
    private const int streamFactor = 5;
    private const float loadMultiplier = 1.5f;

    public override KoboldKeyword Id => KoboldKeyword.Cannon;
    public override string Name => "Cannon";
    public override string Description => "cums in one long, strong stream";
    public override string Color => "#FF5E5E";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Dick;
    public override int BoostTier => 3;
    public override float Minimum => 30f;

    public override int StreamFactor => streamFactor;
    public override float LoadMultiplier(float minutesSinceLastOrgasm) => loadMultiplier;
}
