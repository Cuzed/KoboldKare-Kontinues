using NetStack.Serialization;
using Photon.Pun;

// Leaker: while its dick is inside, a trickle of cum goes in, about once a second.
public class LeakerKeyword : KeywordBase {
    private const float shareOfBallsPerSecond = 0.02f;

    public override KoboldKeyword Id => KoboldKeyword.Leaker;
    public override string Name => "Leaker";
    public override string Description => "leaks cum into the partner during sex";
    public override string Color => "#BFE9FF";
    public override DickRule Dick => DickRule.Ensure;

    private float timer;

    public override void Tick(float dt) {
        if (!IsMine) {
            return;
        }
        timer += dt;
        if (timer < 1f) {
            return;
        }
        float volume = Self.ShownBallSize * shareOfBallsPerSecond * timer;
        timer = 0f;
        if (volume <= 0f || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        foreach (GenericReagentContainer container in ContainersInside()) {
            ReagentContents alloc = new ReagentContents();
            alloc.AddMix(cum.GetReagent(volume));
            BitBuffer buffer = new BitBuffer(4);
            buffer.AddReagentContents(alloc);
            container.photonView.RPC(nameof(GenericReagentContainer.AddMixRPC), RpcTarget.All, buffer,
                Self.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);
        }
    }
}
