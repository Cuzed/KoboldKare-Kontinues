using System;
using System.Text;

// KoboldKare Kontinues: /geneview toggles the gene overlay (same as F3).
[Serializable]
public class CommandGeneView : Command {
    public override string GetArg0() => "/geneview";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        // Not a cheat, it only shows information.
        bool visible = GeneInspectorOverlay.Toggle();
        output.AppendLine(visible ? "Gene view on. Look at a kobold." : "Gene view off.");
    }
}
