using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

// KoboldKare Kontinues: kobolds move their hips on their own during sex.
// It moves the hips exactly like a player does by holding the hip key and moving the mouse
// (CharacterControllerAnimator.SetHipVector), so everything else follows by itself: the dick moving in the hole makes
// the stimulation, then throbbing, cumming and the keywords. The hip position is already synced to everyone.
//
// Two roles:
//   Thrusting: one of its dicks is inside a hole. Its own rhythm, which follows the cum bar in two stages like the
//     throbbing (DickThrob): up to 3/4 of the bar slow, deep strokes getting faster and deeper; from there to
//     cumming fast, shorter ones, as if it can hardly hold back. Each stroke is a quick push in and a slower pull
//     back.
//   Receiving: another kobold's dick is inside it. While that kobold thrusts (on its own or moved by a player), it
//     meets every stroke, a bit less deep and slightly behind. While the other one keeps still, it moves on its own
//     instead (riding / pushing back), with the same rhythm as thrusting, a bit less deep. Either way it pushes
//     towards the other kobold, whether that one is in front or behind.
//   Thrusting comes first (a kobold that is in someone and has someone in itself thrusts).
// Every kobold has its own pace, and every stroke is a bit deeper or shallower than the last, so it doesn't look
// mechanical. It fades in and out instead of jumping. It rests 8 to 14 seconds after cumming and stops when the
// kobold has no energy left.
//
// Who does it:
//   kobolds nobody controls: each one can be switched on or off by looking at it and pressing F6 (Kobold.autoThrust,
//     saved with the kobold and synced; new kobolds have it on);
//   your own kobold: off unless you turn it on (F5 or /autothrust). It stops while you steer the hips by hand.
// Runs only on the kobold's owner.
public class AutoThrust : MonoBehaviour {
    private const float stageAt = 0.75f;        // share of the cum bar where the fast stage starts
    private const float startCycles = 0.7f;     // strokes per second when it starts,
    private const float stageCycles = 1.3f;     // at stageAt,
    private const float endCycles = 2.3f;       // and just before cumming
    private const float startDepth = 0.6f;      // how far the hips move (1 = as far as a player can move them),
    private const float stageDepth = 0.95f;     // at stageAt,
    private const float endDepth = 0.6f;        // and just before cumming
    private const float pushShare = 0.35f;      // share of a stroke spent pushing in; the rest is pulling back
    private const float pullBack = 0.5f;        // how far back the hips go, compared with how far in
    private const float strokeVariation = 0.15f;// each stroke is up to this much deeper or shallower
    private const float paceVariation = 0.15f;  // each kobold's own pace is up to this much faster or slower
    private const float fadeSeconds = 0.6f;     // time to fade the movement in or out
    private const float receiverDepth = 0.75f;  // receiving moves this much compared with thrusting
    private const float followDelay = 8f;       // how quickly a receiver catches up with the thruster (higher = less behind)
    private const float partnerMovingSpeed = 0.4f; // the thruster's hips move at least this fast (per second): it thrusts
    private const float partnerSpeedSmoothing = 4f;
    private const float minRestSeconds = 8f;    // rest after cumming, before it starts again
    private const float maxRestSeconds = 14f;

