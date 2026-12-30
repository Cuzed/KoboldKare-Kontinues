using System.Collections;
using System.Collections.Generic;
using Naelstrof.Mozzarella;
using NetStack.Serialization;
using PenetrationTech;
using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: a very aroused kobold leaks precum (the Precum reagent, clear).
// From 85 % of the cum bar on (not while recovering after cumming):
// - a dick that has been out of every hole for 5 seconds gives a small spurt every few seconds, then dribbles a
//   little more for half a second to a second. How much comes depends on the dick size (as it looks right now), not
//   the balls: about 0.6 units per spurt at the average size of 10.
// - a vagina with nothing inside for 5 seconds drips slowly.
// Precum fills what it lands on (buckets, troughs, other kobolds). Drunk, it makes a kobold more arousable for a
// while (PrecumConsumption). It costs nothing and doesn't lower the cum bar.
// The owner decides when it leaks; everyone sees it (Kobold.PrecumRPC), only the owner fills containers.
public class Precum : MonoBehaviour {
    public enum Source : byte { Dick, Vagina }

    public const string reagentName = "Precum";
    private const float startShare = 0.85f;          // share of the cum bar from which it leaks
    private const float outsideSeconds = 5f;         // out of a hole (or the vagina empty) at least this long
    private const float dickMinPause = 3f;           // seconds between two spurts,
    private const float dickMaxPause = 6f;
    private const float vaginaMinPause = 2f;         // and between two drops from the vagina
    private const float vaginaMaxPause = 4f;
    private const float volumePerDickSize = 0.06f;   // a spurt is this much per point of dick size,
    private const float dribbleShare = 0.4f;         // and the dribble after it this much of the spurt again
    private const float dribbleMinSeconds = 0.5f;
    private const float dribbleMaxSeconds = 1f;
    private const float vaginaDropVolume = 0.3f;
    private const float spurtSpeed = 0.35f;          // compared with cumming
    private const float spurtSeconds = 0.12f;
    private const float dribbleSpeed = 0.08f;        // barely leaves the tip and runs down
    private const float dribbleDelay = 0.15f;        // the dribble starts this long after the spurt

    private class DickState {
        public float lastInside;
        public float next;
    }

    private Kobold kobold;
    private readonly Dictionary<DickDescriptor.DickSet, DickState> dicks = new Dictionary<DickDescriptor.DickSet, DickState>();
    private float vaginaLastPlugged;
    private float vaginaNext;

    private void Awake() {
        kobold = GetComponent<Kobold>();
        vaginaLastPlugged = Time.time;
    }

