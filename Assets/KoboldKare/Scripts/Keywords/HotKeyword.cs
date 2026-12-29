using UnityEngine;

// Hot: kobolds within 5 m slowly get aroused, and their arousal feeds it back: the "heat" around it is the sum of
// their stimulation points. Per point of heat it
//   - gets aroused itself (a loop: it heats them, they heat it),
//   - gains energy (it lives on the lust of others),
//   - swells: breasts, dick and balls get a temporary bonus (purple in the gene view; the balls also give the load).
// The gene view shows "heat 23". Stimulation is only known exactly by each kobold's owner, so on other clients the
// heat (and so the swelling) may differ a bit.
public class HotKeyword : KeywordBase {
    private const float radius = 5f;
    private const float stimulationPerSecond = 0.2f;    // what it gives each kobold nearby
    private const float ownStimulationPerHeat = 0.02f;  // per second, per point of heat
    private const float energyPerHeat = 0.002f;         // per second, per point of heat
    private const float sizePerHeat = 0.5f;             // bonus points on breasts, dick and balls per point of heat
    private const float sizeSeconds = 3f;               // the size follows the heat over about this long

    public override KoboldKeyword Id => KoboldKeyword.Hot;
    public override string Name => "Hot";
    public override string Description => "arouses kobolds nearby and feeds on their arousal";
    public override string Color => "#FF6F3C";

    private float heat;
    private float sizeBonus;
    private float energyGained;

    public override float DickBonus => Self.activeDicks.Count > 0 ? sizeBonus : 0f;
    public override float BallBonus => Self.activeDicks.Count > 0 ? sizeBonus : 0f;
    public override float BreastBonus => sizeBonus;
    public override string Status => heat >= 0.5f ? $"heat {heat:0}" : null;

    public override void Tick(float dt) {
        // Runs on every client; each kobold is only stimulated by its own owner.
        heat = 0f;
        foreach (Kobold other in KoboldContacts.All) {
            if (other == null || other == Self ||
                (other.transform.position - Self.transform.position).sqrMagnitude >= radius * radius) {
                continue;
            }
            if (other.photonView.IsMine) {
                other.AddStimulation(stimulationPerSecond * dt);
            }
            heat += Mathf.Max(other.stimulation, 0f);
        }

        sizeBonus = Mathf.Lerp(sizeBonus, heat * sizePerHeat, 1f - Mathf.Exp(-3f * dt / sizeSeconds));
        if (heat <= 0f && sizeBonus < 0.05f) {
            sizeBonus = 0f;
        }

        if (!IsMine || heat <= 0f) {
            return;
        }
        Self.AddStimulation(heat * ownStimulationPerHeat * dt);
        // Energy in whole steps of 1 (as the game counts it), so it isn't sent every frame.
        energyGained = Mathf.Min(energyGained + heat * energyPerHeat * dt, 1f);
        if (energyGained >= 1f && Self.GetEnergy() < Self.GetMaxEnergy()) {
            float gain = Mathf.Floor(energyGained);
            energyGained -= gain;
            Self.SetEnergyRPC(Mathf.Min(Self.GetEnergy() + gain, Self.GetMaxEnergy()));
        }
    }
}
