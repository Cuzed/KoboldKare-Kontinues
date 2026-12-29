// Bottomless: when its belly is full, a quarter of what is too much stretches its stomach for good (and goes in);
// the rest runs out as usual. Every overfilling makes it a bit bigger.
public class BottomlessKeyword : KeywordBase {
    private const float stretchShare = 0.25f;

    public override KoboldKeyword Id => KoboldKeyword.Bottomless;
    public override string Name => "Bottomless";
    public override string Description => "a full belly slowly stretches for good";
    public override string Color => "#9F8CFF";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 1;

    public override float FullBellyStretchShare => stretchShare;
}
