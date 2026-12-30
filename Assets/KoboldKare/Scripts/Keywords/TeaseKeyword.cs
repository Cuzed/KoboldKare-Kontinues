using UnityEngine;

// Tease: partners can't get past 95 % of what they need to cum until it has come. While it recovers after its
// orgasm (stimulation below 0) they are free, so with Echo everyone finishes together.
// Being held back builds up (HeldBack, below): the partner's balls grow and it cums a bigger load (a female makes
// more love), and the stimulation the partner can't take goes to the Tease instead, so the more it holds them back,
// the sooner it cums and lets them go.
public class TeaseKeyword : KeywordBase {
    private const float partnerCap = 0.95f;
    private const float overflowShare = 1f;   // share of what a held-back partner can't take that goes to the Tease

    public override KoboldKeyword Id => KoboldKeyword.Tease;
    public override string Name => "Tease";
    public override string Description => "partners can't cum before it does, and build up meanwhile";
    public override string Color => "#D98CFF";

    public override float PartnerStimulationCap => Self.stimulation >= 0f ? partnerCap : 1f;
    public override float HeldBackOverflowShare => overflowShare;
}

// How pent up a kobold is from being held back by a Tease partner. Every kobold has one (KoboldKeywordEffects); it
// counts whenever stimulation is held back (Kobold.AddStimulation), on every client like stimulation itself.
// - Factor: +5 % per second held back, up to x3. A kobold with a dick gets balls bigger by that much (a temporary
//   bonus, so the load is bigger too), a kobold without one makes that much more love when it cums.
// - Cumming empties it (the balls shrink back within a couple of seconds); let go without cumming, it fades slowly.
// The gene view shows "held back x2.1".
public class HeldBack {
    private const float perSecond = 0.05f;
    private const float maxFactor = 3f;
    private const float fadePerSecond = 0.02f;     // after the Tease lets go without it cumming
    private const float stillHeldSeconds = 0.5f;   // counts as held back this long after the last held-back stimulation
    private const float shrinkSeconds = 2f;

    private float lastHeldTime = float.NegativeInfinity;
    private float shown = 1f;   // what the balls show: follows Factor, but shrinks over shrinkSeconds after cumming

    public float Factor { get; private set; } = 1f;
    public string Status => Factor >= 1.05f ? $"held back x{Factor:0.0}" : null;

    public void Mark() {
        lastHeldTime = Time.time;
    }

    public void Tick(float dt) {
        bool held = Time.time - lastHeldTime < stillHeldSeconds;
        Factor = held ? Mathf.Min(Factor + perSecond * dt, maxFactor) : Mathf.MoveTowards(Factor, 1f, fadePerSecond * dt);
        shown = Factor >= shown ? Factor : Mathf.MoveTowards(shown, Factor, (maxFactor - 1f) / shrinkSeconds * dt);
    }

    public float BallBonus(Kobold k) {
        KoboldGenes genes = k.GetGenes();
        return genes != null && k.activeDicks.Count > 0 ? Mathf.Max(genes.ballSize, 0f) * (shown - 1f) : 0f;
    }

    public void OnOrgasm() {
        Factor = 1f;
    }
}
