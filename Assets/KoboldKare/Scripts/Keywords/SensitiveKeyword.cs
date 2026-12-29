// Sensitive: gets aroused by being held: carried, held with the precision grab (shift) or pinned.
public class SensitiveKeyword : KeywordBase {
    private const float stimulationPerSecond = 0.5f;   // while held

    public override KoboldKeyword Id => KoboldKeyword.Sensitive;
    public override string Name => "Sensitive";
    public override string Description => "gets aroused by being held or pinned";
    public override string Color => "#FFC0CB";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Breast;
    public override int BoostTier => 1;

    public override void Tick(float dt) {
        if (IsMine && (Self.grabbed || PrecisionGrabber.IsHoldingOrPinning(Self))) {
            Self.AddStimulation(stimulationPerSecond * dt);
        }
    }
}
