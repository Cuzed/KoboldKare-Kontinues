using System.Collections.Generic;
using NetStack.Serialization;
using PenetrationTech;
using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: what keywords do in play (the live part; the mutation part is in KoboldKeywords).
// Added to every kobold by Kobold.Awake. Looks only (Swell, Inflatee, Chameleon) are worked out on every client
// from synced data; anything that changes stimulation, energy or belly contents happens on the owner only.
// Hooks used elsewhere: Kobold.Cum (Echo, Hyper), DickDescriptor.CumRoutine (Inflator, Cannon, Aphrodisiac,
// Nourishing), Kobold.SetGenes (display bonuses and colour).
public class KoboldKeywordEffects : MonoBehaviour {
    // --- Tuning (points, not percent) ---
    public static float inflateeBreastPerUnit = 0.5f;     // breast points per unit of cum/egg in the belly
    public static float swellPerBall = 0.5f;              // dick points at full arousal per ball point
    public static float hyperPerMinute = 0.1f;            // load +10 % per minute without cumming ...
    public static float hyperMaxMultiplier = 3f;          // ... up to x3
    public static int cannonStreamFactor = 5;             // pulses this many times as many and as short: a stream
    public static float cannonLoadMultiplier = 1.5f;
    public static float leakerPerSecond = 0.02f;          // share of the ball size leaked per second while inside
    public static float sensitivePerSecond = 0.5f;        // stimulation points per second while held
    public static float hotRadius = 3f;
    public static float hotPerSecond = 0.2f;              // stimulation points per second for kobolds nearby
    public static float aphrodisiacPerUnit = 0.5f;        // receiver's stimulation points per unit of cum
    public static float nourishingPerUnit = 0.1f;         // receiver's energy per unit of cum
    public static float chameleonSeconds = 300f;          // time to take on a partner's colour fully

    private static readonly List<Kobold> kobolds = new List<Kobold>();
    private static readonly List<Kobold> partnerBuffer = new List<Kobold>();

    private Kobold kobold;
    private float lastOrgasmTime;
    private float leakTimer;
    private float partnerScanTimer;

    // Display only: added on top of the bred values by Kobold.SetGenes.
    public float breastBonus { get; private set; }
    public float dickBonus { get; private set; }
    private bool chameleonActive;
    private float shownHue, shownBrightness, shownSaturation;
    private Kobold lastPartner;
    private byte appliedHue, appliedBrightness, appliedSaturation;

    private KoboldKeyword Keyword => kobold.GetGenes()?.keyword ?? KoboldKeyword.None;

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

    // --- Hooks ---

    // Called when the kobold cums: the load multiplier for this orgasm (Hyper), and starts counting again.
    public float TakeOrgasmLoadMultiplier() {
        float minutes = (Time.time - lastOrgasmTime) / 60f;
        lastOrgasmTime = Time.time;
        return Keyword == KoboldKeyword.Hyper ? Mathf.Min(1f + hyperPerMinute * minutes, hyperMaxMultiplier) : 1f;
    }

    // Echo: partners cum along. Runs on every client (Cum is an RPC); each partner's owner triggers its orgasm.
    // Partners still recovering (stimulation below 0) don't, so two echoes don't bounce back and forth.
    public void OnOrgasm() {
        if (Keyword != KoboldKeyword.Echo) {
            return;
        }
        // A copy: an RPC to All runs right away here, and the partner's Cum asks for partners again.
        foreach (Kobold partner in new List<Kobold>(GetPartners(kobold))) {
            if (partner.photonView.IsMine && partner.stimulation >= 0f && partner.TryConsumeEnergy(1)) {
                partner.photonView.RPC(nameof(Kobold.Cum), RpcTarget.All);
            }
        }
    }

