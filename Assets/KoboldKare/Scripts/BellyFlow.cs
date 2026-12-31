using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: where cum goes when a kobold's dick cums into another kobold (DickDescriptor -> Kobold.CumInRPC).
// - What fits into the belly goes in as always (eggs, energy). The hole it came in through is remembered.
// - Too much for a full belly does not just vanish: the hole it came in through holds it back until the
//   dick is out. Then it comes in three steps: about half in one gush, then a few smaller bursts in time with the
//   throbbing (FemaleThrob, or DickThrob without a vagina; the kobold throbs for it, see PushThrobShare), and the rest
//   trickles out in drops. The vagina holds up to the stomach size, mouth and anus half of that each. More than that:
//     dick in the mouth  -> it runs out of the anus,
//     dick in the anus   -> it runs out of the mouth,
//     dick in the vagina -> it runs out beside the dick.
//   If the other hole is plugged too, it runs out beside the dick.
// - Cum in the belly runs back out while no dick is inside the kobold (more at first, then slower), out of the holes it
//   came in through: slowly, in drops now and then; out of males much faster (their last bit is digested, see
//   CumConsumption).
// - Egg mass growing in a full belly (PotassiumConsumption) pushes cum out, the same way as too much coming in.
// - Inflator (KoboldKeywordEffects.ForcesCumIn): the belly stretches instead, so nothing is ever too much.
// - Bottomless receiver: a share of what is too much stretches its stomach for good and goes in after all.
// - Thick giver: every hole holds back twice as much of its cum, and wherever it runs out (gushing out of a hole, too
//   much, out of a male) it comes in thick drops, gushing and out of a male three times slower.
// Runs on every client: the same RPCs arrive everywhere. Only the owner changes the belly, the streams are looks.
// Only kobold dicks count as plugging a hole, not toys or machines.
public class BellyFlow : MonoBehaviour {
    private const float maleHalfLifeSeconds = 20f;  // a male has half of its cum out after this long
    private const float maleStopBelow = 0.5f;       // less cum than this just digests
    private const float maleLeakInterval = 0.25f;   // the belly is changed this often (owner)
    private const float halfLifeSeconds = 300f;     // everyone else has half of it out after this long,
    private const float slowestPerSecond = 0.5f / 60f; // but at least this much runs out, so it ends some day
    private const float leakInterval = 1f;
    private const float slowDrop = 0.2f;            // and it comes in drops of at least this much
    private const float streamInterval = 0.4f;      // a new stream is shown this often
    private const float vaginaHoldShare = 1f;       // the vagina holds back this share of the stomach size,
    private const float otherHoldShare = 0.5f;      // mouth and anus this much each
    private const float gushDelay = 0.5f;           // a hole lets go this long after the dick is out ...
    private const float gushSeconds = 1.5f;         // ... the gush takes about this long
    private const float gushShare = 0.5f;           // and is this share of what was held;
    private static readonly float[] burstShares = { 0.12f, 0.09f, 0.06f };   // then a burst of this share per throb
    private const float burstWithoutThrob = 3f;     // (after this long at the latest, if nothing throbs)
    private const float trickleSeconds = 20f;       // and the rest trickles out over this long,
    private const float trickleInterval = 0.8f;     // a drop this often
    private const float smallestStream = 0.05f;
    private const float thickHoldFactor = 2f;       // a hole holds back this much more of Thick cum ...
    private const float thickSlowerFactor = 3f;     // ... and Thick cum runs out this much slower,
    private const float dropInterval = 1.5f;        //     as a thick drop this often

    private Kobold kobold;
    private float[] cameIn;          // cum in the belly per hole it came through (index into kobold.penetratables)
    private float thickInBelly;      // how much of the cum in the belly is Thick
    private HeldCum[] held;          // too much cum held back per hole (index into kobold.penetratables)
    private float leakTimer;
    private float leakStreamTimer;

    private enum Step { Held, Gush, Bursts, Trickle }

