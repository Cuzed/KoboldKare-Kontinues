using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

// KoboldKare Kontinues: kobolds thrust on their own while one of their dicks is inside a hole.
// It moves the hips exactly like a player does by holding the hip key and moving the mouse
// (CharacterControllerAnimator.SetHipVector), so everything else follows by itself: the dick moving in the hole makes
// the stimulation, then throbbing, cumming and the keywords. The hip position is already synced to everyone.
//
// The rhythm follows the cum bar in two stages, like the throbbing (DickThrob):
//   up to 3/4 of the bar: slow, deep strokes that get faster and deeper;
//   from there to cumming: fast, shorter strokes, as if it can hardly hold back.
// Each stroke is a quick push in and a slower pull back. Every kobold has its own pace, and every stroke is a bit
// deeper or shallower than the last, so it doesn't look mechanical. It fades in and out instead of jumping.
// It pauses after cumming (until the cum bar is back at zero) and when the kobold has no energy left.
//
// Who does it:
//   kobolds nobody controls: on unless turned off (/autothrust others);
//   your own kobold: off unless you turn it on (F5 or /autothrust me). It stops while you steer the hips by hand.
// Both settings are remembered between sessions. Runs only on the kobold's owner.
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

    private const string ownPref = "AutoThrustOwn";
    private const string othersPref = "AutoThrustOthers";
    public static bool ForOwnKobold { get; private set; }
    public static bool ForOthers { get; private set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void LoadSettings() {
        ForOwnKobold = PlayerPrefs.GetInt(ownPref, 0) == 1;
        ForOthers = PlayerPrefs.GetInt(othersPref, 1) == 1;
    }

    public static bool ToggleOwn() {
        ForOwnKobold = !ForOwnKobold;
        PlayerPrefs.SetInt(ownPref, ForOwnKobold ? 1 : 0);
        return ForOwnKobold;
    }

    public static bool ToggleOthers() {
        ForOthers = !ForOthers;
        PlayerPrefs.SetInt(othersPref, ForOthers ? 1 : 0);
        return ForOthers;
    }

    private Kobold kobold;
    private CharacterControllerAnimator hips;
    private CharacterDescriptor descriptor;
    private PhotonView view;
    private float pace;
    private float phase;
    private float strokeDepth = 1f;
    private float fade;
    private bool moving;   // this wrote the hip position last frame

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
        if (isOwn && Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame) {
            bool on = ToggleOwn();
            CheatsProcessor.AppendText(on ? "Auto thrust on for your kobold (F5 turns it off).\n" : "Auto thrust off for your kobold.\n");
        }

        if (isOwn && SteeredByHand()) {
            // The player has the hips: let go at once and start fresh afterwards.
            fade = 0f;
            moving = false;
            return;
        }

        float dt = Time.deltaTime;
        fade = Mathf.MoveTowards(fade, Wanted(isOwn) ? 1f : 0f, dt / fadeSeconds);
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
        float depth = Stage(share, startDepth, stageDepth, endDepth) * strokeDepth * fade;
        hips.SetHipVector(new Vector2(0f, depth * Stroke(phase)));
    }

    private bool Wanted(bool isOwn) {
        bool allowed = isOwn ? ForOwnKobold : descriptor.GetPlayerControlled() == CharacterDescriptor.ControlType.AIPlayer && ForOthers;
        return allowed && kobold.stimulation >= 0f && kobold.GetEnergy() > 0f && IsInside();
    }

    private bool IsInside() {
        foreach (var dickSet in kobold.activeDicks) {
            if (dickSet.dick != null && dickSet.dick.TryGetPenetrable(out _)) {
                return true;
            }
        }
        return false;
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
