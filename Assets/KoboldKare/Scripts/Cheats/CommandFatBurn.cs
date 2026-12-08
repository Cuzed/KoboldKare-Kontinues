using System;
using System.Globalization;
using System.Text;

// KoboldKare Kontinues: /fatburn shows how fat refills energy; /fatburn {energy per minute} [energy per fat] changes it.
// Values are remembered between sessions. Not a cheat.
[Serializable]
public class CommandFatBurn : Command {
    public override string GetArg0() => "/fatburn";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 3) {
            throw new CheatsProcessor.CommandException("Usage: /fatburn [energy per minute] [energy per fat]");
        }
        if (args.Length >= 2) {
            Kobold.fatBurnEnergyPerMinute = Parse(args[1]);
        }
        if (args.Length == 3) {
            Kobold.fatToEnergy = Parse(args[2]);
        }

        float rate = Kobold.fatBurnEnergyPerMinute;
        float efficiency = Kobold.fatToEnergy;
        output.AppendLine($"Fat refills {Format(rate)} energy per minute while energy isn't full (default {Kobold.defaultFatBurnEnergyPerMinute}).");
        output.AppendLine($"1 fat gives {Format(efficiency)} energy (default {Kobold.defaultFatToEnergy}), so 1 energy costs {1f / efficiency:0.##} fat.");
        if (k != null && k.GetGenes() != null) {
            float fat = k.GetGenes().fatSize;
            output.AppendLine($"You: fat {fat:0.0} = {fat * efficiency:0.0} energy in reserve, energy {k.GetEnergy():0.0}/{k.GetMaxEnergy():0.0}.");
        }
    }

    private static float Parse(string text) {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || value < 0f) {
            throw new CheatsProcessor.CommandException($"Invalid number: {text} (use e.g. 2 or 0.8)");
        }
        return value;
    }

    private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
