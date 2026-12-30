using UnityEngine;

// Succubus: feeds on cum. It digests cum much faster than usual, makes no eggs from it (all cum counts as its own,
// see CumConsumption) and gets a lot of energy from it. Every 20 units it digests become love: 10 love into a heart
// nearby, or a new heart (like a kobold without a dick when it cums). The gene view shows "love 12/20".
public class SuccubusKeyword : KeywordBase {
    private const float cumPerSecond = 1f;       // extra cum digested per second
    private const float energyPerUnit = 0.3f;    // extra energy per unit, on top of the usual food energy
    private const float cumPerLove = 20f;        // this much digested cum makes love once
    private const float interval = 1f;

    public override KoboldKeyword Id => KoboldKeyword.Succubus;
    public override string Name => "Succubus";
    public override string Description => "feeds on cum: no eggs, lots of energy, turns it into love";
    public override string Color => "#C2185B";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Energy;
    public override int BoostTier => 2;

    public override bool NoEggsFromCum => true;
    public override string Status => digested >= 0.5f ? $"love {digested:0}/{cumPerLove:0}" : null;

    private float timer;
    private float digested;   // towards the next love (owner)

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
        var eaten = new ReagentContents();
        eaten.AddMix(cum.GetReagent(take));
        Self.ProcessReagents(eaten);
        Self.SetEnergyRPC(Mathf.Min(Self.GetEnergy() + take * energyPerUnit, Self.GetMaxEnergy()));

        digested += take;
        while (digested >= cumPerLove) {
            digested -= cumPerLove;
            Self.MakeLove();
        }
    }
}
