using UnityEngine;

// Hyper: pent up. The longer since it last came, the bigger its balls (a temporary ball bonus, +10 % per minute, up
// to 3x after 20 minutes) and the faster its own stimulation comes (the same factor). Bigger balls give a bigger load
// and take more to cum, the faster stimulation more than makes up for it. Cumming empties it: the balls shrink back
// within a few seconds. The clock starts again on spawn and load (not saved).
public class HyperKeyword : KeywordBase {
    private const float perMinute = 0.1f;       // +10 % per minute ...
    private const float maxFactor = 3f;         // ... up to x3
    private const float shrinkSeconds = 2f;     // after cumming the balls are (nearly) back after about this long

    public override KoboldKeyword Id => KoboldKeyword.Hyper;
    public override string Name => "Hyper";
    public override string Description => "balls fill up the longer since cumming, and it gets there faster";
    public override string Color => "#FFE066";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 2;

    private float minutes;
    private float ballBonus;

    private float Factor => Mathf.Min(1f + perMinute * minutes, maxFactor);

    public override float BallBonus => ballBonus;
    public override float StimulationMultiplier => Factor;
    public override string Status => $"pent up x{Factor:0.0}";

    public override void Tick(float dt) {
        minutes += dt / 60f;
        float target = Mathf.Max(Genes.ballSize, 0f) * (Factor - 1f);
        // Fills slowly by itself; empties quickly after cumming.
        ballBonus = target >= ballBonus ? target : Mathf.Lerp(ballBonus, target, 1f - Mathf.Exp(-3f * dt / shrinkSeconds));
    }

    public override void OnOrgasm() {
        minutes = 0f;
    }
}
