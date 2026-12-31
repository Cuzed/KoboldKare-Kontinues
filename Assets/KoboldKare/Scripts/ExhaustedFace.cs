using System.Collections.Generic;
using UnityEngine;

// KoboldKare Kontinues: the face of a kobold that lies exhausted (Exhaustion): worn out but very happy. A big smile,
// heavy eyelids that droop and lift a little, and the mouth slightly open, panting: fast at first, calmer over time.
// Lying down (ragdoll) turns the animator off, which would freeze the face as it was, so this sets the face shapes
// itself, after the animator (LateUpdate). Before the kobold gets up they go back to what they were, and the animator
// takes over again. Looks only, on every client. Shapes a body doesn't have are left out (the two species name theirs
// differently). Added to every kobold in Kobold.Awake.
public class ExhaustedFace : MonoBehaviour {
    private const float smile = 100f;             // shape weights (of 100)
    private const float lidsOpenest = 45f;        // how far the eyes are closed when they are most open,
    private const float lidsClosest = 85f;        // and when they droop most
    private const float lidsSpeed = 0.35f;        // how fast they wander between the two
    private const float mouthClosest = 10f;       // the mouth between two breaths,
    private const float mouthOpenest = 45f;       // and at the top of one
    private const float firstBreaths = 0.9f;      // breaths per second right after collapsing,
    private const float calmBreaths = 0.35f;      // and once it has calmed down
    private const float calmAfterSeconds = 20f;
    private const float fadeSeconds = 1f;         // the face comes on over this long

    private enum Part { Smile, Lids, Mouth }
    private static readonly (string name, Part part)[] shapes = {
        ("HappyLeft", Part.Smile), ("HappyRight", Part.Smile), ("Smile", Part.Smile),
        ("BlinkLeft", Part.Lids), ("BlinkRight", Part.Lids), ("Blink", Part.Lids),
        ("vrc.v_aa", Part.Mouth),
    };

    private struct FaceShape {
        public SkinnedMeshRenderer renderer;
        public int index;
        public Part part;
        public float before;   // its weight before the kobold collapsed
    }

    private Kobold kobold;
    private readonly List<FaceShape> face = new List<FaceShape>();
    private bool showing;
    private float seconds;   // since it came on
    private float breath;    // 0..1 through the current breath
    private float seed;

    private void Awake() {
        kobold = GetComponent<Kobold>();
        seed = Random.value * 100f;
    }

    private void LateUpdate() {
        if (!kobold.Exhaustion.IsDown) {
            return;
        }
        if (!showing) {
            Begin();
        }
        seconds += Time.deltaTime;
        breath = Mathf.Repeat(breath + Mathf.Lerp(firstBreaths, calmBreaths, seconds / calmAfterSeconds) * Time.deltaTime, 1f);
        float lids = Mathf.Lerp(lidsOpenest, lidsClosest, Mathf.PerlinNoise(Time.time * lidsSpeed, seed));
        float mouth = Mathf.Lerp(mouthClosest, mouthOpenest, 0.5f - 0.5f * Mathf.Cos(breath * 2f * Mathf.PI));
        float fade = Mathf.SmoothStep(0f, 1f, seconds / fadeSeconds);
        foreach (FaceShape shape in face) {
            if (shape.renderer == null) {
                continue;
            }
            float weight = shape.part == Part.Smile ? smile : shape.part == Part.Lids ? lids : mouth;
            shape.renderer.SetBlendShapeWeight(shape.index, Mathf.Lerp(shape.before, weight, fade));
        }
    }

    private void Begin() {
        showing = true;
        seconds = 0f;
        face.Clear();
        foreach (Renderer r in kobold.BodyRenderers) {
            if (!(r is SkinnedMeshRenderer renderer) || renderer.sharedMesh == null) {
                continue;
            }
            foreach (var (shapeName, part) in shapes) {
                int index = renderer.sharedMesh.GetBlendShapeIndex(shapeName);
                if (index >= 0) {
                    face.Add(new FaceShape {
                        renderer = renderer, index = index, part = part, before = renderer.GetBlendShapeWeight(index)
                    });
                }
            }
        }
    }

    // Exhaustion, right before the kobold gets up (and its animator is turned on again).
    public void End() {
        if (!showing) {
            return;
        }
        showing = false;
        foreach (FaceShape shape in face) {
            if (shape.renderer != null) {
                shape.renderer.SetBlendShapeWeight(shape.index, shape.before);
            }
        }
        face.Clear();
    }
}
