using System.Collections.Generic;
using System.Globalization;
using Naelstrof.Easing;
using UnityEngine;

// KoboldKare Kontinues: how hard the dicks look from moment to moment (Kobold.Update). The erection itself is the
// kobold's `arousal` value; this only adds the movement on top:
// - always the original game's faint, slow wobble;
// - from half the cum bar on, the dick throbs: one slow, soft pulse at a time, then a rest, a little faster and
//   stronger the closer the kobold is to cumming (about one pulse every 4 seconds at half the bar, every 1.7 seconds
//   just before cumming);
//   A: on each pulse the dick swells a little bigger (its size, not its hardness: hardness can't go past full) and
//      back. The swell is set directly every frame (Inflatable.SetSizeDirect): the normal bouncy tween restarts
//      towards a moving target over and over, which jerks. Afterwards the size goes back to normal
//      (Kobold.RefreshKeywordDisplay);
//   B: the pulse also pushes a small bulge along the shaft, with the dick's own cum shapes (the ones the cum pulse
//      uses, at a fraction of the strength).
// Not while that dick cums: then the cum routine (DickDescriptor.CumRoutine) moves the shapes.
// Looks only, on every client from its own idea of the stimulation (not synced, so other players may see the pulse
// slightly off).
public class DickThrob {
    private const float startAt = 0.5f;            // share of the cum bar where the throbbing starts
    private const float slowPulses = 0.25f;        // pulses per second at startAt ...
    private const float fastPulses = 0.6f;         // ... and just before cumming
    private const float pulseShare = 0.6f;         // the pulse takes this share of the cycle, the rest is rest
    private const float maxSwell = 0.08f;          // A: the dick swells by up to this share of its size
    private const float maxBulge = 35f;            // B: cum shape weight (of 100) of the bulge, just before cumming

    private class DickState {
        public float phase;          // 0..1 through the current pulse cycle
        public bool shapesTouched;   // B wrote shape weights that must be cleared again
        public bool swollen;         // A changed the size, which must be put back
    }

    private readonly Dictionary<DickDescriptor.DickSet, DickState> states = new Dictionary<DickDescriptor.DickSet, DickState>();
    private readonly Dictionary<Mesh, int[]> cumShapes = new Dictionary<Mesh, int[]>();

    public void Update(Kobold kobold, float erection, float dt) {
        List<DickDescriptor.DickSet> dicks = kobold.activeDicks;
        float wobble = 0.05f * Mathf.Clamp01(Mathf.Sin(Time.time * 2f));
        float t = Mathf.Clamp01((kobold.StimulationShare - startAt) / (1f - startAt));   // 0 at startAt, 1 just before cumming
        bool putSizeBack = false;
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

            dick.bonerInflater.SetSize(erection * (0.95f + wobble), dick.descriptor);

            if (throbbing && erection > 0.05f) {
                state.phase = Mathf.Repeat(state.phase + Mathf.Lerp(slowPulses, fastPulses, t) * dt, 1f);
                float pulse = Pulse(state.phase) * t * erection;
                dick.dickSizeInflater.SetSizeDirect(Kobold.DickInflaterSize(kobold.ShownDickSize) * (1f + maxSwell * pulse));
                state.swollen = true;
                SetBulge(dick, state, state.phase / pulseShare, maxBulge * t * erection);
            } else {
                if (state.swollen) {
                    state.swollen = false;
                    putSizeBack = true;
                }
                if (state.shapesTouched && !cumming) {
                    SetBulge(dick, state, -1f, 0f);
                    state.shapesTouched = false;
                }
            }
        }
        if (putSizeBack) {
            kobold.RefreshKeywordDisplay(true, false);
        }
    }

    // One soft pulse at the start of the cycle (smooth at both ends), then rest. 0..1.
    private static float Pulse(float phase) {
        float x = phase / pulseShare;
        if (x > 1f) {
            return 0f;
        }
        float s = Mathf.Sin(x * Mathf.PI);
        return s * s;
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
