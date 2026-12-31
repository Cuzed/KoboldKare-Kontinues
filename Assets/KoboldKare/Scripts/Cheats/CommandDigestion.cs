using System;
using System.Globalization;
using System.Text;

// KoboldKare Kontinues: /digestion shows how fast the belly digests; /digestion {fixed per minute} [half-life factor]
// changes it. Remembered between sessions. Not a cheat.
[Serializable]
public class CommandDigestion : Command {
    public override string GetArg0() => "/digestion";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 3) {
            throw new CheatsProcessor.CommandException("Usage: /digestion [fixed units per minute] [half-life factor]");
        }
        if (args.Length >= 2) {
            ReagentContents.DigestionFixedPerMinute = Parse(args[1]);
        }
        if (args.Length == 3) {
            ReagentContents.DigestionHalfLifeFactor = Parse(args[2]);
        }
        float fixedPerMinute = ReagentContents.DigestionFixedPerMinute;
        float factor = ReagentContents.DigestionHalfLifeFactor;
        output.AppendLine($"Digestion: {Format(fixedPerMinute)} units per minute fixed (default {ReagentContents.defaultDigestionFixedPerMinute}) " +
                          $"plus the half-life stretched {Format(factor)}x (default {ReagentContents.defaultDigestionHalfLifeFactor}).");
        output.AppendLine("Values are for an ingredient with a 60 s half-life; faster ingredients digest faster, slower ones slower.");
        foreach (float amount in new[] { 5f, 20f, 100f }) {
            output.AppendLine($"  {amount:0} units are digested after about {TimeToDigest(amount, fixedPerMinute, factor):0} s.");
        }
    }

    // Same formula as ReagentContents.Metabolize for a 60 s half-life, solved for the time until nothing is left.
    private static float TimeToDigest(float amount, float fixedPerMinute, float factor) {
        float k = (float)Math.Log(2) / (60f * factor);
        float c = fixedPerMinute / 60f;
        if (c <= 0f) {
            return float.PositiveInfinity;
        }
        return (float)Math.Log((amount + c / k) / (c / k)) / k;
    }

    private static float Parse(string text) {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || value < 0f) {
            throw new CheatsProcessor.CommandException($"Invalid number: {text} (use e.g. 5 or 2)");
        }
        return value;
    }

    private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
