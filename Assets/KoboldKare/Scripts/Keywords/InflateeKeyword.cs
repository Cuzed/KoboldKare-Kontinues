// Inflatee: breasts swell with the cum and eggs in the belly (a temporary bonus), and it lactates when it cums, like
// on the milking table (the swollen breasts give more milk).
public class InflateeKeyword : KeywordBase {
    private const float breastPerUnit = 0.5f;   // breast points per unit of cum/egg in the belly

    public override KoboldKeyword Id => KoboldKeyword.Inflatee;
    public override string Name => "Inflatee";
    public override string Description => "breasts swell with what's in the belly, lactates when cumming";
    public override string Color => "#FF7FD0";
    public override DickRule Dick => DickRule.Remove;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 3;
    public override float Minimum => 40f;

    private float bonus;
    public override float BreastBonus => bonus;

    public override void Tick(float dt) {
        bonus = (BellyVolumeOf("Cum") + BellyVolumeOf("Egg")) * breastPerUnit;
    }

    // Runs on every client (Kobold.Cum is an RPC to all), like the milking table's RPC.
    public override void OnOrgasm() {
        Self.MilkRoutine();
    }
}
