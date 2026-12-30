using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: where cum goes when a kobold's dick cums into another kobold (DickDescriptor -> Kobold.CumInRPC).
// - What fits into the belly goes in as always (eggs, energy). The hole it came in through is remembered.
// - Too much for a full belly does not just vanish:
//     dick in the mouth  -> it runs out of the anus,
//     dick in the anus   -> it runs out of the mouth,
//     dick in the vagina -> the vagina holds it (up to the stomach size, more runs out beside the dick) and it gushes
//                           out once the dick is out.
//   If the other hole is plugged too, it runs out beside the dick.
// - Males: everything in the belly runs back out while no dick is inside them (a lot at first, then slower), out of
//   the holes it came in through. The last bit is digested (see CumConsumption).
// - Inflator (KoboldKeywordEffects.ForcesCumIn): the belly stretches instead, so nothing is ever too much.
// - Bottomless receiver: a share of what is too much stretches its stomach for good and goes in after all.
// - Thick giver: a vagina holds twice as much of its cum, and it runs out of a male three times slower, in thick drops.
// Runs on every client: the same RPCs arrive everywhere. Only the owner changes the belly, the streams are looks.
// Only kobold dicks count as plugging a hole, not toys or machines.
public class BellyFlow : MonoBehaviour {
    private const float maleHalfLifeSeconds = 20f;  // a male has half of its cum out after this long
    private const float maleStopBelow = 0.5f;       // less cum than this just digests
    private const float leakInterval = 0.25f;       // the belly is changed this often (owner)
    private const float streamInterval = 0.4f;      // a new stream is shown this often
    private const float gushDelay = 0.5f;           // the vagina lets go this long after the dick is out ...
    private const float gushSeconds = 1.5f;         // ... and is empty after about this long
    private const float smallestStream = 0.05f;
    private const float thickHoldFactor = 2f;       // a vagina holds this much more of Thick cum ...
    private const float thickSlowerFactor = 3f;     // ... and Thick cum runs out of a male this much slower,
    private const float dropInterval = 1.5f;        //     as a thick drop this often

    private Kobold kobold;
    private float[] cameIn;          // cum in the belly per hole it came through (index into kobold.penetratables)
    private float thickInBelly;      // how much of the cum in the belly is Thick
    private float vaginaHeld;        // too much cum the vagina is holding back
    private float gushPerSecond;
    private float unpluggedTime;
    private float leakTimer;
    private float streamTimer;
    private float maleStreamTimer;

    // Cum the vagina is holding on top of a full belly. The belly looks this much bigger and the HUD stomach bar
    // grows past its end by it (Kobold.RefreshBellySize, ReagentContentsDisplayUI).
    public float VaginaHeld => vaginaHeld;
    public event System.Action heldChanged;

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void SetHeld(float volume) {
        volume = Mathf.Max(volume, 0f);
        if (Mathf.Approximately(volume, vaginaHeld)) {
            return;
        }
        vaginaHeld = volume;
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
        Kobold.PenetrableSet entered = kobold.penetratables[holeIndex];
        switch (BellyStream.KindOf(entered)) {
            case BellyStream.Hole.Vagina:
                float canHold = Mathf.Max(kobold.bellyContainer.maxVolume, 0f) * (thick ? thickHoldFactor : 1f);
                float held = vaginaHeld + volume;
                if (held > canHold) {
                    BellyStream.Show(entered, held - canHold);
                    held = canHold;
                }
                SetHeld(held);
                break;
            case BellyStream.Hole.Mouth:
                RunOut(BellyStream.Hole.Anus, entered, volume);
                break;
            case BellyStream.Hole.Anus:
                RunOut(BellyStream.Hole.Mouth, entered, volume);
                break;
        }
    }

    // Out of the other end, or beside the dick if that one is plugged (or missing).
    private void RunOut(BellyStream.Hole otherEnd, Kobold.PenetrableSet entered, float volume) {
        Kobold.PenetrableSet target = BellyStream.Find(kobold, otherEnd);
        if (target == null || KoboldContacts.IsPlugged(target.penetratable)) {
            target = entered;
        }
        BellyStream.Show(target, volume);
    }

    // ---------- Running out over time ----------

    private void Update() {
        using var _ = PerfLog.Measure(PerfLog.Section.Belly);
        if (kobold.bellyContainer == null || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float inBelly = kobold.bellyContainer.GetVolumeOf(cum);
        ForgetWhatIsGone(inBelly);
        streamTimer -= Time.deltaTime;
        bool showStream = streamTimer <= 0f;
        if (showStream) {
            streamTimer = streamInterval;
        }
        UpdateVagina(showStream);
        UpdateMale(inBelly);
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

    private void UpdateVagina(bool showStream) {
        if (vaginaHeld <= 0f) {
            return;
        }
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina == null) {
            SetHeld(0f);   // no vagina any more (became male)
            return;
        }
        if (KoboldContacts.IsPlugged(vagina.penetratable)) {
            unpluggedTime = 0f;
            gushPerSecond = 0f;
            return;
        }
        unpluggedTime += Time.deltaTime;
        if (unpluggedTime < gushDelay || !showStream) {
            return;
        }
        if (gushPerSecond <= 0f) {
            gushPerSecond = Mathf.Max(vaginaHeld / gushSeconds, 1f);
        }
        float amount = Mathf.Min(vaginaHeld, gushPerSecond * streamInterval);
        SetHeld(vaginaHeld - amount);
        BellyStream.Show(vagina, amount);
    }

    // A contraction while cumming (FemaleThrob) pushes `share` of the held cum out of the vagina in one burst, beside
    // the dick if one is inside. Every client, like the rest of the vagina.
    public void SqueezeOut(float share) {
        if (vaginaHeld <= 0f) {
            return;
        }
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina == null) {
            return;
        }
        float amount = vaginaHeld * Mathf.Clamp01(share);
        SetHeld(vaginaHeld - amount);
        BellyStream.Show(vagina, amount);
    }

    private void UpdateMale(float inBelly) {
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null || genes.sex != KoboldGenes.Sex.Male || inBelly < maleStopBelow || KoboldContacts.IsPenetrated(kobold)) {
            leakTimer = 0f;
            return;
        }
        // Thick cum runs out slower; a mix is somewhere in between.
        float thickShare = inBelly > 0f ? Mathf.Clamp01(thickInBelly / inBelly) : 0f;
        float halfLife = maleHalfLifeSeconds * Mathf.Lerp(1f, thickSlowerFactor, thickShare);
        leakTimer += Time.deltaTime;
        if (leakTimer >= leakInterval) {
            float leaving = inBelly * (1f - Mathf.Pow(0.5f, leakTimer / halfLife));
            BellyStream.Drain(kobold, leaving);
            thickInBelly = Mathf.Max(thickInBelly - leaving * thickShare, 0f);
            leakTimer = 0f;
        }
        // Mostly Thick cum comes out as a thick drop now and then, otherwise as a stream (thick while there is a lot,
        // thin at the end).
        bool drops = thickShare >= 0.5f;
        float interval = drops ? dropInterval : streamInterval;
        maleStreamTimer -= Time.deltaTime;
        if (maleStreamTimer <= 0f) {
            maleStreamTimer = interval;
            float perSecond = inBelly * Mathf.Log(2f) / halfLife;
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

    private static void ShowOrDrop(Kobold.PenetrableSet hole, float volume, bool drop) {
        if (drop) {
            BellyStream.Drop(hole, volume);
        } else {
            BellyStream.Show(hole, volume);
        }
    }
}
