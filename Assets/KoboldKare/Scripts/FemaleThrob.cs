using System.Collections.Generic;
using JigglePhysics;
using Naelstrof.Inflatable;
using UnityEngine;

// KoboldKare Kontinues: the female counterpart to DickThrob, for every kobold with a vagina (females and futas),
// called from Kobold.LateUpdate.
// - From half the cum bar on, the vagina contracts: it quickly clenches (pulled inwards, the VagPush shape), holds a
//   moment, slowly lets go with a slight push outwards (VagPull), rests, and again. It builds up like the dick throb:
//   to the middle (3/4 of the bar) stronger and slower, from there to cumming faster and a bit shallower.
// - Every contraction gives the breasts a small push upwards through their jiggle physics (no size change), and
//   gives every kobold whose dick is inside the vagina some stimulation: she squeezes him.
// - When she cums: a few strong contractions in a row instead. Each pushes a share of the cum the vagina holds back
//   (BellyFlow.SqueezeOut) out in a burst, beside the dick if one is inside, and squeezes the dick harder.
// The shapes are only ever raised above what the penetration listener (PushPullExpandBlendshapeListener) sets: it
// writes them anew every Update, this runs after it in LateUpdate, so nothing is left behind and it never fights a
// dick, egg or toy inside. On every client from its own idea of the stimulation, like the dick throb. Looks, except
// the squeeze stimulation and the bursts (which run on every client, like the rest of BellyFlow).
public class FemaleThrob {
    private const float startAt = 0.5f;            // share of the cum bar where the contractions start
    private const float peakAt = 0.5f;             // share of the way (startAt to cumming) where they are strongest
    private const float startCycles = 0.33f;       // contractions per second at startAt,
    private const float peakCycles = 0.5f;         // at the strongest,
    private const float endCycles = 1.2f;          // and just before cumming
    private const float startStrength = 0.4f;      // how strong (1 = full shapes, push, squeeze): at startAt,
    private const float peakStrength = 1f;         // at the strongest,
    private const float endStrength = 0.6f;        // and just before cumming
    private const float clenchUntil = 0.12f;       // share of the cycle spent quickly clenching,
    private const float holdUntil = 0.25f;         // holding,
    private const float releaseUntil = 0.7f;       // slowly letting go (with the push outwards), then resting

    private const float maxClench = 60f;           // VagPush weight (of 100) at full strength
    private const float maxRelease = 25f;          // VagPull weight (of 100) at full strength, when letting go
    private const float squeezeStimulation = 0.25f; // stimulation per contraction for a dick inside, at full strength
    private const float breastKickSeconds = 0.1f;  // how long the push upwards on the breasts lasts,
    private const float breastKickG = 3f;          // and how strong it is (in g) at full strength

    private const int orgasmContractions = 5;      // when cumming: this many contractions,
    private const float orgasmCycles = 1.5f;       // this many per second,
    private const float orgasmStartStrength = 1.4f; // from this strong
    private const float orgasmEndStrength = 0.7f;  // to this strong;
    private const float orgasmSqueeze = 2f;        // the squeeze on a dick this much stronger than normally;
    private const float squeezeOutPlugged = 0.15f; // each pushes this share of the held cum out with a dick inside,
    private const float squeezeOutOpen = 0.3f;     // and this share without

    private float phase;              // 0..1 through the current contraction
    private bool active;              // contracting (or cumming) right now
    private int orgasmLeft;           // contractions of the current orgasm still to come, the current one included
    private float strength;           // of the current contraction
    private float kickLeft;           // seconds the breast push still lasts
    private float kickStrength;
    private readonly List<JiggleRigBuilder> kickedBuilders = new List<JiggleRigBuilder>();
    private readonly Dictionary<Mesh, Vector2Int> shapeIds = new Dictionary<Mesh, Vector2Int>();   // VagPush, VagPull
    private readonly Dictionary<SkinnedMeshRenderer, Vector2> written = new Dictionary<SkinnedMeshRenderer, Vector2>(); // last VagPush, VagPull set here
    private readonly List<Kobold> squeezed = new List<Kobold>();

