using System;
using System.Globalization;
using System.Text;

// KoboldKare Kontinues: /yogurt shows how much a kobold can raise its metabolism with yogurt over its life,
// /yogurt {amount} changes it. The value is remembered between sessions. Not a cheat.
[Serializable]
public class CommandYogurt : Command {
    public override string GetArg0() => "/yogurt";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 2) {
            throw new CheatsProcessor.CommandException("Usage: /yogurt [max metabolism gain per kobold]");
        }
        if (args.Length == 2) {
            if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float max) || max < 0f) {
                throw new CheatsProcessor.CommandException($"Invalid amount: {args[1]} (use a number like 40 or 60)");
            }
            YogurtConsumption.MaxPerKobold = max;
        }

        output.AppendLine($"Yogurt raises a kobold's metabolism by up to {YogurtConsumption.MaxPerKobold.ToString("0.#", CultureInfo.InvariantCulture)} over its life (vanilla 20, default {YogurtConsumption.defaultMaxPerKobold}).");
        if (k != null && k.GetGenes() != null) {
            output.AppendLine($"You: metabolism {k.GetGenes().metabolizeCapacitySize:0.0}.");
        }
    }
}