    // A dick of `giver` put cum into `container`; only called on the giver's owner.
    public static void OnCumInto(Kobold giver, GenericReagentContainer container, float volume) {
        KoboldKeyword keyword = giver.GetGenes()?.keyword ?? KoboldKeyword.None;
        if (keyword != KoboldKeyword.Aphrodisiac && keyword != KoboldKeyword.Nourishing) {
            return;
        }
        Kobold receiver = container.GetComponentInParent<Kobold>();
        if (receiver == null || receiver == giver || receiver.bellyContainer != container) {
            return;
        }
        receiver.photonView.RPC(nameof(Kobold.KeywordCumReceivedRPC), RpcTarget.All, (byte)keyword, volume);
    }

    // On every client, from Kobold.KeywordCumReceivedRPC; only the receiver's owner applies it.
    public void OnCumReceived(KoboldKeyword giverKeyword, float volume) {
        if (!kobold.photonView.IsMine) {
            return;
        }
        if (giverKeyword == KoboldKeyword.Aphrodisiac) {
            kobold.PumpUpDick(volume * 0.05f);
            kobold.AddStimulation(volume * aphrodisiacPerUnit);
        } else if (giverKeyword == KoboldKeyword.Nourishing) {
            float energy = Mathf.Min(kobold.GetEnergy() + volume * nourishingPerUnit, kobold.GetMaxEnergy());
            kobold.SetEnergyRPC(energy);
        }
    }

    public static bool ForcesCumIn(KoboldKeyword keyword) => keyword == KoboldKeyword.Inflator;

    // Colour the body shows (Chameleon), else the bred one.
    public void GetShownColor(KoboldGenes genes, out byte hue, out byte brightness, out byte saturation) {
        if (chameleonActive && genes.keyword == KoboldKeyword.Chameleon) {
            hue = (byte)Mathf.RoundToInt(Mathf.Repeat(shownHue, 256f));
            brightness = (byte)Mathf.RoundToInt(shownBrightness);
            saturation = (byte)Mathf.RoundToInt(shownSaturation);
        } else {
            hue = genes.hue;
            brightness = genes.brightness;
            saturation = genes.saturation;
        }
    }

    // Who this kobold is having sex with right now: a dick of one in a hole of the other, either way.
    public static List<Kobold> GetPartners(Kobold k) {
        partnerBuffer.Clear();
        foreach (Kobold other in kobolds) {
            if (other != null && other != k && (IsPenetrating(k, other) || IsPenetrating(other, k))) {
                partnerBuffer.Add(other);
            }
        }
        return partnerBuffer;
    }

    private static bool IsPenetrating(Kobold a, Kobold b) {
        foreach (var set in a.activeDicks) {
            if (set.inside && set.dick != null && set.dick.TryGetPenetrable(out Penetrable hole) &&
                hole != null && hole.GetComponentInParent<Kobold>() == b) {
                return true;
            }
        }
        return false;
    }

    // --- Live effects ---

    private void Update() {
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null) {
            return;
        }
        KoboldKeyword keyword = genes.keyword;
        float dt = Time.deltaTime;
        bool mine = kobold.photonView.IsMine;

        float newBreastBonus = keyword == KoboldKeyword.Inflatee ? BellyCumAndEggs() * inflateeBreastPerUnit : 0f;
        float newDickBonus = keyword == KoboldKeyword.Swell ? kobold.Arousal * genes.ballSize * swellPerBall : 0f;

        switch (keyword) {
            case KoboldKeyword.Sensitive:
                if (mine && kobold.grabbed) {
                    kobold.AddStimulation(sensitivePerSecond * dt);
                }
                break;
            case KoboldKeyword.Hot:
                foreach (Kobold other in kobolds) {
                    if (other != null && other != kobold && other.photonView.IsMine &&
                        (other.transform.position - transform.position).sqrMagnitude < hotRadius * hotRadius) {
                        other.AddStimulation(hotPerSecond * dt);
                    }
                }
                break;
            case KoboldKeyword.Leaker:
                if (mine) {
                    Leak(genes, dt);
                }
                break;
            case KoboldKeyword.Chameleon:
                UpdateChameleon(genes, dt);
                break;
        }
        if (keyword != KoboldKeyword.Chameleon) {
            chameleonActive = false;
            lastPartner = null;
        }

