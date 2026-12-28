// Aphrodisiac: its cum arouses whoever it ends up in.
public class AphrodisiacKeyword : KeywordBase {
    private const float stimulationPerUnit = 0.5f;   // receiver's stimulation points per unit of cum

    public override KoboldKeyword Id => KoboldKeyword.Aphrodisiac;
    public override string Name => "Aphrodisiac";
    public override string Description => "cum arouses the receiver";
    public override string Color => "#E17FFF";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 1;

    public override bool AffectsCumReceiver => true;

    public override void OnCumReceivedBy(Kobold receiver, float volume) {
        receiver.PumpUpDick(volume * 0.05f);
        receiver.AddStimulation(volume * stimulationPerUnit);
    }
}
