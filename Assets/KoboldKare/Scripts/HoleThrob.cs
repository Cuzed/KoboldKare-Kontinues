using System.Collections.Generic;
using PenetrationTech;
using UnityEngine;

// KoboldKare Kontinues: the counterpart to DickThrob for the holes: the vagina (females and futas) and the anus (every
// kobold) contract together, in the same rhythm. Added to every kobold in Kobold.Awake.
// - From half the cum bar on, they contract: quickly clench (pulled inwards, the Push shapes), hold a moment, slowly
//   let go with a slight push outwards (the Pull shapes), rest, and again. It builds up like the dick throb: to the
//   middle (3/4 of the bar) stronger and slower, from there to cumming faster and a bit shallower.
// - They also open up (the Expand shapes), the anus less than the vagina, more the more aroused, never quite steady, a
//   little less while clenching and only half as much with a dick inside. Fades in and out instead of jumping.
// - With a vagina, the lower belly tenses (VagDepthBulge, a shape the game does not use otherwise): a little all the
//   time, more with every contraction, and from 3/4 of the cum bar on (and while cumming) with a slight tremble while
//   clenched. Not while anything (dick, toy, egg) is inside any of the kobold's holes.
// - Every contraction gives every kobold whose dick is inside the vagina or anus some stimulation: it gets squeezed.
// - When the kobold cums: a few strong contractions in a row instead, opening up more between them, squeezing harder.
//   Each pushes a share of the cum the vagina holds back (BellyFlow.SqueezeOut) out in a burst, beside the dick if one
//   is inside.
// - Also without being aroused: while exhausted and while held cum comes out (Kobold.ThrobShare). With a vagina, a
//   contraction then pushes out a burst of it (BellyFlow.OnThrob; without one, DickThrob does that).
// The hole shapes only ever go on top of what the penetration listeners (PushPullExpandBlendshapeListener) set: Push
// and Pull they write anew every Update, Expand whenever something is in or near the hole, in the penetrator's
// LateUpdate. This runs after all of that (DefaultExecutionOrder), so it never fights a dick, egg or toy.
// A weight still at what was written here last frame was not set anew by anyone and counts as 0, so nothing builds
// up on meshes without the listener. On every client from its own idea of the stimulation, like the dick throb.
// Looks, except the squeeze stimulation and the bursts (which run on every client, like the rest of BellyFlow).
[DefaultExecutionOrder(1000)]
public class HoleThrob : MonoBehaviour {
    private const float startAt = 0.5f;            // share of the cum bar where the contractions start
    private const float peakAt = 0.5f;             // share of the way (startAt to cumming) where they are strongest
    private const float startCycles = 0.33f;       // contractions per second at startAt,
    private const float peakCycles = 0.5f;         // at the strongest,
    private const float endCycles = 1.2f;          // and just before cumming
    private const float startStrength = 0.4f;      // how strong (1 = full shapes, squeeze): at startAt,
    private const float peakStrength = 1f;         // at the strongest,
    private const float endStrength = 0.6f;        // and just before cumming
    private const float clenchUntil = 0.12f;       // share of the cycle spent quickly clenching,
    private const float holdUntil = 0.25f;         // holding,
    private const float releaseUntil = 0.7f;       // slowly letting go (with the push outwards), then resting

    private const float maxClench = 60f;           // Push weight (of 100) at full strength
    private const float maxRelease = 25f;          // Pull weight (of 100) at full strength, when letting go
    private const float maxOpenVagina = 40f;       // Expand weight added (of 100) when fully open: vagina
    private const float maxOpenAnus = 20f;         // and anus;
    private const float startOpen = 0.3f;          //   share of it at startAt,
    private const float peakOpen = 0.8f;           //   at the strongest contractions,
    private const float endOpen = 1f;              //   just before cumming,
    private const float orgasmOpen = 1.3f;         //   and while cumming
    private const float openFlicker = 0.7f;        // how fast the opening wavers,
    private const float openWaver = 0.4f;          // and by how much (share of it)
    private const float clenchCloses = 0.6f;       // share of the opening gone at full clench
    private const float openPlugged = 0.5f;        // share of the opening with a dick inside
    private const float openFadeSeconds = 1.5f;    // the opening takes this long to come and go
    private const float baseTension = 10f;         // VagDepthBulge weight (of 100) of the lower belly while fully open,
    private const float maxTension = 30f;          // added at full clench,
    private const float tremble = 4f;              // trembling by this much while clenched,
    private const float trembleHz = 9f;            // this fast,
    private const float trembleFrom = 0.75f;       // from this share of the cum bar on (fading in over the next 5 %)
    private const float tensionFadeSeconds = 0.5f; // the belly lets go this quickly when something gets inside
    private const float squeezeStimulation = 0.25f; // stimulation per contraction for a dick inside, at full strength

