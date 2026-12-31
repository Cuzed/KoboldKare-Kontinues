// Thick: its cum is so thick it hardly runs out: every hole holds back twice as much of it, and it runs out three
// times slower, in thick drops (the numbers are in BellyFlow).
public class ThickKeyword : KeywordBase {
    public override KoboldKeyword Id => KoboldKeyword.Thick;
    public override string Name => "Thick";
    public override string Description => "thick cum that hardly runs out";
    public override string Color => "#F5F0DC";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 1;

    public override bool ThickCum => true;
}