    private struct HeldCum {
        public float volume;
        public float thick;           // how much of it is Thick
        public Step step;
        public float atStart;         // how much was held when it started to come out
        public float trickling;       // and when it started to trickle
        public int bursts;            // bursts so far
        public float unpluggedTime;
        public float timer;           // to the next stream, burst or drop
        public float ThickShare => volume > 0f ? Mathf.Clamp01(thick / volume) : 0f;
    }

    // Cum all holes together hold on top of a full belly. The belly looks this much bigger and the HUD stomach bar
    // grows past its end by it (Kobold.RefreshBellySize, ReagentContentsDisplayUI).
    public float TotalHeld { get; private set; }
    public event System.Action heldChanged;

    // While cum gushes or bursts out of a hole, the kobold throbs as if it was this aroused (Kobold.ThrobShare).
    public float PushThrobShare { get; private set; }
    private const float pushThrobShare = 0.75f;   // the strongest throbbing
    private const float throbAfterBurst = 0.5f;   // goes on this long after the last burst, so that throb isn't cut off
    private float throbUntil;

    // Cum this kind of hole holds back (gene view).
    public float HeldIn(BellyStream.Hole kind) {
        float volume = 0f;
        for (int i = 0; held != null && i < held.Length && i < kobold.penetratables.Count; i++) {
            if (BellyStream.KindOf(kobold.penetratables[i]) == kind) {
                volume += held[i].volume;
            }
        }
        return volume;
    }

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void SetHeld(int holeIndex, float volume, float thick) {
        volume = Mathf.Max(volume, 0f);
        if (Mathf.Approximately(volume, held[holeIndex].volume)) {
            return;
        }
        held[holeIndex].volume = volume;
        held[holeIndex].thick = thick;
        float total = 0f;
        foreach (HeldCum hole in held) {
            total += hole.volume;
        }
        TotalHeld = total;
        kobold.RefreshBellySize();
        heldChanged?.Invoke();
    }

    // ---------- Cum coming in (every client) ----------

    public void ReceiveCum(ReagentContents incoming, int giverViewID, int holeIndex, bool forced) {
        GenericReagentContainer belly = kobold.bellyContainer;
        float volume = incoming.volume;
        Kobold giver = PhotonNetwork.GetPhotonView(giverViewID)?.GetComponent<Kobold>();
        bool thick = KoboldKeywordEffects.ThickCum(giver);
        if (forced) {
            belly.ForceMixIn(incoming, giverViewID, GenericReagentContainer.InjectType.Inject);
            Remember(holeIndex, volume, thick);
            return;
        }
        float fits = Mathf.Clamp(belly.maxVolume - belly.volume, 0f, volume);
        if (fits > 0f) {
            belly.MixIn(incoming.Spill(fits), giverViewID, GenericReagentContainer.InjectType.Inject);
            Remember(holeIndex, fits, thick);
        }
        float tooMuch = volume - fits;
        // Bottomless: part of what is too much stretches the stomach for good and goes in after all.
        float stretch = tooMuch * KoboldKeywordEffects.FullBellyStretchShare(kobold);
        if (stretch > 0.001f) {
            KoboldGenes genes = kobold.GetGenes();
            kobold.SetGenes(genes.With(bellySize: genes.bellySize + stretch));
            belly.MixIn(incoming.Spill(stretch), giverViewID, GenericReagentContainer.InjectType.Inject);
            Remember(holeIndex, stretch, thick);
            tooMuch -= stretch;
        }
        if (tooMuch > 0.001f) {
            TooMuch(holeIndex, tooMuch, thick);
        }
    }

    private void Remember(int holeIndex, float volume, bool thick) {
        if (cameIn == null || cameIn.Length != kobold.penetratables.Count) {
            cameIn = new float[kobold.penetratables.Count];
        }
        if (holeIndex >= 0 && holeIndex < cameIn.Length) {
            cameIn[holeIndex] += volume;
        }
        if (thick) {
            thickInBelly += volume;
        }
    }

