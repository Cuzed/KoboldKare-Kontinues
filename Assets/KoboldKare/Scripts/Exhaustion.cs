using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: a kobold that has less than 1 energy left after cumming collapses (ragdoll) and stays down
// until it has rested back to 1 energy. Lying down already makes energy come back four times as fast
// (Kobold.ProcessReagents: 0.1 every 2 seconds), so from 0 that takes about 20 seconds.
// Added to every kobold in Kobold.Awake. The owner decides, everyone gets it through Kobold.ExhaustedRPC.
// It uses the ragdoll's own counter, so the ragdoll key, throwing and grabbing work next to it. In an animation (nest,
// machines) the ragdoll is locked: the kobold falls once it is let out. Carried, it falls or gets up once put down.
public class Exhaustion : MonoBehaviour {
    private const float restedAt = 1f;   // energy

    public bool IsDown { get; private set; }

    private Kobold kobold;
    private Ragdoller ragdoller;
    private bool justCame;

    private void Awake() {
        kobold = GetComponent<Kobold>();
        ragdoller = GetComponent<Ragdoller>();
    }

    // Kobold.Cum, on every client.
    public void OnOrgasm() {
        justCame = true;
    }

    private void Update() {
        if (!kobold.photonView.IsMine) {
            justCame = false;
            return;
        }
        if (kobold.grabbed) {
            return;
        }
        // A kobold whose max energy is below 1 gets up when it is full.
        bool rested = kobold.GetEnergy() >= Mathf.Min(restedAt, kobold.GetMaxEnergy());
        if (IsDown && rested) {
            kobold.photonView.RPC(nameof(Kobold.ExhaustedRPC), RpcTarget.All, false);
        } else if (!IsDown && justCame && !rested) {
            kobold.photonView.RPC(nameof(Kobold.ExhaustedRPC), RpcTarget.All, true);
        }
        justCame = false;
    }

    // Every client.
    public void SetDown(bool down) {
        if (down == IsDown) {
            return;
        }
        IsDown = down;
        if (down) {
            ragdoller.PushRagdoll();
        } else {
            ragdoller.PopRagdoll();
        }
    }

    // The Ragdoller loads lying down by itself (without its counter); this only remembers why, so it gets up again.
    public void Load(bool down) {
        IsDown = down;
    }
}
