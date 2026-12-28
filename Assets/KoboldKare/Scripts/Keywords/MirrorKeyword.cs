// Mirror: during sex it shows its partner's dick and breast size (looks only; its genes stay).
public class MirrorKeyword : KeywordBase {
    public override KoboldKeyword Id => KoboldKeyword.Mirror;
    public override string Name => "Mirror";
    public override string Description => "takes on the partner's dick and breast size during sex";
    public override string Color => "#C0C8D8";

    private Kobold partner;
    private float scanTimer;

    public override void Tick(float dt) {
        scanTimer -= dt;
        if (scanTimer <= 0f) {
            scanTimer = 0.5f;
            var partners = Partners();
            partner = partners.Count > 0 ? partners[0] : null;
        }
    }

    private KoboldGenes PartnerGenes => partner != null ? partner.GetGenes() : null;

    public override float DickBonus => PartnerGenes != null ? PartnerGenes.dickSize - Genes.dickSize : 0f;
    public override float BreastBonus => PartnerGenes != null ? PartnerGenes.breastSize - Genes.breastSize : 0f;
}
