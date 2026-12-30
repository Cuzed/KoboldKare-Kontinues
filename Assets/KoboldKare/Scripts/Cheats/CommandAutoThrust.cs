using System;
using System.Text;

// KoboldKare Kontinues: /autothrust toggles moving the hips on their own (AutoThrust) for your own kobold, same as
// F5. Other kobolds are switched one by one by looking at them and pressing F6. Remembered between sessions. Not a cheat.
[Serializable]
public class CommandAutoThrust : Command {
    public override string GetArg0() => "/autothrust";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 1) {
            throw new CheatsProcessor.CommandException("Usage: /autothrust");
        }
        bool on = AutoThrust.ToggleOwn();
        output.AppendLine($"Auto thrust for your kobold: {(on ? "on" : "off")} (same as F5).");
        output.AppendLine("Other kobolds: look at one and press F6 to switch it for that kobold (the gene view shows it).");
    }
}
