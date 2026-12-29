// Clutch: lays its eggs as a clutch: the egg mass is always split into several eggs (like a breeder; Clutch replaces
// breeder, the two don't add up), and they come out quickly one after another for one energy (see OvipositionSpot).
public class ClutchKeyword : KeywordBase {
    public override KoboldKeyword Id => KoboldKeyword.Clutch;
    public override string Name => "Clutch";
    public override string Description => "lays a whole clutch of eggs at once";
    public override string Color => "#E8D28A";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 1;

    public override bool LaysClutch => true;
}
