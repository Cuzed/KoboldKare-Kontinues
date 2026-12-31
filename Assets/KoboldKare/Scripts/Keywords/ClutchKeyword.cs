// Clutch: keeps all its eggs inside until it cums, then lays the whole clutch at once, wherever it is: the egg mass is
// split into small eggs (like a breeder's; Clutch replaces breeder, the two don't add up) that come out quickly one after
// another (see EggLaying). A nest does nothing for it. The gene view shows how many eggs are waiting.
public class ClutchKeyword : KeywordBase {
    public override KoboldKeyword Id => KoboldKeyword.Clutch;
    public override string Name => "Clutch";
    public override string Description => "keeps its eggs until it cums, then lays them all at once";
    public override string Color => "#E8D28A";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 1;

    public override bool LaysClutch => true;

    public override string Status {
        get {
            int eggs = EggLaying.CountEggs(BellyVolumeOf("Egg"));
            return eggs == 0 ? null : eggs == 1 ? "1 egg" : $"{eggs} eggs";
        }
    }

    public override void OnOrgasm() {
        Self.EggLaying.LayClutch();
    }
}
