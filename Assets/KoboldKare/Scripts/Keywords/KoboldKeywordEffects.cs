using System.Collections.Generic;
using PenetrationTech;
using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: connects a kobold to its keyword (see KeywordBase). Added to every kobold by Kobold.Awake.
// It holds the kobold's keyword instance, calls it every frame, and applies its looks. It knows nothing about single
// keywords: what a keyword does is in its own file. The game calls in here at these points:
//   Kobold.Cum                 -> TakeOrgasmLoadMultiplier, OnOrgasm
//   Kobold.AddStimulation      -> StimulationCap
//   Kobold.SetGenes            -> dickBonus, ballBonus, breastBonus, GetShownColor
//   DickDescriptor (cumming)   -> StreamFactor, ForcesCumIn, OnCumInto
//   DickDescriptor (thrusting) -> PenetratorStimulation
public class KoboldKeywordEffects : MonoBehaviour {
    private static readonly List<Kobold> kobolds = new List<Kobold>();
    public static IReadOnlyList<Kobold> AllKobolds => kobolds;

    private Kobold kobold;
    private KeywordBase current;
    private float lastOrgasmTime;

    // Looks as last applied by Kobold.SetGenes (points on top of the bred values).
    public float dickBonus { get; private set; }
    public float ballBonus { get; private set; }
    public float breastBonus { get; private set; }
    private byte appliedHue, appliedBrightness, appliedSaturation;

    public KeywordBase Current => current;

    private void Awake() {
        kobold = GetComponent<Kobold>();
        lastOrgasmTime = Time.time;
    }

    private void OnEnable() {
        if (kobold != null && !kobolds.Contains(kobold)) {
            kobolds.Add(kobold);
        }
    }

    private void OnDisable() {
        kobolds.Remove(kobold);
    }

    private void Update() {
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null) {
            return;
        }
        // A new keyword (mutation at birth, /sculpt, load) gets a fresh instance.
        if ((current?.Id ?? KoboldKeyword.None) != genes.keyword) {
            current = KoboldKeywords.Create(genes.keyword, kobold);
        }
        current?.Tick(Time.deltaTime);

        float newDick = current?.DickBonus ?? 0f;
        float newBalls = current?.BallBonus ?? 0f;
        float newBreast = current?.BreastBonus ?? 0f;
        bool sizesChanged = Changed(newDick, dickBonus) || Changed(newBalls, ballBonus) || Changed(newBreast, breastBonus);
        if (sizesChanged) {
            dickBonus = newDick;
            ballBonus = newBalls;
            breastBonus = newBreast;
        }
        GetShownColor(genes, out byte hue, out byte brightness, out byte saturation);
        bool colorChanged = hue != appliedHue || brightness != appliedBrightness || saturation != appliedSaturation;
        if (sizesChanged || colorChanged) {
            kobold.RefreshKeywordDisplay(sizesChanged, colorChanged);
        }
    }

    // Worth re-applying: moved a bit, or back to nothing.
    private static bool Changed(float now, float applied) {
        return Mathf.Abs(now - applied) > 0.1f || (now == 0f && applied != 0f);
    }

    // ---------- Called by the game ----------

    // Colour the body shows: the keyword's (Chameleon), else the bred one.
    public void GetShownColor(KoboldGenes genes, out byte hue, out byte brightness, out byte saturation) {
        if (current == null || current.Id != genes.keyword || !current.TryGetShownColor(out hue, out brightness, out saturation)) {
            hue = genes.hue;
            brightness = genes.brightness;
            saturation = genes.saturation;
        }
    }

    // Kobold.SetGenes calls this after applying the colour, so a change is only applied once.
    public void MarkColorApplied(byte hue, byte brightness, byte saturation) {
        appliedHue = hue;
        appliedBrightness = brightness;
        appliedSaturation = saturation;
    }

    // When the kobold cums (every client): the load for this orgasm, then the clock starts again.
    public float TakeOrgasmLoadMultiplier() {
        float minutes = (Time.time - lastOrgasmTime) / 60f;
        lastOrgasmTime = Time.time;
        return current?.LoadMultiplier(minutes) ?? 1f;
    }

    public void OnOrgasm() {
        current?.OnOrgasm();
    }

    public static int StreamFactor(Kobold k) => Mathf.Max(k.keywordEffects?.current?.StreamFactor ?? 1, 1);

    public static bool ForcesCumIn(Kobold k) => k.keywordEffects?.current?.ForcesCumIn ?? false;

    // A dick of `giver` put cum into `container`; only called on the giver's owner.
    public static void OnCumInto(Kobold giver, GenericReagentContainer container, float volume) {
        KeywordBase keyword = giver.keywordEffects?.current;
        if (keyword == null || !keyword.AffectsCumReceiver) {
            return;
        }
        Kobold receiver = container.GetComponentInParent<Kobold>();
        if (receiver == null || receiver == giver || receiver.bellyContainer != container) {
            return;
        }
        receiver.photonView.RPC(nameof(Kobold.KeywordCumReceivedRPC), RpcTarget.All, (byte)keyword.Id, volume);
    }

    // From Kobold.KeywordCumReceivedRPC, on every client; only the receiver's owner applies it.
    public void OnCumReceived(KoboldKeyword giverKeyword, float volume) {
        if (kobold.photonView.IsMine) {
            KoboldKeywords.Get(giverKeyword)?.OnCumReceivedBy(kobold, volume);
        }
    }

    // Stimulation a kobold gets from thrusting into `hole` (Tight).
    public static float PenetratorStimulation(Penetrable hole, float amount) {
        Kobold owner = hole != null ? hole.GetComponentInParent<Kobold>() : null;
        KeywordBase keyword = owner != null ? owner.keywordEffects?.current : null;
        return amount * (keyword?.PenetratorStimulationMultiplier ?? 1f);
    }

    // Share of what it needs to cum this kobold may reach right now (Tease partners hold it back).
    public static float StimulationCap(Kobold k) {
        float cap = 1f;
        foreach (Kobold other in kobolds) {
            KeywordBase keyword = other != null && other != k ? other.keywordEffects?.current : null;
            if (keyword == null || keyword.PartnerStimulationCap >= 1f) {
                continue;
            }
            if (IsPenetrating(k, other) || IsPenetrating(other, k)) {
                cap = Mathf.Min(cap, keyword.PartnerStimulationCap);
            }
        }
        return cap;
    }

    // ---------- Partners ----------

    // Who `k` is having sex with right now: a dick of one in a hole of the other, either way. A new list.
    public static List<Kobold> GetPartners(Kobold k) {
        var partners = new List<Kobold>();
        foreach (Kobold other in kobolds) {
            if (other != null && other != k && (IsPenetrating(k, other) || IsPenetrating(other, k))) {
                partners.Add(other);
            }
        }
        return partners;
    }

    public static bool IsPenetrating(Kobold a, Kobold b) {
        foreach (var set in a.activeDicks) {
            if (set.inside && set.dick != null && set.dick.TryGetPenetrable(out Penetrable hole) &&
                hole != null && hole.GetComponentInParent<Kobold>() == b) {
                return true;
            }
        }
        return false;
    }
}
