// Swell: the dick grows with arousal, more with bigger balls (looks only).
public class SwellKeyword : KeywordBase {
    private const float dickPerBall = 0.5f;   // dick points at full arousal per ball point

    public override KoboldKeyword Id => KoboldKeyword.Swell;
    public override string Name => "Swell";
    public override string Description => "dick grows with arousal, more with bigger balls";
    public override string Color => "#FFB347";
    public override DickRule Dick => DickRule.Ensure;

    public override float DickBonus => Self.Arousal * Genes.ballSize * dickPerBall;
}