    private const int orgasmContractions = 5;      // when cumming: this many contractions,
    private const float orgasmCycles = 1.5f;       // this many per second,
    private const float orgasmStartStrength = 1.4f; // from this strong
    private const float orgasmEndStrength = 0.7f;  // to this strong;
    private const float orgasmSqueeze = 2f;        // the squeeze on a dick this much stronger than normally;
    private const float squeezeOutPlugged = 0.15f; // each pushes this share of the held cum out with a dick inside,
    private const float squeezeOutOpen = 0.3f;     // and this share without

    // Which shape is which: first the three of the vagina, then the three of the anus, then the belly.
    private const int push = 0, pull = 1, expand = 2;
    private const int vaginaShapes = 0, anusShapes = 3, tension = 6;
    private static readonly string[] shapeNames =
        { "VagPush", "VagPull", "VagExpand", "ButtPush", "ButtTug", "ButtExpand", "VagDepthBulge" };

    private Kobold kobold;
    private float phase;              // 0..1 through the current contraction
    private bool contracting;         // contracting (or cumming) right now
    private int orgasmLeft;           // contractions of the current orgasm still to come, the current one included
    private float strength;           // of the current contraction
    private float openLevel;          // how open (share of the maxOpen values), fading towards what the arousal asks for
    private float tensionLevel = 1f;  // 0 while something is inside the kobold, fading
    private int filledFrame = -1;     // the last frame something was inside one of the holes
    private float flickerSeed;
    private readonly Dictionary<Mesh, int[]> shapeIds = new Dictionary<Mesh, int[]>();
    private readonly Dictionary<SkinnedMeshRenderer, float[]> written = new Dictionary<SkinnedMeshRenderer, float[]>();
    private readonly float[] weights = new float[shapeNames.Length];
    private readonly List<Kobold> squeezed = new List<Kobold>();

    private void Awake() {
        kobold = GetComponent<Kobold>();
        flickerSeed = Random.value * 100f;
        foreach (Kobold.PenetrableSet set in kobold.penetratables) {
            if (set.penetratable != null) {
                set.penetratable.penetrationNotify += OnPenetration;
            }
        }
    }

    private void OnDestroy() {
        foreach (Kobold.PenetrableSet set in kobold.penetratables) {
            if (set.penetratable != null) {
                set.penetratable.penetrationNotify -= OnPenetration;
            }
        }
    }

    // Every frame for everything in or near a hole (dicks, toys, eggs), before the LateUpdate here.
    private void OnPenetration(Penetrable hole, Penetrator penetrator, float distanceToRoot, Penetrable.SetClipDistanceAction clip) {
        if (penetrator.TryGetPenetrable(out Penetrable inside) && inside == hole && distanceToRoot < penetrator.GetWorldLength()) {
            filledFrame = Time.frameCount;
        }
    }

    // Kobold.Cum, on every client.
    public void OnOrgasm() {
        orgasmLeft = orgasmContractions;
        StartContraction(orgasmStartStrength);
    }

    private void LateUpdate() {
        using var _ = PerfLog.Measure(PerfLog.Section.Throb);
        float dt = Time.deltaTime;
        float openTarget = 0f;
        if (orgasmLeft > 0) {
            openTarget = orgasmOpen;
            phase += orgasmCycles * dt;
            if (phase >= 1f) {
                orgasmLeft--;
                if (orgasmLeft > 0) {
                    float done = (orgasmContractions - orgasmLeft) / (float)(orgasmContractions - 1);
                    StartContraction(Mathf.Lerp(orgasmStartStrength, orgasmEndStrength, done));
                } else {
                    contracting = false;
                }
            }
        } else {
            float t = Mathf.Clamp01((kobold.ThrobShare - startAt) / (1f - startAt));   // 0 at startAt, 1 just before cumming
            if (t > 0f) {
                openTarget = Stage(t, startOpen, peakOpen, endOpen);
                float cycleStrength = Stage(t, startStrength, peakStrength, endStrength);
                if (!contracting) {
                    StartContraction(cycleStrength);
                } else {
                    phase += Stage(t, startCycles, peakCycles, endCycles) * dt;
                    if (phase >= 1f) {
                        StartContraction(cycleStrength);
                    }
                }
                strength = cycleStrength;
            } else if (contracting) {   // not aroused enough any more: the last contraction still finishes
                phase += peakCycles * dt;
                contracting = phase < 1f;
            }
        }
        bool filled = filledFrame == Time.frameCount;
        tensionLevel = Mathf.MoveTowards(tensionLevel, filled ? 0f : 1f, dt / tensionFadeSeconds);
        openLevel = Mathf.MoveTowards(openLevel, openTarget, dt / openFadeSeconds);
        if (!contracting && openLevel <= 0f) {
            Stop();
            return;
        }

        float clench = contracting ? Clench(phase) * strength : 0f;
        float release = contracting ? Release(phase) * strength : 0f;
        float waver = 1f - openWaver * Mathf.PerlinNoise(Time.time * openFlicker, flickerSeed);
        float open = openLevel * waver * Mathf.Clamp01(1f - clench * clenchCloses);
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        SetHole(vaginaShapes, vagina, clench, release, open * maxOpenVagina);
        SetHole(anusShapes, BellyStream.Find(kobold, BellyStream.Hole.Anus), clench, release, open * maxOpenAnus);
        float trembleShare = orgasmLeft > 0 ? 1f : Mathf.InverseLerp(trembleFrom, trembleFrom + 0.05f, kobold.ThrobShare);
        float trembling = Mathf.Sin(Time.time * trembleHz * 2f * Mathf.PI) * tremble * Mathf.Clamp01(clench) * trembleShare;
        weights[tension] = vagina == null ? 0f
            : Mathf.Max(Mathf.Min(openLevel, 1f) * baseTension + clench * maxTension + trembling, 0f) * tensionLevel;
        SetShapes();
    }

