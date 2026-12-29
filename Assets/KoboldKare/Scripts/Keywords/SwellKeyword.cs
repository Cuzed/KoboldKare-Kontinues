// Swell: the dick grows the closer the kobold is to cumming (the cum bar), more with bigger balls (looks only).
// Not the erection: that only rises for the one doing the thrusting, so a Swell kobold being taken never grew.
public class SwellKeyword : KeywordBase {
    private const float dickPerBall = 0.5f;   // dick points at full arousal per ball point

    public override KoboldKeyword Id => KoboldKeyword.Swell;
    public override string Name => "Swell";
    public override string Description => "dick grows with arousal, more with bigger balls";
    public override string Color => "#FFB347";
    public override DickRule Dick => DickRule.Ensure;

    public override float DickBonus => Self.StimulationShare * Genes.ballSize * dickPerBall;
}
