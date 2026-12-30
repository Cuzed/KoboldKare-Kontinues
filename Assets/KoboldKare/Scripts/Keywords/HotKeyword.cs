using System.Collections.Generic;
using UnityEngine;

// Hot: kobolds within 5 m slowly get aroused, and their arousal feeds it back: the "heat" around it is the sum of
// their stimulation points. Per point of heat it
//   - collects arousal, but not for itself: it fills a heat store. Once the store holds what Hot would need to cum,
//     it is let out as a heat wave: shared out evenly as stimulation among all kobolds in range, Hot included.
//     Whoever is close to cumming cums, and recovering kobolds give no heat, so it doesn't run away.
//   - gains energy (it lives on the lust of others),
//   - swells: breasts, dick and balls get a temporary bonus (purple in the gene view; the balls also give the load).
// The gene view shows "heat 23 · wave 40 %". Stimulation is only known exactly by each kobold's owner, so the heat,
// the store and the swelling may differ a bit between clients; each client gives the wave to its own kobolds.
public class HotKeyword : KeywordBase {
    private const float radius = 5f;
    private const float stimulationPerSecond = 0.2f;    // what it gives each kobold nearby
    private const float storePerHeat = 0.02f;           // per second, per point of heat
    private const float energyPerHeat = 0.002f;         // per second, per point of heat
    private const float sizePerHeat = 0.5f;             // bonus points on breasts, dick and balls per point of heat
    private const float sizeSeconds = 3f;               // the size follows the heat over about this long

    public override KoboldKeyword Id => KoboldKeyword.Hot;
    public override string Name => "Hot";
    public override string Description => "arouses kobolds nearby, and their arousal comes back as a heat wave";
    public override string Color => "#FF6F3C";

    private readonly List<Kobold> inRange = new List<Kobold>();
    private float heat;
    private float store;
    private float sizeBonus;
    private float energyGained;

    private float WaveAt => Mathf.Max(Self.stimulationMax, 1f);

    public override float DickBonus => Self.activeDicks.Count > 0 ? sizeBonus : 0f;
    public override float BallBonus => Self.activeDicks.Count > 0 ? sizeBonus : 0f;
    public override float BreastBonus => sizeBonus;
    public override string Status => heat >= 0.5f || store >= 0.5f ? $"heat {heat:0} · wave {store / WaveAt:P0}" : null;

    public override void Tick(float dt) {
        // Runs on every client; each kobold is only stimulated by its own owner.
        heat = 0f;
        inRange.Clear();
        foreach (Kobold other in KoboldContacts.All) {
            if (other == null || other == Self ||
                (other.transform.position - Self.transform.position).sqrMagnitude >= radius * radius) {
                continue;
            }
            inRange.Add(other);
            if (other.photonView.IsMine) {
                other.AddStimulation(stimulationPerSecond * dt);
            }
            heat += Mathf.Max(other.stimulation, 0f);
        }

        sizeBonus = Mathf.Lerp(sizeBonus, heat * sizePerHeat, 1f - Mathf.Exp(-3f * dt / sizeSeconds));
        if (heat <= 0f && sizeBonus < 0.05f) {
            sizeBonus = 0f;
        }

        store += heat * storePerHeat * dt;
        if (store >= WaveAt) {
            HeatWave();
        }
        GainEnergy(dt);
    }

    private void HeatWave() {
        float share = store / (inRange.Count + 1);
        store = 0f;
        if (IsMine) {
            Self.AddStimulation(share);
        }
        foreach (Kobold other in inRange) {
            if (other != null && other.photonView.IsMine) {
                other.AddStimulation(share);
            }
        }
    }

    // Energy in whole steps of 1 (as the game counts it), so it isn't sent every frame.
    private void GainEnergy(float dt) {
        if (!IsMine || heat <= 0f) {
            return;
        }
        energyGained = Mathf.Min(energyGained + heat * energyPerHeat * dt, 1f);
        if (energyGained >= 1f && Self.GetEnergy() < Self.GetMaxEnergy()) {
            float gain = Mathf.Floor(energyGained);
            energyGained -= gain;
            Self.SetEnergyRPC(Mathf.Min(Self.GetEnergy() + gain, Self.GetMaxEnergy()));
        }
    }
}
