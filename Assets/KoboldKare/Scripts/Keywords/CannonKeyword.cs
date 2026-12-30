// Cannon: cums in one long gush with a bigger load: an eighth as many pulses, each eight times as much and about
// three times as long, and each sends a stream that lasts the whole pulse, so they join (see DickDescriptor).
public class CannonKeyword : KeywordBase {
    private const int pulseFactor = 8;
    private const float loadMultiplier = 1.5f;

    public override KoboldKeyword Id => KoboldKeyword.Cannon;
    public override string Name => "Cannon";
    public override string Description => "cums in one long gush";
    public override string Color => "#FF5E5E";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Dick;
    public override int BoostTier => 3;
    public override float Minimum => 30f;

    public override int PulseFactor => pulseFactor;
    public override float LoadMultiplier => loadMultiplier;
}