    private void TooMuch(int holeIndex, float volume, bool thick) {
        if (holeIndex < 0 || holeIndex >= kobold.penetratables.Count) {
            return;
        }
        if (held == null || held.Length != kobold.penetratables.Count) {
            held = new HeldCum[kobold.penetratables.Count];
        }
        Kobold.PenetrableSet entered = kobold.penetratables[holeIndex];
        BellyStream.Hole kind = BellyStream.KindOf(entered);
        float canHold = Mathf.Max(kobold.bellyContainer.maxVolume, 0f);
        canHold *= kind == BellyStream.Hole.Vagina ? vaginaHoldShare : otherHoldShare;
        // The more of it is Thick, the more fits.
        float wanted = held[holeIndex].volume + volume;
        float thickShare = Mathf.Clamp01((held[holeIndex].thick + (thick ? volume : 0f)) / wanted);
        canHold *= Mathf.Lerp(1f, thickHoldFactor, thickShare);
        float holds = Mathf.Min(wanted, canHold);
        SetHeld(holeIndex, holds, holds * thickShare);
        if (held[holeIndex].step != Step.Gush) {   // already gushing: it just goes on longer
            BackToHeld(holeIndex);
        }
        float runsOut = wanted - holds;
        bool drops = ComesInDrops(thickShare);
        if (runsOut <= 0f) {
            return;
        }
        switch (kind) {
            case BellyStream.Hole.Vagina:
                ShowOrDrop(entered, runsOut, drops);
                break;
            case BellyStream.Hole.Mouth:
                RunOut(BellyStream.Hole.Anus, entered, runsOut, drops);
                break;
            case BellyStream.Hole.Anus:
                RunOut(BellyStream.Hole.Mouth, entered, runsOut, drops);
                break;
        }
    }

    // `volume` of cum was pushed out of the full belly (already taken out of it): the hole most of it came in through
    // gets it like too much coming in. Every client.
    public void Displace(float volume) {
        int hole = -1;
        for (int i = 0; i < kobold.penetratables.Count; i++) {
            if (!BellyStream.IsUsable(kobold.penetratables[i])) {
                continue;
            }
            float here = cameIn != null && i < cameIn.Length ? cameIn[i] : 0f;
            float best = hole >= 0 && cameIn != null && hole < cameIn.Length ? cameIn[hole] : 0f;
            if (hole < 0 || here > best
                || here == best && BellyStream.KindOf(kobold.penetratables[i]) == BellyStream.Hole.Anus) {
                hole = i;
            }
        }
        if (hole < 0) {
            return;
        }
        float inBelly = ReagentDatabase.TryGetAsset("Cum", out var cum) ? kobold.bellyContainer.GetVolumeOf(cum) + volume : volume;
        float thickShare = Mathf.Clamp01(thickInBelly / Mathf.Max(inBelly, 0.001f));
        thickInBelly = Mathf.Max(thickInBelly - volume * thickShare, 0f);
        TooMuch(hole, volume, ComesInDrops(thickShare));
    }

    // Out of the other end, or beside the dick if that one is plugged (or missing).
    private void RunOut(BellyStream.Hole otherEnd, Kobold.PenetrableSet entered, float volume, bool drops) {
        Kobold.PenetrableSet target = BellyStream.Find(kobold, otherEnd);
        if (target == null || KoboldContacts.IsPlugged(target.penetratable)) {
            target = entered;
        }
        ShowOrDrop(target, volume, drops);
    }

    // ---------- Running out over time ----------

