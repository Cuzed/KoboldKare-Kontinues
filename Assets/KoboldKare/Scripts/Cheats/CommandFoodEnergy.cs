using System;
using System.Globalization;
using System.Text;

// KoboldKare Kontinues: /foodenergy shows how much energy food and drinks give compared to the original game;
// /foodenergy {multiplier} changes it. Remembered between sessions. Not a cheat.
[Serializable]
public class CommandFoodEnergy : Command {
    public override string GetArg0() => "/foodenergy";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 2) {
            throw new CheatsProcessor.CommandException("Usage: /foodenergy [multiplier]");
        }
        if (args.Length == 2) {
            if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || value < 0f) {
                throw new CheatsProcessor.CommandException($"Invalid multiplier: {args[1]} (use e.g. 2 or 1.5)");
            }
            ReagentConsumptionEvent.EnergyMultiplier = value;
        }
        float multiplier = ReagentConsumptionEvent.EnergyMultiplier;
        output.AppendLine($"Food and drinks give {multiplier.ToString("0.##", CultureInfo.InvariantCulture)}x the energy of the original game (default {ReagentConsumptionEvent.defaultEnergyMultiplier}x).");
    }
}
