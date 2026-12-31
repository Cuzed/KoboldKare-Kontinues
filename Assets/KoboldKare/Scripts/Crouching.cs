using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

// KoboldKare Kontinues: kobolds nobody controls can crouch, the same crouch as the player's. They do it
//   - when told to: look at one and press F7, again to let it stand up (Kobold.crouching, synced and saved),
//   - to lay eggs without a nest (EggLaying.WantsToSquat).
// The crouch is moved like a player slowly pushing the crouch key: it starts and ends softly and always goes on from
// where the kobold is right now, so it never jumps, also when the wish changes halfway. Runs on the kobold's owner; the
// crouch itself is already synced (KoboldCharacterController). Added to every kobold in Kobold.Awake.
public class Crouching : MonoBehaviour {
    private const float smoothSeconds = 0.35f;   // higher = slower; all the way takes about four times this
    private const float downAt = 0.9f;           // this far down counts as crouched

    // Low enough to lay an egg. A kobold that can't crouch right now (lying, in an animation) or is steered by a player
    // doesn't have to.
    public bool IsReadyToLay => !CanMove || controller.crouchAmount >= downAt;

    private bool CanMove => controller.enabled && descriptor.GetPlayerControlled() == CharacterDescriptor.ControlType.AIPlayer;

    private Kobold kobold;
    private KoboldCharacterController controller;
    private CharacterDescriptor descriptor;
    private float speed;

    private void Start() {   // not Awake: CharacterDescriptor may add the controller after this
        kobold = GetComponent<Kobold>();
        controller = GetComponent<KoboldCharacterController>();
        descriptor = GetComponent<CharacterDescriptor>();
    }

    private void Update() {
        if (!kobold.photonView.IsMine) {
            return;
        }
        if (descriptor.GetPlayerControlled() == CharacterDescriptor.ControlType.LocalPlayer) {
            HandleKey();
        }
        if (!CanMove) {
            speed = 0f;
            return;
        }
        float wanted = kobold.crouching || kobold.EggLaying.WantsToSquat ? 1f : 0f;
        float now = controller.GetInputCrouched();
        if (!Mathf.Approximately(now, wanted)) {
            float next = Mathf.SmoothDamp(now, wanted, ref speed, smoothSeconds);
            controller.SetInputCrouched(Mathf.Abs(next - wanted) < 0.001f ? wanted : next);
        }
    }

    private void HandleKey() {
        if (Keyboard.current == null || !Keyboard.current.f7Key.wasPressedThisFrame) {
            return;
        }
        GeneInspectorOverlay.FindLookedAt(kobold, out Kobold looked, out _);
        if (looked == null) {
            CheatsProcessor.AppendText("Look at a kobold and press F7 to make it crouch or stand up.\n");
            return;
        }
        bool down = !looked.crouching;
        looked.photonView.RPC(nameof(Kobold.SetCrouchingRPC), RpcTarget.All, down);
        CheatsProcessor.AppendText(down ? "This kobold crouches (F7 lets it stand up).\n" : "This kobold stands up.\n");
    }
}
