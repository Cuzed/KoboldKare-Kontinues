// Tease: partners can't get past 95 % of what they need to cum until it has come. While it recovers after its
// orgasm (stimulation below 0) they are free, so with Echo everyone finishes together.
public class TeaseKeyword : KeywordBase {
    private const float partnerCap = 0.95f;

    public override KoboldKeyword Id => KoboldKeyword.Tease;
    public override string Name => "Tease";
    public override string Description => "partners can't cum before it does";
    public override string Color => "#D98CFF";

    public override float PartnerStimulationCap => Self.stimulation >= 0f ? partnerCap : 1f;
}