    private void Update() {
        using var _ = PerfLog.Measure(PerfLog.Section.Belly);
        if (kobold.bellyContainer == null || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float inBelly = kobold.bellyContainer.GetVolumeOf(cum);
        ForgetWhatIsGone(inBelly);
        PushThrobShare = Time.time < throbUntil ? pushThrobShare : 0f;
        for (int i = 0; held != null && i < held.Length && i < kobold.penetratables.Count; i++) {
            UpdateHeld(i);
            if (held[i].volume > 0f && (held[i].step == Step.Gush || held[i].step == Step.Bursts)) {
                PushThrobShare = pushThrobShare;
            }
        }
        UpdateLeak(inBelly);
    }

    // Digested or run out: the remembered amounts shrink with the belly.
    private void ForgetWhatIsGone(float inBelly) {
        thickInBelly = Mathf.Min(thickInBelly, inBelly);
        if (cameIn == null) {
            return;
        }
        float remembered = 0f;
        foreach (float v in cameIn) {
            remembered += v;
        }
        if (remembered > inBelly && remembered > 0f) {
            float keep = inBelly / remembered;
            for (int i = 0; i < cameIn.Length; i++) {
                cameIn[i] *= keep;
            }
        }
    }

    private void UpdateHeld(int holeIndex) {
        if (held[holeIndex].volume <= 0f) {
            return;
        }
        Kobold.PenetrableSet hole = kobold.penetratables[holeIndex];
        if (!BellyStream.IsUsable(hole)) {
            SetHeld(holeIndex, 0f, 0f);   // the hole is gone (the vagina of a kobold that became male)
            return;
        }
        if (KoboldContacts.IsPlugged(hole.penetratable)) {
            BackToHeld(holeIndex);
            return;
        }
        held[holeIndex].unpluggedTime += Time.deltaTime;
        held[holeIndex].timer -= Time.deltaTime;
        if (held[holeIndex].unpluggedTime < gushDelay || held[holeIndex].timer > 0f) {
            return;
        }
        float thickShare = held[holeIndex].ThickShare;
        bool drops = ComesInDrops(thickShare);
        float slower = Mathf.Lerp(1f, thickSlowerFactor, thickShare);
        switch (held[holeIndex].step) {
            case Step.Held:
                held[holeIndex].step = Step.Gush;
                held[holeIndex].atStart = held[holeIndex].volume;
                goto case Step.Gush;
            case Step.Gush:
                float interval = drops ? dropInterval : streamInterval;
                float gush = held[holeIndex].atStart * gushShare;
                float gushLeft = Mathf.Max(held[holeIndex].volume - (held[holeIndex].atStart - gush), 0f);
                held[holeIndex].timer = interval;
                LetGo(holeIndex, Mathf.Min(gush * interval / (gushSeconds * slower), gushLeft), drops);
                if (held[holeIndex].volume <= held[holeIndex].atStart - gush + 0.001f) {
                    held[holeIndex].step = Step.Bursts;
                    held[holeIndex].timer = burstWithoutThrob;
                }
                break;
            case Step.Bursts:   // nothing throbbed for a while
                Burst(holeIndex);
                break;
            case Step.Trickle:
                float dripInterval = drops ? dropInterval : trickleInterval;
                held[holeIndex].timer = dripInterval;
                float drip = held[holeIndex].trickling * dripInterval / (trickleSeconds * slower);
                LetGo(holeIndex, Mathf.Max(drip, smallestStream), true);
                break;
        }
    }

    private void BackToHeld(int holeIndex) {
        held[holeIndex].step = Step.Held;
        held[holeIndex].unpluggedTime = 0f;
        held[holeIndex].timer = 0f;
        held[holeIndex].bursts = 0;
    }

    // The kobold throbs right now (FemaleThrob: clenching; DickThrob: getting hard again). Every client.
    public void OnThrob() {
        for (int i = 0; held != null && i < held.Length && i < kobold.penetratables.Count; i++) {
            if (held[i].volume > 0f && held[i].step == Step.Bursts && !KoboldContacts.IsPlugged(kobold.penetratables[i].penetratable)) {
                Burst(i);
            }
        }
    }

    private void Burst(int holeIndex) {
        float share = burstShares[held[holeIndex].bursts];
        held[holeIndex].bursts++;
        throbUntil = Time.time + throbAfterBurst;
        held[holeIndex].timer = burstWithoutThrob;
        LetGo(holeIndex, held[holeIndex].atStart * share, ComesInDrops(held[holeIndex].ThickShare));
        if (held[holeIndex].bursts >= burstShares.Length) {
            held[holeIndex].step = Step.Trickle;
            held[holeIndex].timer = trickleInterval;
            held[holeIndex].trickling = held[holeIndex].volume;
        }
    }

    // Up to `volume` of what a hole holds back comes out of it.
    private void LetGo(int holeIndex, float volume, bool drops) {
        float thickShare = held[holeIndex].ThickShare;
        float amount = Mathf.Min(held[holeIndex].volume, volume);
        float left = held[holeIndex].volume - amount;
        SetHeld(holeIndex, left, left * thickShare);
        ShowOrDrop(kobold.penetratables[holeIndex], amount, drops);
    }

    // A contraction while cumming (FemaleThrob) pushes `share` of the held cum out of the vagina in one burst, beside
    // the dick if one is inside. Every client, like the rest of the vagina.
    public void SqueezeOut(float share) {
        for (int i = 0; held != null && i < held.Length && i < kobold.penetratables.Count; i++) {
            Kobold.PenetrableSet hole = kobold.penetratables[i];
            if (held[i].volume <= 0f || BellyStream.KindOf(hole) != BellyStream.Hole.Vagina || !BellyStream.IsUsable(hole)) {
                continue;
            }
            LetGo(i, held[i].volume * Mathf.Clamp01(share), ComesInDrops(held[i].ThickShare));
        }
    }

    // Cum running back out of the belly over time.
    private void UpdateLeak(float inBelly) {
        KoboldGenes genes = kobold.GetGenes();
        bool male = genes != null && genes.sex == KoboldGenes.Sex.Male;
        if (genes == null || inBelly < (male ? maleStopBelow : 0.001f) || KoboldContacts.IsPenetrated(kobold)) {
            leakTimer = 0f;
            return;
        }
        // Thick cum runs out slower; a mix is somewhere in between.
        float thickShare = Mathf.Clamp01(thickInBelly / inBelly);
        float slower = Mathf.Lerp(1f, thickSlowerFactor, thickShare);
        float halfLife = (male ? maleHalfLifeSeconds : halfLifeSeconds) * slower;
        float slowest = male ? 0f : slowestPerSecond / slower;
        leakTimer += Time.deltaTime;
        if (leakTimer >= (male ? maleLeakInterval : leakInterval)) {
            float leaving = Mathf.Min(Mathf.Max(inBelly * (1f - Mathf.Pow(0.5f, leakTimer / halfLife)), slowest * leakTimer), inBelly);
            BellyStream.Drain(kobold, leaving);
            thickInBelly = Mathf.Max(thickInBelly - leaving * thickShare, 0f);
            leakTimer = 0f;
        }
        float perSecond = Mathf.Max(inBelly * Mathf.Log(2f) / halfLife, slowest);
        // Mostly Thick cum comes out as a thick drop now and then, otherwise as a stream (thick while there is a lot,
        // thin at the end).
        bool drops = !male || ComesInDrops(thickShare);
        float interval = drops ? dropInterval : streamInterval;
        if (!male) {
            interval = Mathf.Max(interval, slowDrop / perSecond);
        }
        leakStreamTimer -= Time.deltaTime;
        if (leakStreamTimer <= 0f) {
            leakStreamTimer = interval;
            ShowWhereItCameIn(inBelly, perSecond * interval, drops);
        }
    }

    // Splits a stream over the holes the cum came in through; cum from anywhere else (buckets, drinking) and cum
    // from a hole that is gone comes out of the anus.
    private void ShowWhereItCameIn(float inBelly, float volume, bool drops) {
        Kobold.PenetrableSet anus = BellyStream.Find(kobold, BellyStream.Hole.Anus);
        float toAnus = volume;
        if (cameIn != null && inBelly > 0f) {
            for (int i = 0; i < cameIn.Length && i < kobold.penetratables.Count; i++) {
                Kobold.PenetrableSet hole = kobold.penetratables[i];
                if (cameIn[i] <= 0f || hole == anus || !BellyStream.IsUsable(hole)) {
                    continue;
                }
                float share = volume * Mathf.Min(cameIn[i] / inBelly, 1f);
                toAnus -= share;
                if (share >= smallestStream) {
                    ShowOrDrop(hole, share, drops);
                }
            }
        }
        if (anus != null && toAnus >= smallestStream) {
            ShowOrDrop(anus, toAnus, drops);
        }
    }

    // Mostly Thick cum comes in drops instead of a stream.
    private static bool ComesInDrops(float thickShare) => thickShare >= 0.5f;

    private static void ShowOrDrop(Kobold.PenetrableSet hole, float volume, bool drop) {
        if (drop) {
            BellyStream.Drop(hole, volume);
        } else {
            BellyStream.Show(hole, volume);
        }
    }
}
