using UnityEngine;

// Throb: while cumming, the dick visibly swells with every pulse (looks only).
public class ThrobKeyword : KeywordBase {
    private const float shareOfDick = 0.3f;     // swells by up to this share of its size
    private const float pulseSeconds = 0.8f;    // as long as one cum pulse

    public override KoboldKeyword Id => KoboldKeyword.Throb;
    public override string Name => "Throb";
    public override string Description => "dick throbs bigger with every pulse";
    public override string Color => "#FF7043";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 1;

    public override float DickBonus =>
        IsCumming() ? Genes.dickSize * shareOfDick * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / pulseSeconds)) : 0f;
}
