// Furnace: burns its fat into energy four times as fast as other kobolds (same loss; only while energy isn't full).
public class FurnaceKeyword : KeywordBase {
    private const float burnFactor = 4f;

    public override KoboldKeyword Id => KoboldKeyword.Furnace;
    public override string Name => "Furnace";
    public override string Description => "burns fat into energy much faster";
    public override string Color => "#FF8A3D";

    public override float FatBurnMultiplier => burnFactor;
}
