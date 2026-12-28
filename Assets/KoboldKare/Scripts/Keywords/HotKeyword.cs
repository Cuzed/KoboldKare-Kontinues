// Hot: kobolds nearby slowly get aroused.
public class HotKeyword : KeywordBase {
    private const float radius = 3f;
    private const float stimulationPerSecond = 0.2f;

    public override KoboldKeyword Id => KoboldKeyword.Hot;
    public override string Name => "Hot";
    public override string Description => "arouses kobolds nearby";
    public override string Color => "#FF6F3C";

    public override void Tick(float dt) {
        // Runs on every client; each kobold is only stimulated by its own owner.
        foreach (Kobold other in KoboldKeywordEffects.AllKobolds) {
            if (other != null && other != Self && other.photonView.IsMine &&
                (other.transform.position - Self.transform.position).sqrMagnitude < radius * radius) {
                other.AddStimulation(stimulationPerSecond * dt);
            }
        }
    }
}
