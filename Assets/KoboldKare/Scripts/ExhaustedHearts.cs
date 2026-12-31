using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

// KoboldKare Kontinues: little hearts rising around the head of a kobold that lies exhausted (Exhaustion): several right after it
// collapsed, then only one now and then. Uses the original game's (otherwise unused) HeartPoof effect, set up here to
// run on instead of puffing once. Looks only, on every client; nothing to collect. Added to every kobold in Kobold.Awake.
public class ExhaustedHearts : MonoBehaviour {
    private const string prefabAddress = "Assets/KoboldKare/Prefabs/HeartPoof.prefab";
    private const float firstPerSecond = 3f;      // hearts per second right after collapsing,
    private const float laterPerSecond = 0.25f;   // and later on (one every 4 seconds),
    private const float calmAfterSeconds = 8f;    // getting there over this long
    private const float smallest = 0.08f, biggest = 0.16f;     // metres
    private const float shortest = 1.5f, longest = 2.5f;       // seconds a heart lasts
    private const float around = 0.28f;           // radius of the ring around the head they start from, at normal size
    private const float rise = -0.06f;            // gravity: negative floats up

    private static AsyncOperationHandle<GameObject> prefab;   // loaded once for all kobolds

    private Kobold kobold;
    private ParticleSystem hearts;   // made the first time it is needed
    private Transform head, leftEye, rightEye;
    private bool showing;
    private float seconds;           // since it collapsed

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void LateUpdate() {
        if (!kobold.Exhaustion.IsDown) {
            if (showing) {
                showing = false;
                if (hearts != null) {
                    hearts.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // the last ones still rise
                }
            }
            return;
        }
        if (hearts == null && !TryCreate()) {
            return;
        }
        if (!showing) {
            showing = true;
            seconds = 0f;
            hearts.Play();
        }
        seconds += Time.deltaTime;
        hearts.transform.position = HeadCentre();
        var shape = hearts.shape;
        shape.radius = around * kobold.sizeInflater.GetSize();
        var emission = hearts.emission;
        emission.rateOverTime = Mathf.Lerp(firstPerSecond, laterPerSecond, seconds / calmAfterSeconds);
    }

    // The head bone sits at the neck, so halfway from there to the eyes. The hips if a body has no head bone.
    private Vector3 HeadCentre() {
        if (head == null) {
            return kobold.hip.position;
        }
        return leftEye != null && rightEye != null
            ? Vector3.Lerp(head.position, (leftEye.position + rightEye.position) * 0.5f, 0.5f) : head.position;
    }

    // False while the effect is still loading.
    private bool TryCreate() {
        if (!prefab.IsValid()) {
            prefab = Addressables.LoadAssetAsync<GameObject>(prefabAddress);
        }
        if (!prefab.IsDone || prefab.Status != AsyncOperationStatus.Succeeded) {
            return false;
        }
        Animator animator = GetComponent<CharacterDescriptor>().GetDisplayAnimator();
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        leftEye = animator.GetBoneTransform(HumanBodyBones.LeftEye);
        rightEye = animator.GetBoneTransform(HumanBodyBones.RightEye);
        hearts = Instantiate(prefab.Result, HeadCentre(), Quaternion.identity).GetComponent<ParticleSystem>();
        var main = hearts.main;
        main.stopAction = ParticleSystemStopAction.None;   // the original removes itself after its one puff
        hearts.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize = new ParticleSystem.MinMaxCurve(smallest, biggest);
        main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
        main.startSpeed = 0.1f;
        main.gravityModifier = rise;
        var emission = hearts.emission;
        emission.burstCount = 0;
        var shape = hearts.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f);   // lying flat
        shape.radiusThickness = 0.3f;                // only the outer part, not in the face
        return true;
    }

    private void OnDestroy() {
        if (hearts != null) {
            Destroy(hearts.gameObject);
        }
    }
}