    private const string ownPref = "AutoThrustOwn";
    public static bool ForOwnKobold { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void LoadSettings() {
        ForOwnKobold = PlayerPrefs.GetInt(ownPref, 0) == 1;
    }

    public static bool ToggleOwn() {
        ForOwnKobold = !ForOwnKobold;
        PlayerPrefs.SetInt(ownPref, ForOwnKobold ? 1 : 0);
        return ForOwnKobold;
    }

    // Switches it for another kobold (everyone gets the change). Returns the new setting.
    public static bool Toggle(Kobold other) {
        bool on = !other.autoThrust;
        other.photonView.RPC(nameof(Kobold.SetAutoThrustRPC), RpcTarget.All, on);
        return on;
    }

    private Kobold kobold;
    private CharacterControllerAnimator hips;
    private CharacterDescriptor descriptor;
    private PhotonView view;
    private float pace;
    private float phase;
    private float strokeDepth = 1f;
    private float fade;
    private bool moving;          // this wrote the hip position last frame
    private float hipY;           // the last hip position this wrote
    private Kobold followed;      // receiving: the kobold whose hips it watches,
    private float followedLastY;  // where its hips were last frame,
    private float followedSpeed;  // and how fast they move (smoothed)
    private float restUntil;      // resting after cumming until then
    private bool wasRecovering;   // the cum bar was below zero last frame

    private void Awake() {
        kobold = GetComponent<Kobold>();
        hips = GetComponent<CharacterControllerAnimator>();
        descriptor = GetComponent<CharacterDescriptor>();
        view = GetComponent<PhotonView>();
        pace = 1f + Random.Range(-paceVariation, paceVariation);
        phase = Random.value;
    }

    private void Update() {
        if (view == null || !view.IsMine || hips == null || descriptor == null) {
            return;
        }
        bool isOwn = descriptor.GetPlayerControlled() == CharacterDescriptor.ControlType.LocalPlayer;
        if (isOwn) {
            HandleKeys();
            if (SteeredByHand()) {
                // The player has the hips: let go at once and start fresh afterwards.
                fade = 0f;
                moving = false;
                return;
            }
        }

        bool allowed = isOwn ? ForOwnKobold
            : descriptor.GetPlayerControlled() == CharacterDescriptor.ControlType.AIPlayer && kobold.autoThrust;
        bool ready = allowed && !Resting() && kobold.GetEnergy() > 0f;
        bool thrusting = ready && IsInside();
        Kobold partner = ready && !thrusting ? FindPenetrator() : null;
        WatchPartner(partner);

        float dt = Time.deltaTime;
        fade = Mathf.MoveTowards(fade, thrusting || partner != null ? 1f : 0f, dt / fadeSeconds);
        if (fade <= 0f) {
            if (moving) {
                hips.SetHipVector(Vector2.zero);
                moving = false;
            }
            return;
        }
        moving = true;

        float share = kobold.StimulationShare;
        phase += Stage(share, startCycles, stageCycles, endCycles) * pace * dt;
        if (phase >= 1f) {
            phase -= Mathf.Floor(phase);
            strokeDepth = 1f + Random.Range(-strokeVariation, strokeVariation);
        }
        float ownStroke = Stage(share, startDepth, stageDepth, endDepth) * strokeDepth * Stroke(phase);

        // Receiving, or fading out after the partner pulled out (then still towards where it was).
        Kobold receivingFrom = partner != null ? partner : !thrusting ? followed : null;
        float target;
        if (receivingFrom != null) {
            float towards = Towards(receivingFrom);
            if (partner != null && followedSpeed >= partnerMovingSpeed) {
                // Meet its strokes: when it pushes in, push towards it.
                float partnerY = partner.GetComponent<CharacterControllerAnimator>().GetHipVector().y;
                target = Mathf.Lerp(hipY, towards * partnerY * receiverDepth * fade, 1f - Mathf.Exp(-followDelay * dt));
            } else {
                target = towards * ownStroke * receiverDepth * fade;
            }
        } else {
            target = ownStroke * fade;
        }
        hipY = target;
        hips.SetHipVector(new Vector2(0f, hipY));
    }

    private void HandleKeys() {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) {
            return;
        }
        if (keyboard.f5Key.wasPressedThisFrame) {
            bool on = ToggleOwn();
            CheatsProcessor.AppendText(on ? "Auto thrust on for your kobold (F5 turns it off).\n" : "Auto thrust off for your kobold.\n");
        }
        if (keyboard.f6Key.wasPressedThisFrame) {
            GeneInspectorOverlay.FindLookedAt(kobold, out Kobold looked, out _);
            if (looked == null) {
                CheatsProcessor.AppendText("Look at a kobold and press F6 to switch its auto thrust on or off.\n");
            } else {
                bool on = Toggle(looked);
                CheatsProcessor.AppendText(on ? "Auto thrust on for this kobold.\n" : "Auto thrust off for this kobold.\n");
            }
        }
    }

    private bool IsInside() {
        foreach (var dickSet in kobold.activeDicks) {
            if (dickSet.IsInHole) {
                return true;
            }
        }
        return false;
    }

    // A kobold whose dick is inside this one, or null.
    private Kobold FindPenetrator() {
        if (followed != null && KoboldContacts.IsPenetrating(followed, kobold)) {
            return followed;
        }
        foreach (Kobold other in KoboldContacts.All) {
            if (other != null && other != kobold && KoboldContacts.IsPenetrating(other, kobold)) {
                return other;
            }
        }
        return null;
    }

    // Keeps track of how fast the partner's hips move, to tell whether it thrusts or keeps still.
    private void WatchPartner(Kobold partner) {
        if (partner == null) {
            return;   // keep the last one, so the fade out still knows where to push
        }
        float y = partner.GetComponent<CharacterControllerAnimator>().GetHipVector().y;
        if (partner != followed) {
            followed = partner;
            followedLastY = y;
            followedSpeed = 0f;
            return;
        }
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = Mathf.Abs(y - followedLastY) / dt;
        followedSpeed = Mathf.Lerp(followedSpeed, speed, 1f - Mathf.Exp(-partnerSpeedSmoothing * dt));
        followedLastY = y;
    }

    // +1 if the partner is in front of this kobold, -1 if behind: pushing the hips that way goes towards it.
    private float Towards(Kobold partner) {
        Vector3 toPartner = partner.hip.position - kobold.hip.position;
        return Vector3.Dot(toPartner, hips.GetFacingDirection()) >= 0f ? 1f : -1f;
    }

    // A short rest after cumming. Cumming drops the cum bar below zero, and on its own it takes minutes to get back,
    // so it starts again after the rest and thrusting brings the bar up, like a player does by hand.
    private bool Resting() {
        bool recovering = kobold.stimulation < 0f;
        if (recovering && !wasRecovering) {
            restUntil = Time.time + Random.Range(minRestSeconds, maxRestSeconds);
        }
        wasRecovering = recovering;
        return recovering && Time.time < restUntil;
    }

    private bool SteeredByHand() {
        return PlayerPossession.TryGetPlayerInstance(out var player) && player.kobold == kobold && player.SteeringHips;
    }

    // From the value at the start, to the one at stageAt, to the one just before cumming.
    private static float Stage(float share, float start, float stage, float end) {
        if (share < stageAt) {
            return Mathf.Lerp(start, stage, share / stageAt);
        }
        return Mathf.Lerp(stage, end, (share - stageAt) / (1f - stageAt));
    }

    // Where the hips are during a stroke: from pulled back (-pullBack) quickly in (1), then slowly back.
    private static float Stroke(float phase) {
        float t = phase < pushShare
            ? Mathf.SmoothStep(0f, 1f, phase / pushShare)
            : 1f - Mathf.SmoothStep(0f, 1f, (phase - pushShare) / (1f - pushShare));
        return Mathf.Lerp(-pullBack, 1f, t);
    }
}
