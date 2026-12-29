// Gusher: when it cums, love gushes out of its vagina in a few spurts (females and futas; fills what it hits).
public class GusherKeyword : KeywordBase {
    private const int spurts = 16;
    private const float secondsBetween = 0.5f;   // 16 spurts = about 8 seconds
    private const float lovePerSpurt = 1f;

    public override KoboldKeyword Id => KoboldKeyword.Gusher;
    public override string Name => "Gusher";
    public override string Description => "love gushes out of the vagina when cumming";
    public override string Color => "#FF6FA8";

    private int spurtsLeft;
    private float timer;

    // Runs on every client (Kobold.Cum is an RPC to all); the spurts are shown everywhere, only the owner fills.
    public override void OnOrgasm() {
        spurtsLeft = spurts;
        timer = 0f;
    }

    public override void Tick(float dt) {
        if (spurtsLeft <= 0) {
            return;
        }
        timer -= dt;
        if (timer > 0f) {
            return;
        }
        timer = secondsBetween;
        spurtsLeft--;
        Kobold.PenetrableSet vagina = BellyStream.Find(Self, BellyStream.Hole.Vagina);
        if (vagina == null) {   // males have none
            spurtsLeft = 0;
            return;
        }
        BellyStream.Spray(Self, vagina, "Love", lovePerSpurt);
    }
}
