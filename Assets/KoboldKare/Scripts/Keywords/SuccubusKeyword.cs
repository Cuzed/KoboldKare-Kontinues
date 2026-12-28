using UnityEngine;

// Succubus: digests cum much faster than usual and gets extra energy from it. The cum is digested the normal way
// (egg mass for the right father, food energy), just sooner.
public class SuccubusKeyword : KeywordBase {
    private const float cumPerSecond = 1f;       // extra cum digested per second
    private const float energyPerUnit = 0.1f;    // extra energy per unit, on top of the usual food energy
    private const float interval = 1f;

    public override KoboldKeyword Id => KoboldKeyword.Succubus;
    public override string Name => "Succubus";
    public override string Description => "feeds on cum: digests it fast for energy";
    public override string Color => "#C2185B";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Energy;
    public override int BoostTier => 2;

    private float timer;

    public override void Tick(float dt) {
        if (!IsMine) {
            return;
        }
        timer += dt;
        if (timer < interval) {
            return;
        }
        float seconds = timer;
        timer = 0f;
        GenericReagentContainer belly = Self.bellyContainer;
        if (belly == null || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float inBelly = belly.GetVolumeOf(cum);
        float take = Mathf.Min(inBelly, cumPerSecond * seconds);
        if (take < 0.01f) {
            return;
        }
        belly.OverrideReagent(cum, inBelly - take);
        belly.OnReagentContentsChanged(GenericReagentContainer.InjectType.Metabolize);
        var digested = new ReagentContents();
        digested.AddMix(cum.GetReagent(take));
        Self.ProcessReagents(digested);
        Self.SetEnergyRPC(Mathf.Min(Self.GetEnergy() + take * energyPerUnit, Self.GetMaxEnergy()));
    }
}