        GetShownColor(genes, out byte hue, out byte brightness, out byte saturation);
        bool colorChanged = hue != appliedHue || brightness != appliedBrightness || saturation != appliedSaturation;
        bool sizesChanged = Mathf.Abs(newBreastBonus - breastBonus) > 0.1f || Mathf.Abs(newDickBonus - dickBonus) > 0.1f ||
                            (newBreastBonus == 0f && breastBonus != 0f) || (newDickBonus == 0f && dickBonus != 0f);
        if (sizesChanged) {
            breastBonus = newBreastBonus;
            dickBonus = newDickBonus;
        }
        if (sizesChanged || colorChanged) {
            kobold.RefreshKeywordDisplay(sizesChanged, colorChanged);
        }
    }

    // Kobold.SetGenes calls this after applying the colour, so a change is only applied once.
    public void MarkColorApplied(byte hue, byte brightness, byte saturation) {
        appliedHue = hue;
        appliedBrightness = brightness;
        appliedSaturation = saturation;
    }

    private float BellyCumAndEggs() {
        if (kobold.bellyContainer == null) {
            return 0f;
        }
        float volume = 0f;
        if (ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            volume += kobold.bellyContainer.GetVolumeOf(cum);
        }
        if (ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            volume += kobold.bellyContainer.GetVolumeOf(egg);
        }
        return volume;
    }

    // Leaker: while a dick is inside a hole, a trickle of cum goes in, about once a second.
    private void Leak(KoboldGenes genes, float dt) {
        leakTimer += dt;
        if (leakTimer < 1f) {
            return;
        }
        float volume = genes.ballSize * leakerPerSecond * leakTimer;
        leakTimer = 0f;
        if (volume <= 0f || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        foreach (var set in kobold.activeDicks) {
            if (!set.inside || set.dick == null || !set.dick.TryGetPenetrable(out Penetrable hole) || hole == null) {
                continue;
            }
            GenericReagentContainer container = hole.GetComponentInParent<GenericReagentContainer>();
            if (container == null) {
                continue;
            }
            ReagentContents alloc = new ReagentContents();
            alloc.AddMix(cum.GetReagent(volume));
            BitBuffer buffer = new BitBuffer(4);
            buffer.AddReagentContents(alloc);
            container.photonView.RPC(nameof(GenericReagentContainer.AddMixRPC), RpcTarget.All, buffer,
                kobold.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);
        }
    }

    // Chameleon: the shown colour slides towards the last partner's over chameleonSeconds; the gene stays.
    private void UpdateChameleon(KoboldGenes genes, float dt) {
        // No partner yet (or again after a load): the own colour.
        if (!chameleonActive || lastPartner == null) {
            shownHue = genes.hue;
            shownBrightness = genes.brightness;
            shownSaturation = genes.saturation;
            chameleonActive = true;
        }
        partnerScanTimer -= dt;
        if (partnerScanTimer <= 0f) {
            partnerScanTimer = 0.5f;
            List<Kobold> partners = GetPartners(kobold);
            if (partners.Count > 0) {
                lastPartner = partners[0];
            }
        }
        KoboldGenes target = lastPartner != null ? lastPartner.GetGenes() : genes;
        if (target == null) {
            return;
        }
        // Moves the full range (256) in chameleonSeconds; hue the short way round.
        float step = 256f / chameleonSeconds * dt;
        float hueDelta = Mathf.DeltaAngle(shownHue / 256f * 360f, target.hue / 256f * 360f) / 360f * 256f;
        shownHue = Mathf.Repeat(shownHue + Mathf.Clamp(hueDelta, -step, step), 256f);
        shownBrightness = Mathf.MoveTowards(shownBrightness, target.brightness, step);
        shownSaturation = Mathf.MoveTowards(shownSaturation, target.saturation, step);
    }
}
