// Tight: whoever is inside it gets aroused twice as fast.
public class TightKeyword : KeywordBase {
    private const float penetratorStimulation = 2f;

    public override KoboldKeyword Id => KoboldKeyword.Tight;
    public override string Name => "Tight";
    public override string Description => "whoever is inside gets aroused twice as fast";
    public override string Color => "#FF8FAB";

    public override float PenetratorStimulationMultiplier => penetratorStimulation;
}
