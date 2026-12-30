using System;
using System.Text;

// KoboldKare Kontinues: /geneview switches the gene overlay: default -> details -> hidden (same as F3).
[Serializable]
public class CommandGeneView : Command {
    public override string GetArg0() => "/geneview";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        // Not a cheat, it only shows information.
        switch (GeneInspectorOverlay.Toggle()) {
            case GeneInspectorOverlay.Mode.Default: output.AppendLine("Gene view on. Look at a kobold. Again for details."); break;
            case GeneInspectorOverlay.Mode.Details: output.AppendLine("Gene view with details. Again to hide it."); break;
            default: output.AppendLine("Gene view off."); break;
        }
    }
}
