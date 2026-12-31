using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: a kobold that has less than 1 energy left after cumming collapses (ragdoll) and stays down
// until it has more than 1 energy or has recovered from cumming (stimulation back at 0, about 4 minutes). Resting alone
// only brings energy back to about 1 (Kobold.ProcessReagents), more takes food or fat: a kobold with neither has to
// recover first. The player's own kobold gets up as soon as it is back at 1 energy.
// After collapsing it keeps throbbing until it is back at 1 energy, weaker and weaker (Kobold.ThrobShare).
// Added to every kobold in Kobold.Awake. The owner decides, everyone gets it through Kobold.ExhaustedRPC.
// It uses the ragdoll's own counter, so the ragdoll key, throwing and grabbing work next to it. In an animation (nest,
// machines) the ragdoll is locked: the kobold falls once it is let out. Carried, it falls or gets up once put down.
public class Exhaustion : MonoBehaviour {
    private const float collapseBelow = 1f;   // energy
    private const float playerFitAt = 1f;     // energy
    private const float fitAbove = 1.1f;      // energy; resting alone stops at exactly this (Kobold.ProcessReagents)

    public bool IsDown { get; private set; }

    // While down with less than 1 energy, the kobold throbs as if it was this aroused: strongest at 0 energy, fading out
    // towards 1. Otherwise 0. Every client (energy is synced).
    public float ThrobShare => IsDown && kobold.GetEnergy() < collapseBelow
        ? Mathf.Lerp(throbAtZero, throbAtOne, kobold.GetEnergy() / collapseBelow) : 0f;
    private const float throbAtZero = 0.75f;   // shares of the cum bar: the strongest throbbing
    private const float throbAtOne = 0.5f;     // and where it stops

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
        bool isPlayer = (Kobold)PhotonNetwork.LocalPlayer.TagObject == kobold;
        bool fit = kobold.GetEnergy() > fitAbove || kobold.stimulation >= 0f || isPlayer && kobold.GetEnergy() >= playerFitAt;
        if (IsDown && fit) {
            kobold.photonView.RPC(nameof(Kobold.ExhaustedRPC), RpcTarget.All, false);
        } else if (!IsDown && justCame && kobold.GetEnergy() < collapseBelow) {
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
            GetComponent<ExhaustedFace>().End();
            ragdoller.PopRagdoll();
        }
    }

    // The Ragdoller loads lying down by itself (without its counter); this only remembers why, so it gets up again.
    public void Load(bool down) {
        IsDown = down;
    }
}