    // The weights of one hole's three shapes (nothing if the kobold has no such hole).
    private void SetHole(int first, Kobold.PenetrableSet hole, float clench, float release, float open) {
        bool has = hole != null;
        weights[first + push] = has ? clench * maxClench : 0f;
        weights[first + pull] = has ? release * maxRelease : 0f;
        weights[first + expand] = !has ? 0f : KoboldContacts.IsPlugged(hole.penetratable) ? open * openPlugged : open;
    }

    // Nothing going on any more: once more with nothing, so meshes without the listener drop what was set here.
    private void Stop() {
        if (written.Count == 0) {
            return;
        }
        System.Array.Clear(weights, 0, weights.Length);
        SetShapes();
        written.Clear();
    }

    private void StartContraction(float newStrength) {
        contracting = true;
        phase = 0f;
        strength = newStrength;
        bool orgasm = orgasmLeft > 0;
        Kobold.PenetrableSet vagina = BellyStream.Find(kobold, BellyStream.Hole.Vagina);
        // Squeeze every dick inside (collected first: the stimulation may make one cum right away).
        squeezed.Clear();
        foreach (Kobold other in KoboldContacts.All) {
            if (other == null || other == kobold) {   // not its own dick: no squeezing itself
                continue;
            }
            if (KoboldContacts.IsPenetratingHips(other, kobold)) {
                squeezed.Add(other);
            }
        }
        foreach (Kobold other in squeezed) {
            other.AddStimulation(squeezeStimulation * newStrength * (orgasm ? orgasmSqueeze : 1f));
        }
        if (kobold.bellyFlow == null || vagina == null) {
            return;
        }
        if (orgasm) {
            kobold.bellyFlow.SqueezeOut(KoboldContacts.IsPlugged(vagina.penetratable) ? squeezeOutPlugged : squeezeOutOpen);
        } else {
            kobold.bellyFlow.OnThrob();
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

    // Push and Pull: whichever is more, this or what the listener set. Expand and the belly: on top of it (Expand may
    // go past 100, as the listeners do for big dicks).
    private void SetShapes() {
        foreach (Renderer r in kobold.BodyRenderers) {
            if (!(r is SkinnedMeshRenderer renderer) || renderer.sharedMesh == null) {
                continue;
            }
            int[] ids = ShapeIds(renderer.sharedMesh);
            if (!written.TryGetValue(renderer, out float[] last)) {
                last = new float[shapeNames.Length];
                written[renderer] = last;
            }
            for (int i = 0; i < ids.Length; i++) {
                if (ids[i] < 0) {
                    continue;
                }
                float current = renderer.GetBlendShapeWeight(ids[i]);
                float set = Mathf.Approximately(current, last[i]) ? 0f : current;   // not set anew: counts as 0
                bool onTop = i == tension || i % 3 == expand;
                set = onTop ? set + weights[i] : Mathf.Max(set, weights[i]);
                renderer.SetBlendShapeWeight(ids[i], set);
                last[i] = set;
            }
        }
    }

    private int[] ShapeIds(Mesh mesh) {
        if (!shapeIds.TryGetValue(mesh, out int[] ids)) {
            ids = System.Array.ConvertAll(shapeNames, mesh.GetBlendShapeIndex);
            shapeIds[mesh] = ids;
        }
        return ids;
    }
}
