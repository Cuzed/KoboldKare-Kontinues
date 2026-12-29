// Swell: the dick grows with the cum bar, more with bigger balls (looks only). It fills towards cumming and, while
// cumming, empties pulse by pulse, so the dick shrinks back with every spurt.
// Not the erection: that only rises for the one doing the thrusting, so a Swell kobold being taken never grew.
public class SwellKeyword : KeywordBase {
    private const float dickPerBall = 0.5f;   // dick points with a full cum bar, per ball point

    public override KoboldKeyword Id => KoboldKeyword.Swell;
    public override string Name => "Swell";
    public override string Description => "dick grows with arousal, more with bigger balls";
    public override string Color => "#FFB347";
    public override DickRule Dick => DickRule.Ensure;

    public override float DickBonus => Self.CumBarShare * Self.ShownBallSize * dickPerBall;
}
