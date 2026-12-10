using System;
using System.Globalization;
using System.Text;

// KoboldKare Kontinues: /metabolism shows how fast the metabolism frees up (and with it how fast fruit boosts fade),
// /metabolism {units per minute} changes it. The value is remembered between sessions. Not a cheat.
[Serializable]
public class CommandMetabolism : Command {
    public override string GetArg0() => "/metabolism";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 2) {
            throw new CheatsProcessor.CommandException("Usage: /metabolism [units per minute]");
        }
        if (args.Length == 2) {
            if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float rate) || rate < 0f) {
                throw new CheatsProcessor.CommandException($"Invalid rate: {args[1]} (use a number like 2 or 0.5)");
            }
            TemporaryBodyEffects.DecayPerMinute = rate;
        }

        float perMinute = TemporaryBodyEffects.DecayPerMinute;
        output.AppendLine($"Metabolism frees {perMinute.ToString("0.##", CultureInfo.InvariantCulture)} units per minute (default {TemporaryBodyEffects.defaultDecayPerMinute}).");
        if (perMinute > 0f) {
            output.AppendLine($"A full metabolism of 20 is free again after {20f / perMinute:0.#} minutes.");
        } else {
            output.AppendLine("Boosts don't fade at all at 0.");
        }
        if (k != null) {
            float temporary = TemporaryBodyEffects.TemporaryVolume(k.metabolizedContents);
            float total = k.metabolizedContents.volume;
            var g = k.GetGenes();
            output.AppendLine($"You: metabolism {total:0.0}/{k.metabolizedContents.GetMaxVolume():0.0} ({temporary:0.0} temporary, {total - temporary:0.0} permanent breeding juices).");
            if (g != null && g.juiceMarks != 0) {
                output.AppendLine($"Your breeding juices: {g.MarksText()}");
            }
            if (g != null && g.HasBoosts()) {
                output.AppendLine($"Your boosts: breast {g.breastBoost:+0.0;-0.0;0}, dick size {g.dickBoost:+0.0;-0.0;0}, dick shape {g.thicknessBoost * GeneInspectorOverlay.ThicknessDisplayScale:+0.0;-0.0;0}, balls {g.ballBoost:+0.0;-0.0;0}, size {g.sizeBoost:+0.0;-0.0;0}");
            }
        }
    }
}
