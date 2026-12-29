using Photon.Pun;
using UnityEngine;

// Dairy: the breasts fill up over time (a temporary bonus, +10 % per minute, up to 3x after 20 minutes), like Hyper's
// balls. It lactates when it cums, and by itself once they have been full for 2 minutes. Milking or lactating empties
// them again over the milking. Fuller breasts give more milk. The clock starts again on spawn and load (not saved).
public class DairyKeyword : KeywordBase {
    private const float perMinute = 0.1f;          // +10 % per minute ...
    private const float maxFactor = 3f;            // ... up to x3
    private const float fullSecondsToLeak = 120f;  // full this long: lactates by itself
    private const float emptySeconds = 10f;        // milked: (nearly) back to normal after about this long

    public override KoboldKeyword Id => KoboldKeyword.Dairy;
    public override string Name => "Dairy";
    public override string Description => "breasts fill up over time, lactates when cumming or full";
    public override string Color => "#FFF6E0";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Breast;
    public override int BoostTier => 1;

    private float minutes;
    private float fullSeconds;
    private float breastBonus;

    private float Factor => Mathf.Min(1f + perMinute * minutes, maxFactor);

    public override float BreastBonus => breastBonus;
    public override string Status => $"full x{Factor:0.0}";

    public override void Tick(float dt) {
        minutes += dt / 60f;
        float target = Mathf.Max(Genes.breastSize, 0f) * (Factor - 1f);
        // Fills slowly by itself; empties over the milking.
        breastBonus = target >= breastBonus ? target : Mathf.Lerp(breastBonus, target, 1f - Mathf.Exp(-3f * dt / emptySeconds));

        fullSeconds = Factor >= maxFactor ? fullSeconds + dt : 0f;
        if (fullSeconds >= fullSecondsToLeak) {
            fullSeconds = 0f;
            if (IsMine) {
                Self.photonView.RPC(nameof(Kobold.MilkRoutine), RpcTarget.All);
            }
        }
    }

    // Runs on every client (Kobold.Cum is an RPC to all).
    public override void OnOrgasm() {
        Self.MilkRoutine();
    }

    public override void OnMilked() {
        minutes = 0f;
        fullSeconds = 0f;
    }
}
