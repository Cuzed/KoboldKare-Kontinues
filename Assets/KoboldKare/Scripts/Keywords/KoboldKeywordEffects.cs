using PenetrationTech;
using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: connects a kobold to its keyword (see KeywordBase). Added to every kobold by Kobold.Awake.
// It holds the kobold's keyword instance, calls it every frame, and applies its looks. It knows nothing about single
// keywords: what a keyword does is in its own file. The game calls in here at these points:
//   Kobold.Cum                 -> LoadMultiplier, OnOrgasm, OnOtherOrgasm (Hot)
//   Kobold.AddStimulation      -> OwnStimulationMultiplier, StimulationCap, OnHeldBack (heldBack: Tease)
//   Kobold.SetGenes            -> dickBonus, ballBonus, breastBonus, GetShownColor
//   Kobold.ShownBallSize       -> ballBonus (load and what it takes to cum)
//   Gene view                  -> Status
//   BellyFlow                  -> ThickCum, FullBellyStretchShare
//   OvipositionSpot            -> LaysClutch
//   CumConsumption             -> NoEggsFromCum
//   Kobold.MilkRoutine         -> OnMilked
//   Kobold.BurnFat             -> FatBurnMultiplier
//   DickDescriptor (cumming)   -> PulseFactor, ForcesCumIn, OnCumInto
//   DickDescriptor (thrusting) -> PenetratorStimulation
public class KoboldKeywordEffects : MonoBehaviour {
    private Kobold kobold;
    private KeywordBase current;

    // Looks as last applied by Kobold.SetGenes (points on top of the bred values).
    public float dickBonus { get; private set; }
    public float ballBonus { get; private set; }
    public float breastBonus { get; private set; }
    private byte appliedHue, appliedBrightness, appliedSaturation;

    public KeywordBase Current => current;

    // How pent up this kobold is from being held back by a Tease partner (whatever its own keyword).
    public readonly HeldBack heldBack = new HeldBack();

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void Update() {
        using var _ = PerfLog.Measure(PerfLog.Section.Keywords);
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null) {
            return;
        }
        // A new keyword (mutation at birth, /sculpt, load) gets a fresh instance.
        if ((current?.Id ?? KoboldKeyword.None) != genes.keyword) {
            current = KoboldKeywords.Create(genes.keyword, kobold);
        }
        current?.Tick(Time.deltaTime);
        heldBack.Tick(Time.deltaTime);

        float newDick = current?.DickBonus ?? 0f;
        float newBalls = (current?.BallBonus ?? 0f) + heldBack.BallBonus(kobold);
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

    // When the kobold cums (every client): what the keyword adds on top of the balls (Cannon).
    public float LoadMultiplier => current?.LoadMultiplier ?? 1f;

    // How much faster the kobold's own stimulation comes (Hyper).
    public static float OwnStimulationMultiplier(Kobold k) => Mathf.Max(k.keywordEffects?.current?.StimulationMultiplier ?? 1f, 0f);

    // For the gene view: e.g. how pent up a Hyper is.
    public string Status(KoboldKeyword keyword) => current != null && current.Id == keyword ? current.Status : null;

    public void OnOrgasm() {
        current?.OnOrgasm();
        heldBack.OnOrgasm();
    }

    // `who` came: tells every other kobold's keyword (Hot).
    public static void OnOtherOrgasm(Kobold who) {
        foreach (Kobold k in KoboldContacts.All) {
            if (k != null && k != who) {
                k.keywordEffects?.current?.OnOtherOrgasm(who);
            }
        }
    }

    public static int PulseFactor(Kobold k) => Mathf.Max(k.keywordEffects?.current?.PulseFactor ?? 1, 1);

    public static bool ForcesCumIn(Kobold k) => k.keywordEffects?.current?.ForcesCumIn ?? false;

    public static bool ThickCum(Kobold k) => k != null && (k.keywordEffects?.current?.ThickCum ?? false);

    public static float FullBellyStretchShare(Kobold k) => Mathf.Clamp01(k.keywordEffects?.current?.FullBellyStretchShare ?? 0f);

    public static bool LaysClutch(Kobold k) => k.keywordEffects?.current?.LaysClutch ?? false;

    public static bool NoEggsFromCum(Kobold k) => k.keywordEffects?.current?.NoEggsFromCum ?? false;

    public static float FatBurnMultiplier(Kobold k) => Mathf.Max(k.keywordEffects?.current?.FatBurnMultiplier ?? 1f, 0f);

    public void OnMilked() {
        current?.OnMilked();
    }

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
        foreach (Kobold other in KoboldContacts.All) {
            KeywordBase keyword = HoldingBack(other, k);
            if (keyword != null) {
                cap = Mathf.Min(cap, keyword.PartnerStimulationCap);
            }
        }
        return cap;
    }

    // Kobold.AddStimulation held back `blocked` stimulation of k (it is at its cap): k builds up (HeldBack), and the
    // partners holding it back get their share of it (Tease). Stimulation passed on this way is not passed on again,
    // so two Teases holding each other back don't send it back and forth.
    private static bool passingOn;
    public static void OnHeldBack(Kobold k, float blocked) {
        k.keywordEffects?.heldBack.Mark();
        if (passingOn) {
            return;
        }
        passingOn = true;
        try {
            foreach (Kobold other in KoboldContacts.All) {
                KeywordBase keyword = HoldingBack(other, k);
                if (keyword != null && keyword.HeldBackOverflowShare > 0f) {
                    other.AddStimulation(blocked * keyword.HeldBackOverflowShare);
                }
            }
        } finally {
            passingOn = false;
        }
    }

    // The keyword of `other` if it is a partner of k that holds k back right now, else null.
    private static KeywordBase HoldingBack(Kobold other, Kobold k) {
        KeywordBase keyword = other != null && other != k ? other.keywordEffects?.current : null;
        if (keyword == null || keyword.PartnerStimulationCap >= 1f) {
            return null;
        }
        return KoboldContacts.IsPenetrating(k, other) || KoboldContacts.IsPenetrating(other, k) ? keyword : null;
    }
}
