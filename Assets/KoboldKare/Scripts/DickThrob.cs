using System.Collections.Generic;
using System.Globalization;
using Naelstrof.Easing;
using UnityEngine;

// KoboldKare Kontinues: how hard the dicks look from moment to moment (Kobold.Update). The erection itself is the
// kobold's `arousal` value; this only adds the movement on top:
// - always the original game's faint, slow wobble;
// - from half the cum bar on, the dick throbs like a heartbeat (a double beat "ba-bump, pause"), faster and stronger
//   the closer the kobold is to cumming: about 0.7 beats per second at half the bar, 2 just before cumming;
//   A: the hardness dips between beats and is back to full on each beat;
//   B: each beat also pushes a small bulge along the shaft, with the dick's own cum shapes (the ones the cum pulse
//      uses, at a fraction of the strength).
// Not while that dick cums: then the cum routine (DickDescriptor.CumRoutine) moves the shapes.
// Looks only, on every client from its own idea of the stimulation (not synced, so other players may see the beat
// slightly off).
public class DickThrob {
    private const float startAt = 0.5f;            // share of the cum bar where the throbbing starts
    private const float slowBeats = 0.7f;          // beats per second at startAt ...
    private const float fastBeats = 2f;            // ... and just before cumming
    private const float maxDip = 0.15f;            // A: hardness dips by up to this share between beats
    private const float maxBulge = 35f;            // B: cum shape weight (of 100) of the bulge, just before cumming
    private const float bulgeShareOfBeat = 0.5f;   // B: the bulge travels the shaft in this share of a beat

    private class DickState {
        public float phase;          // 0..1 through the current beat
        public bool shapesTouched;   // B wrote shape weights that must be cleared again
    }

    private readonly Dictionary<DickDescriptor.DickSet, DickState> states = new Dictionary<DickDescriptor.DickSet, DickState>();
    private readonly Dictionary<Mesh, int[]> cumShapes = new Dictionary<Mesh, int[]>();

    public void Update(List<DickDescriptor.DickSet> dicks, float erection, float cumBarShare, float dt) {
        float wobble = 0.05f * Mathf.Clamp01(Mathf.Sin(Time.time * 2f));
        float t = Mathf.Clamp01((cumBarShare - startAt) / (1f - startAt));   // 0 at startAt, 1 just before cumming
        if (states.Count > dicks.Count) {   // a dick was taken off
            var gone = new List<DickDescriptor.DickSet>();
            foreach (var known in states.Keys) {
                if (!dicks.Contains(known)) {
                    gone.Add(known);
                }
            }
            gone.ForEach(d => states.Remove(d));
        }
        foreach (var dick in dicks) {
            if (!states.TryGetValue(dick, out DickState state)) {
                state = new DickState();
                states[dick] = state;
            }
            bool cumming = dick.cumPulsesLeft > 0 || dick.cumQueued > 0;
            bool throbbing = t > 0f && !cumming;

            float size = erection * (0.95f + wobble);
            if (throbbing) {
                state.phase = Mathf.Repeat(state.phase + Mathf.Lerp(slowBeats, fastBeats, t) * dt, 1f);
                size *= 1f - maxDip * t * (1f - Beat(state.phase));
            }
            dick.bonerInflater.SetSize(size, dick.descriptor);

            if (throbbing && erection > 0.05f) {
                SetBulge(dick, state, state.phase / bulgeShareOfBeat, maxBulge * t * erection);
            } else if (state.shapesTouched && !cumming) {
                SetBulge(dick, state, -1f, 0f);
                state.shapesTouched = false;
            }
        }
    }

    // A double beat: a strong pulse, a weaker one right after it, then rest. 0..1.
    private static float Beat(float phase) {
        return Mathf.Max(Pulse(phase, 0f, 0.14f), 0.6f * Pulse(phase, 0.2f, 0.14f));
    }

    private static float Pulse(float phase, float start, float length) {
        float x = (phase - start) / length;
        return x < 0f || x > 1f ? 0f : Mathf.Sin(x * Mathf.PI);
    }

    // The bulge at `along` (0 = base, 1 = tip; outside 0..1 = gone), like DickDescriptor.CumRoutine does it.
    private void SetBulge(DickDescriptor.DickSet dick, DickState state, float along, float weight) {
        foreach (var target in dick.dick.GetTargetRenderers()) {
            if (!(target.renderer is SkinnedMeshRenderer renderer) || renderer.sharedMesh == null) {
                continue;
            }
            int[] shapes = CumShapes(renderer.sharedMesh);
            float step = 1f / (shapes.Length + 1);
            for (int j = 0; j < shapes.Length; j++) {
                float bump = along < 0f || along > 1f ? 0f
                    : Mathf.Clamp01(Easing.Cubic.InOut(1f - Mathf.Abs(along - step * (j + 1)) * 4f));
                renderer.SetBlendShapeWeight(shapes[j], bump * weight);
            }
        }
        state.shapesTouched = true;
    }

    // The mesh's cum shapes ("cum..."), in name order (base to tip), looked up once per mesh.
    private int[] CumShapes(Mesh mesh) {
        if (cumShapes.TryGetValue(mesh, out int[] shapes)) {
            return shapes;
        }
        var names = new List<string>();
        for (int i = 0; i < mesh.blendShapeCount; i++) {
            string name = mesh.GetBlendShapeName(i);
            if (name.ToLower(CultureInfo.InvariantCulture).StartsWith("cum")) {
                names.Add(name);
            }
        }
        names.Sort();
        shapes = names.ConvertAll(mesh.GetBlendShapeIndex).ToArray();
        cumShapes[mesh] = shapes;
        return shapes;
    }
}