    private void Update() {
        if (kobold == null || !kobold.photonView.IsMine) {
            return;
        }
        float now = Time.time;
        bool aroused = kobold.stimulation >= 0f && kobold.StimulationShare >= startShare;

        List<DickDescriptor.DickSet> active = kobold.activeDicks;
        for (int i = 0; i < active.Count; i++) {
            var dick = active[i];
            if (!dicks.TryGetValue(dick, out DickState state)) {
                state = new DickState { lastInside = now };
                dicks[dick] = state;
            }
            if (dick.IsInHole) {
                state.lastInside = now;
                continue;
            }
            bool cumming = dick.cumPulsesLeft > 0 || dick.cumQueued > 0;
            if (!aroused || cumming || now - state.lastInside < outsideSeconds || now < state.next) {
                continue;
            }
            state.next = now + Random.Range(dickMinPause, dickMaxPause);
            float volume = Mathf.Max(kobold.ShownDickSize, 0f) * volumePerDickSize;
            if (volume > 0.01f) {
                kobold.photonView.RPC(nameof(Kobold.PrecumRPC), RpcTarget.All, (byte)Source.Dick, (byte)i, volume);
            }
        }

        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina == null) {
            return;
        }
        if (KoboldContacts.IsPlugged(vagina.penetratable)) {
            vaginaLastPlugged = now;
            return;
        }
        if (aroused && now - vaginaLastPlugged >= outsideSeconds && now >= vaginaNext) {
            vaginaNext = now + Random.Range(vaginaMinPause, vaginaMaxPause);
            kobold.photonView.RPC(nameof(Kobold.PrecumRPC), RpcTarget.All, (byte)Source.Vagina, (byte)0, vaginaDropVolume);
        }
    }

    // A load of precum all at once, `factor` times a normal leak, whatever the cum bar (Hot's heat wave). Owner only.
    // From every dick: out of one that is free, into the hole of one that is inside (straight into the belly or
    // container, like cum into a bucket). From the vagina, if nothing is inside it.
    public void Load(float factor) {
        if (kobold == null || !kobold.photonView.IsMine || factor <= 0f) {
            return;
        }
        List<DickDescriptor.DickSet> active = kobold.activeDicks;
        for (int i = 0; i < active.Count; i++) {
            float volume = Mathf.Max(kobold.ShownDickSize, 0f) * volumePerDickSize * factor;
            if (volume <= 0.01f) {
                continue;
            }
            if (active[i].IsInHole && active[i].dick.TryGetPenetrable(out Penetrable hole) && IntoHole(hole, volume)) {
                continue;
            }
            kobold.photonView.RPC(nameof(Kobold.PrecumRPC), RpcTarget.All, (byte)Source.Dick, (byte)i, volume);
        }
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina != null && !KoboldContacts.IsPlugged(vagina.penetratable)) {
            kobold.photonView.RPC(nameof(Kobold.PrecumRPC), RpcTarget.All, (byte)Source.Vagina, (byte)0, vaginaDropVolume * factor);
        }
    }

    private bool IntoHole(Penetrable hole, float volume) {
        GenericReagentContainer container = hole != null ? hole.GetComponentInParent<GenericReagentContainer>() : null;
        if (container == null || !ReagentDatabase.TryGetAsset(reagentName, out var reagent)) {
            return false;
        }
        ReagentContents contents = new ReagentContents();
        contents.AddMix(reagent.GetReagent(volume));
        BitBuffer buffer = new BitBuffer(4);
        buffer.AddReagentContents(contents);
        container.photonView.RPC(nameof(GenericReagentContainer.AddMixRPC), RpcTarget.All, buffer,
            kobold.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);
        return true;
    }

    // Shows a leak (every client; the owner fills what it hits).
    public void Show(Source source, int index, float volume) {
        if (source == Source.Vagina) {
            BellyStream.Drip(kobold, BellyStream.Find(kobold, BellyStream.Hole.Vagina), reagentName, volume);
            return;
        }
        if (index < 0 || index >= kobold.activeDicks.Count || !ReagentDatabase.TryGetAsset(reagentName, out var reagent)) {
            return;
        }
        var dick = kobold.activeDicks[index];
        Stream(dick, reagent, volume, spurtSpeed, spurtSeconds);
        StartCoroutine(Dribble(dick, reagent, volume * dribbleShare));
    }

    private IEnumerator Dribble(DickDescriptor.DickSet dick, ScriptableReagent reagent, float volume) {
        yield return new WaitForSeconds(dribbleDelay);
        if (dick.dick != null && !dick.IsInHole) {
            Stream(dick, reagent, volume, dribbleSpeed, Random.Range(dribbleMinSeconds, dribbleMaxSeconds));
        }
    }

    private void Stream(DickDescriptor.DickSet dick, ScriptableReagent reagent, float volume, float speed, float seconds) {
        if (dick.dick == null || !MozzarellaPool.instance.TryInstantiate(out Mozzarella stream)) {
            return;
        }
        ReagentContents look = new ReagentContents();
        look.AddMix(reagent.GetReagent(1f));
        stream.SetLineColor(look.GetColor());
        stream.SetVolumeMultiplier(volume);
        stream.SetFollowPenetrator(dick.dick);
        stream.SetVelocityScale(speed);
        stream.SetEmitDuration(seconds);
        BellyStream.FillOnHit(stream, kobold, reagent, volume);
    }
}
