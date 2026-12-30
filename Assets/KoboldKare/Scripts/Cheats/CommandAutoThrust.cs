using System;
using System.Text;

// KoboldKare Kontinues: /autothrust shows who thrusts on their own (AutoThrust); /autothrust me toggles it for your
// own kobold (same as F5), /autothrust others for the kobolds nobody controls. Remembered between sessions. Not a cheat.
[Serializable]
public class CommandAutoThrust : Command {
    public override string GetArg0() => "/autothrust";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (args.Length > 2) {
            throw new CheatsProcessor.CommandException("Usage: /autothrust [me|others]");
        }
        if (args.Length == 2) {
            switch (args[1].ToLowerInvariant()) {
                case "me": AutoThrust.ToggleOwn(); break;
                case "others": AutoThrust.ToggleOthers(); break;
                default: throw new CheatsProcessor.CommandException("Usage: /autothrust [me|others]");
            }
        }
        output.AppendLine($"Auto thrust for your kobold: {(AutoThrust.ForOwnKobold ? "on" : "off")} (F5 or /autothrust me).");
        output.AppendLine($"Auto thrust for other kobolds: {(AutoThrust.ForOthers ? "on" : "off")} (/autothrust others).");
    }
}
