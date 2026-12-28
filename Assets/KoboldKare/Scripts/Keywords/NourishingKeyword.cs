using UnityEngine;

// Nourishing: its cum gives whoever it ends up in energy, like food.
public class NourishingKeyword : KeywordBase {
    private const float energyPerUnit = 0.1f;   // receiver's energy per unit of cum

    public override KoboldKeyword Id => KoboldKeyword.Nourishing;
    public override string Name => "Nourishing";
    public override string Description => "cum gives the receiver energy";
    public override string Color => "#9EE06B";
    public override DickRule Dick => DickRule.Ensure;
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Balls;
    public override int BoostTier => 1;

    public override bool AffectsCumReceiver => true;

    public override void OnCumReceivedBy(Kobold receiver, float volume) {
        receiver.SetEnergyRPC(Mathf.Min(receiver.GetEnergy() + volume * energyPerUnit, receiver.GetMaxEnergy()));
    }
}
