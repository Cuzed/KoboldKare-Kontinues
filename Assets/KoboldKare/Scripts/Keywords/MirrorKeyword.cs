using UnityEngine;

// Mirror: during sex it slowly takes on its partner's dick, ball and breast size as they look (bonuses included), and
// slowly goes back to its own afterwards (a temporary bonus; its genes stay). The mirrored balls also give the load.
public class MirrorKeyword : KeywordBase {
    private const float secondsToChange = 8f;   // about this long to get (nearly) all the way there

    public override KoboldKeyword Id => KoboldKeyword.Mirror;
    public override string Name => "Mirror";
    public override string Description => "slowly takes on the partner's dick, balls and breasts during sex";
    public override string Color => "#C0C8D8";

    private Kobold partner;
    private float scanTimer;
    private float dick, balls, breast;   // shown bonus right now

    public override float DickBonus => dick;
    public override float BallBonus => balls;
    public override float BreastBonus => breast;

    public override void Tick(float dt) {
        scanTimer -= dt;
        if (scanTimer <= 0f) {
            scanTimer = 0.5f;
            var partners = Partners();
            partner = partners.Count > 0 ? partners[0] : null;
        }
        KoboldGenes own = Genes;
        KoboldGenes other = partner != null ? partner.GetGenes() : null;
        // The partner as it looks right now, bonuses included (fruits, a pent-up Hyper, a Swell). Another Mirror
        // counts with its own values only, or two Mirrors would chase each other's bonus.
        bool otherMirrors = partner != null && partner.keywordEffects != null && partner.keywordEffects.Current is MirrorKeyword;
        float otherDick = other == null ? 0f : otherMirrors ? other.dickSize : partner.ShownDickSize;
        float otherBalls = other == null ? 0f : otherMirrors ? other.ballSize : partner.ShownBallSize;
        float otherBreast = other == null ? 0f : otherMirrors ? other.breastSize : partner.ShownBreastSize;
        // Towards the partner's size, or back to the own size (no bonus) without a partner. Fast at first,
        // slower as it gets close: ~95 % of the way in secondsToChange.
        float t = 1f - Mathf.Exp(-3f * dt / secondsToChange);
        dick = Mathf.Lerp(dick, other != null ? otherDick - own.dickSize : 0f, t);
        balls = Mathf.Lerp(balls, other != null ? otherBalls - own.ballSize : 0f, t);
        breast = Mathf.Lerp(breast, other != null ? otherBreast - own.breastSize : 0f, t);
        // Snap the last bit so it really ends at zero.
        if (other == null) {
            dick = Mathf.Abs(dick) < 0.05f ? 0f : dick;
            balls = Mathf.Abs(balls) < 0.05f ? 0f : balls;
            breast = Mathf.Abs(breast) < 0.05f ? 0f : breast;
        }
    }
}