    // Kobold.Cum, on every client.
    public void OnOrgasm(Kobold kobold) {
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina == null) {
            return;
        }
        orgasmLeft = orgasmContractions;
        StartContraction(kobold, vagina, orgasmStartStrength);
    }

    public void Update(Kobold kobold, float dt) {
        UpdateBreastKick(kobold, dt);
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        if (vagina == null) {
            Stop(kobold);
            orgasmLeft = 0;
            return;
        }
        if (orgasmLeft > 0) {
            phase += orgasmCycles * dt;
            if (phase >= 1f) {
                orgasmLeft--;
                if (orgasmLeft > 0) {
                    float done = (orgasmContractions - orgasmLeft) / (float)(orgasmContractions - 1);
                    StartContraction(kobold, vagina, Mathf.Lerp(orgasmStartStrength, orgasmEndStrength, done));
                } else {
                    Stop(kobold);
                    return;
                }
            }
        } else {
            float t = Mathf.Clamp01((kobold.StimulationShare - startAt) / (1f - startAt));   // 0 at startAt, 1 just before cumming
            if (t <= 0f) {
                Stop(kobold);
                return;
            }
            float cycleStrength = Stage(t, startStrength, peakStrength, endStrength);
            if (!active) {
                StartContraction(kobold, vagina, cycleStrength);
            } else {
                phase += Stage(t, startCycles, peakCycles, endCycles) * dt;
                if (phase >= 1f) {
                    StartContraction(kobold, vagina, cycleStrength);
                }
            }
            strength = cycleStrength;
        }
        SetShapes(kobold, Clench(phase) * strength * maxClench, Release(phase) * strength * maxRelease);
    }

    // No more contractions: once more with nothing, so meshes without the listener drop what was set here.
    private void Stop(Kobold kobold) {
        if (active) {
            SetShapes(kobold, 0f, 0f);
            written.Clear();
        }
        active = false;
    }

    private void StartContraction(Kobold kobold, Kobold.PenetrableSet vagina, float newStrength) {
        active = true;
        phase = 0f;
        strength = newStrength;
        kickLeft = breastKickSeconds;
        kickStrength = newStrength;
        bool orgasm = orgasmLeft > 0;
        bool plugged = false;
        // Squeeze every dick inside (collected first: the stimulation may make one cum right away).
        squeezed.Clear();
        foreach (Kobold other in KoboldContacts.All) {
            if (other == null || other == kobold) {   // not her own dick (a futa on herself): no squeezing herself
                continue;
            }
            foreach (var dick in other.activeDicks) {
                if (dick.inside && dick.dick != null && dick.dick.TryGetPenetrable(out var hole) && hole == vagina.penetratable) {
                    squeezed.Add(other);
                    break;
                }
            }
        }
        foreach (Kobold other in squeezed) {
            plugged = true;
            other.AddStimulation(squeezeStimulation * newStrength * (orgasm ? orgasmSqueeze : 1f));
        }
        if (orgasm && kobold.bellyFlow != null) {
            kobold.bellyFlow.SqueezeOut(plugged ? squeezeOutPlugged : squeezeOutOpen);
        }
    }

    // A value that goes smoothly from `start` (t = 0) to `peak` (t = peakAt) and on to `end` (t = 1).
    private static float Stage(float t, float start, float peak, float end) {
        return t < peakAt
            ? Mathf.Lerp(start, peak, Mathf.SmoothStep(0f, 1f, t / peakAt))
            : Mathf.Lerp(peak, end, Mathf.SmoothStep(0f, 1f, (t - peakAt) / (1f - peakAt)));
    }

    // How clenched, 0..1: quickly in, hold, slowly let go.
    private static float Clench(float phase) {
        if (phase < clenchUntil) {
            return Mathf.SmoothStep(0f, 1f, phase / clenchUntil);
        }
        if (phase < holdUntil) {
            return 1f;
        }
        if (phase < releaseUntil) {
            return 1f - Mathf.SmoothStep(0f, 1f, (phase - holdUntil) / (releaseUntil - holdUntil));
        }
        return 0f;
    }

    // The slight push outwards while letting go, 0..1: a soft hump over the release.
    private static float Release(float phase) {
        if (phase < holdUntil || phase > releaseUntil) {
            return 0f;
        }
        return Mathf.Sin((phase - holdUntil) / (releaseUntil - holdUntil) * Mathf.PI);
    }

    private void SetShapes(Kobold kobold, float push, float pull) {
        foreach (Renderer r in kobold.BodyRenderers) {
            if (!(r is SkinnedMeshRenderer renderer) || renderer.sharedMesh == null) {
                continue;
            }
            Vector2Int ids = ShapeIds(renderer.sharedMesh);
            written.TryGetValue(renderer, out Vector2 last);
            last.x = Raise(renderer, ids.x, last.x, push);
            last.y = Raise(renderer, ids.y, last.y, pull);
            written[renderer] = last;
        }
    }

    // Sets the shape to `value` or what the listener set this frame, whichever is more. Not every body mesh has the
    // listener on it: a weight still at what was written here last frame was not set anew, so it counts as 0.
    private static float Raise(SkinnedMeshRenderer renderer, int id, float lastWritten, float value) {
        if (id < 0) {
            return 0f;
        }
        float current = renderer.GetBlendShapeWeight(id);
        float set = Mathf.Min(Mathf.Max(Mathf.Approximately(current, lastWritten) ? 0f : current, value), 100f);
        renderer.SetBlendShapeWeight(id, set);
        return set;
    }

    private Vector2Int ShapeIds(Mesh mesh) {
        if (!shapeIds.TryGetValue(mesh, out Vector2Int ids)) {
            ids = new Vector2Int(mesh.GetBlendShapeIndex("VagPush"), mesh.GetBlendShapeIndex("VagPull"));
            shapeIds[mesh] = ids;
        }
        return ids;
    }

    // The push upwards on the breasts: a short "wind" on their jiggle rig, strong enough to lift them by
    // breastKickG g for a moment (the rig turns wind into a pull by its air drag, so it is divided out again).
    // The breasts' rig builder holds nothing else.
    private void UpdateBreastKick(Kobold kobold, float dt) {
        if (kickLeft <= 0f) {
            if (kickedBuilders.Count > 0) {
                foreach (var builder in kickedBuilders) {
                    if (builder != null) {
                        builder.wind = Vector3.zero;
                    }
                }
                kickedBuilders.Clear();
            }
            return;
        }
        kickLeft -= dt;
        foreach (InflatableListener listener in kobold.GetAllInflatableListeners()) {
            if (!(listener is InflatableBreast breast) || breast.RigBuilder == null || breast.JiggleRig == null) {
                continue;
            }
            float airDrag = breast.JiggleRig.jiggleSettings.GetData().airDrag;
            if (airDrag < 0.001f) {
                continue;
            }
            breast.RigBuilder.wind = Vector3.up * (breastKickG * kickStrength * Physics.gravity.magnitude * JiggleRigBuilder.VERLET_TIME_STEP / airDrag);
            if (!kickedBuilders.Contains(breast.RigBuilder)) {
                kickedBuilders.Add(breast.RigBuilder);
            }
        }
    }
}
