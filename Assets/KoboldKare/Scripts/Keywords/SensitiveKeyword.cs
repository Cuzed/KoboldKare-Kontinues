// Sensitive: gets aroused by being held.
public class SensitiveKeyword : KeywordBase {
    private const float stimulationPerSecond = 0.5f;   // while held

    public override KoboldKeyword Id => KoboldKeyword.Sensitive;
    public override string Name => "Sensitive";
    public override string Description => "gets aroused by being held";
    public override string Color => "#FFC0CB";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Breast;
    public override int BoostTier => 1;

    public override void Tick(float dt) {
        if (IsMine && Self.grabbed) {
            Self.AddStimulation(stimulationPerSecond * dt);
        }
    }
}
