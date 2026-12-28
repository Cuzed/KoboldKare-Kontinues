using UnityEngine;

// Chameleon: the shown colour slides towards the last partner's (looks only; the colour gene stays).
public class ChameleonKeyword : KeywordBase {
    private const float secondsToChange = 300f;   // time to take on a partner's colour fully

    public override KoboldKeyword Id => KoboldKeyword.Chameleon;
    public override string Name => "Chameleon";
    public override string Description => "takes on the last partner's colour";
    public override string Color => "#7CFC9A";
    public override bool NewColor => true;

    private Kobold lastPartner;
    private float scanTimer;
    private float hue, brightness, saturation;

    public override void Tick(float dt) {
        KoboldGenes genes = Genes;
        // No partner yet (or again after loading): the own colour.
        if (lastPartner == null) {
            hue = genes.hue;
            brightness = genes.brightness;
            saturation = genes.saturation;
        }
        scanTimer -= dt;
        if (scanTimer <= 0f) {
            scanTimer = 0.5f;
            var partners = Partners();
            if (partners.Count > 0) {
                lastPartner = partners[0];
            }
        }
        KoboldGenes target = lastPartner != null ? lastPartner.GetGenes() : null;
        if (target == null) {
            return;
        }
        // The whole range (256) in secondsToChange; hue the short way round.
        float step = 256f / secondsToChange * dt;
        float hueDelta = Mathf.DeltaAngle(hue / 256f * 360f, target.hue / 256f * 360f) / 360f * 256f;
        hue = Mathf.Repeat(hue + Mathf.Clamp(hueDelta, -step, step), 256f);
        brightness = Mathf.MoveTowards(brightness, target.brightness, step);
        saturation = Mathf.MoveTowards(saturation, target.saturation, step);
    }

    public override bool TryGetShownColor(out byte shownHue, out byte shownBrightness, out byte shownSaturation) {
        shownHue = (byte)Mathf.RoundToInt(Mathf.Repeat(hue, 256f));
        shownBrightness = (byte)Mathf.RoundToInt(brightness);
        shownSaturation = (byte)Mathf.RoundToInt(saturation);
        return lastPartner != null;
    }
}
