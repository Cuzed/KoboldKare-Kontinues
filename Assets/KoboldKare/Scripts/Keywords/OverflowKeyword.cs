// Overflow: once its belly is (nearly) full, cum runs back out of it in a visible stream instead of just stopping.
public class OverflowKeyword : KeywordBase {
    private const float fullShare = 0.95f;       // starts leaking from this share of the stomach
    private const float leakPerSecond = 2f;      // cum units leaving the belly per second
    private const float leakInterval = 0.25f;    // the belly is changed this often (owner)
    private const float streamInterval = 0.4f;   // a new stream is shown this often (every client)

    public override KoboldKeyword Id => KoboldKeyword.Overflow;
    public override string Name => "Overflow";
    public override string Description => "a full belly runs over";
    public override string Color => "#E8F4FF";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 1;

    private float leakTimer;
    private float streamTimer;

    public override void Tick(float dt) {
        GenericReagentContainer belly = Self.bellyContainer;
        if (belly == null || belly.maxVolume <= 0f || BellyVolumeOf("Cum") < 0.01f || belly.volume < belly.maxVolume * fullShare) {
            leakTimer = 0f;
            return;
        }
        leakTimer += dt;
        if (leakTimer >= leakInterval) {
            BellyStream.Drain(Self, leakPerSecond * leakTimer);
            leakTimer = 0f;
        }
        streamTimer -= dt;
        if (streamTimer <= 0f) {
            streamTimer = streamInterval;
            BellyStream.Show(Self, leakPerSecond * streamInterval);
        }
    }
}
