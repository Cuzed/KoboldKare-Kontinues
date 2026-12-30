using System.Collections.Generic;
using System.Globalization;
using Naelstrof.Easing;
using UnityEngine;

// KoboldKare Kontinues: how hard the dicks look from moment to moment (Kobold.Update). The erection itself is the
// kobold's `arousal` value; this only adds the movement on top:
// - always the original game's faint, slow wobble;
// - from half the cum bar on, the dick throbs: it slowly goes a bit softer, then quickly gets fully hard again, holds
//   a moment, and again. It goes deeper and a little quicker the closer the kobold is to cumming (a cycle of about
//   3 seconds at half the bar, 2 just before cumming);
//   A: the softening and hardening is the hardness itself. While throbbing it is set directly every frame
//      (Inflatable.SetSizeDirect): the normal bouncy tween restarts towards a moving target over and over, which
//      jerks;
//   B: as it gets hard again, a small bulge runs along the shaft, with the dick's own cum shapes (the ones the cum
//      pulse uses, at a fraction of the strength).
// Not while that dick cums: then the cum routine (DickDescriptor.CumRoutine) moves the shapes.
// Looks only, on every client from its own idea of the stimulation (not synced, so other players may see it
// slightly off).
public class DickThrob {
    private const float startAt = 0.5f;            // share of the cum bar where the throbbing starts
    private const float slowCycles = 0.33f;        // cycles per second at startAt ...
    private const float fastCycles = 0.5f;         // ... and just before cumming
    private const float softenUntil = 0.72f;       // share of the cycle spent slowly going softer,
    private const float hardenUntil = 0.84f;       // then quickly hard again, then holding until the next cycle
    private const float minDip = 0.12f;            // how much softer at its softest, right from the start ...
    private const float maxDip = 0.3f;             // ... and just before cumming
    private const float maxBulge = 35f;            // B: cum shape weight (of 100) of the bulge, just before cumming

    private class DickState {
        public float phase;          // 0..1 through the current cycle
        public bool shapesTouched;   // B wrote shape weights that must be cleared again
    }

    private readonly Dictionary<DickDescriptor.DickSet, DickState> states = new Dictionary<DickDescriptor.DickSet, DickState>();
    private readonly Dictionary<Mesh, int[]> cumShapes = new Dictionary<Mesh, int[]>();

    public void Update(Kobold kobold, float erection, float dt) {
        List<DickDescriptor.DickSet> dicks = kobold.activeDicks;
        float wobble = 0.05f * Mathf.Clamp01(Mathf.Sin(Time.time * 2f));
        float t = Mathf.Clamp01((kobold.StimulationShare - startAt) / (1f - startAt));   // 0 at startAt, 1 just before cumming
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
            if (throbbing && erection > 0.05f) {
                state.phase = Mathf.Repeat(state.phase + Mathf.Lerp(slowCycles, fastCycles, t) * dt, 1f);
                size *= 1f - Mathf.Lerp(minDip, maxDip, t) * Softness(state.phase);
                dick.bonerInflater.SetSizeDirect(size);
                float hardening = (state.phase - softenUntil) / (1f - softenUntil);   // 0..1 from the end of softening
                SetBulge(dick, state, hardening, maxBulge * t * erection);
            } else {
                dick.bonerInflater.SetSize(size, dick.descriptor);
                if (state.shapesTouched && !cumming) {
                    SetBulge(dick, state, -1f, 0f);
                    state.shapesTouched = false;
                }
            }
        }
    }

    // How far softened the dick is in the cycle, 0 = fully hard, 1 = softest: slowly softer, quickly hard, hold.
    private static float Softness(float phase) {
        if (phase < softenUntil) {
            return Mathf.SmoothStep(0f, 1f, phase / softenUntil);
        }
        if (phase < hardenUntil) {
            return 1f - Mathf.SmoothStep(0f, 1f, (phase - softenUntil) / (hardenUntil - softenUntil));
        }
        return 0f;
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
