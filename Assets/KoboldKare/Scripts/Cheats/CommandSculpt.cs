using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

[System.Serializable]
public class CommandSculpt : Command
{
    private static readonly string[] arg1 = new string[]
    {
        "self",
        "target",
    };

    private static readonly string[] arg2 = new string[]
    {
        "balldominance",
        "balls",
        "balltrend",
        "bellycapacity",
        "boobs",
        "breastdominance",
        "breasttrend",
        "brightness",
        "brightnesstrend",
        "colordominance",
        "dick",
        "dickdominance",
        "dickthickness",
        "dicktrend",
        "dicktypedominance",
        "energy",
        "fat",
        "fatdominance",
        "fattrend",
        "foodcapacity",
        "genes",
        "grabs",
        "height",
        "hue",
        "huetrend",
        "impregnate",
        "saturation",
        "saturationtrend",
        "sizedominance",
        "sizetrend",
        "thicknesstrend",
    };

    public override string GetArg0() => "/sculpt";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);

        static void Usage() {
            throw new CheatsProcessor.CommandException("Usage: /sculpt {self,target} {dick,balls,boobs,height,fat,foodcapacity,bellycapacity,dickthickness,energy,clothinghue,hue,brightness,saturation,impregnate,colordominance,sizedominance,fatdominance,breastdominance,dickdominance,dicktypedominance,balldominance,grabs} [set] {modifier} (set is optional)\n" +
                                                       "       /sculpt {self,target} {breasttrend,dicktrend,thicknesstrend,balltrend,sizetrend,fattrend,huetrend,brightnesstrend,saturationtrend} [set] {-1..1}\n" +
                                                       "       /sculpt {self,target} genes (shows all genes)");
        }

        if (!CheatsProcessor.GetCheatsEnabled()) {
            throw new CheatsProcessor.CommandException("Cheats are not enabled, use `/cheats 1` to enable cheats.");
        }

        bool showGenesOnly = args.Length == 3 && args[2].ToLowerInvariant() == "genes";
        if (!showGenesOnly && args.Length != 4 && args.Length != 5) {
            Usage();
        }

        var targetType = args[1];
        var part = args[2];
        bool set = false;
        var modifier = 0.0f;

        if (showGenesOnly) {
            // No modifier to parse.
        } else if (args[3].ToLowerInvariant() == "set") {
            if(args.Length != 5) {
                Usage();
            }

            set = true;

            if (float.TryParse(args[4], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out modifier) == false) {
                throw new CheatsProcessor.CommandException($"Invalid modifier: {args[4]}");
            }
        } else if(args.Length != 4) {
            Usage();
        } else {
            if (float.TryParse(args[3], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out modifier) == false) {
                throw new CheatsProcessor.CommandException($"Invalid modifier: {args[3]}");
            }
        }

        Kobold target = null;

        if (targetType == "self") {
            target = k;
        } else if (targetType == "target") {
            Vector3 aimPosition = k.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
            Vector3 aimDir = k.GetComponentInChildren<CharacterControllerAnimator>(true).eyeDir;

            foreach (RaycastHit hit in Physics.RaycastAll(aimPosition, aimDir, 5f)) {
                Kobold b = hit.collider.GetComponentInParent<Kobold>();

                if (b == null) continue;
                if (b == k) continue;

                target = b;

                break;
            }

            if(target == null) {
                throw new CheatsProcessor.CommandException("Need to be facing the kobold you want to target with.");
            }

            foreach (Player player in PhotonNetwork.PlayerList) {
                if ((Kobold)player.TagObject == target && ((Kobold)PhotonNetwork.MasterClient.TagObject != k)) {
                    throw new CheatsProcessor.CommandException("Not the owner, not allowed to modify players.");
                }
            }
        } else {
            Usage();
        }

        if (target == null) {
            throw new CheatsProcessor.CommandException("No valid target.");
        }

        var genes = target.GetGenes();

        if (showGenesOnly) {
            output.AppendLine(genes.ToString());
            return;
        }

        target.photonView.RequestOwnership();

        byte SafeModify(byte value, float modifier) {
            var outValue = (int)(value + modifier);

            if(set) {
                outValue = (int)modifier;
            }

            if (outValue < 0) {
                return 0;
            }
            else if (outValue > 255) {
                return 255;
            }

            return (byte)outValue;
        }

        float ApplyFloat(float baseValue) {
            var outValue = baseValue + modifier;

            if(set) {
                outValue = modifier;
            }

            return Mathf.Max(outValue, 0.1f);
        }

        // Trends: -1..1, added to (or with set: replacing) the current trend.
        void SetTrend(string label, Func<KoboldGenes, float> get, Action<KoboldGenes, float> apply) {
            KoboldGenes changed = genes.With();
            apply(changed, Mathf.Clamp(set ? modifier : get(genes) + modifier, -1f, 1f));
            target.SetGenes(changed);
            output.AppendLine($"{label} trend is now {get(target.GetGenes()):0.00}.");
        }

        switch(part.ToLowerInvariant()) {
            case "breasttrend": SetTrend("Breast", x => x.breastTrend, (x, v) => x.breastTrend = v); break;
            case "dicktrend": SetTrend("Dick length", x => x.dickTrend, (x, v) => x.dickTrend = v); break;
            case "thicknesstrend": SetTrend("Dick thickness", x => x.thicknessTrend, (x, v) => x.thicknessTrend = v); break;
            case "balltrend": SetTrend("Ball", x => x.ballTrend, (x, v) => x.ballTrend = v); break;
            case "sizetrend": SetTrend("Size", x => x.sizeTrend, (x, v) => x.sizeTrend = v); break;
            case "fattrend": SetTrend("Fat", x => x.fatTrend, (x, v) => x.fatTrend = v); break;
            case "huetrend": SetTrend("Hue", x => x.hueTrend, (x, v) => x.hueTrend = v); break;
            case "brightnesstrend": SetTrend("Brightness", x => x.brightnessTrend, (x, v) => x.brightnessTrend = v); break;
            case "saturationtrend": SetTrend("Saturation", x => x.saturationTrend, (x, v) => x.saturationTrend = v); break;

            case "dick":

                { var g = genes.With(dickSize: ApplyFloat(genes.dickSize)); if (set) { g.dickBoost = 0f; } target.SetGenes(g); }

                break;

            case "balls":

                { var g = genes.With(ballSize: ApplyFloat(genes.ballSize)); if (set) { g.ballBoost = 0f; } target.SetGenes(g); }

                break;

            case "boobs":

                { var g = genes.With(breastSize: ApplyFloat(genes.breastSize)); if (set) { g.breastBoost = 0f; } target.SetGenes(g); }

                break;

            case "height":

                { var g = genes.With(baseSize: ApplyFloat(genes.baseSize)); if (set) { g.sizeBoost = 0f; } target.SetGenes(g); }

                break;

            case "fat":

                target.SetGenes(genes.With(fatSize: ApplyFloat(genes.fatSize)));

                break;

            case "bellycapacity":

                target.SetGenes(genes.With(bellySize: ApplyFloat(genes.bellySize)));

                break;

            case "foodcapacity":

                target.SetGenes(genes.With(metabolizeCapacitySize: ApplyFloat(genes.metabolizeCapacitySize)));

                break;

            case "energy":

                target.SetGenes(genes.With(maxEnergy: ApplyFloat(genes.maxEnergy)));

                break;

            case "dickthickness":

                { var g = genes.With(dickThickness: ApplyFloat(genes.dickThickness)); if (set) { g.thicknessBoost = 0f; } target.SetGenes(g); }

                break;

            case "hue":

                target.SetGenes(genes.With(hue: SafeModify(genes.hue, modifier)));

                break;

            case "clothinghue":

                target.SetGenes(genes.With(clothingHue: SafeModify(genes.clothingHue, modifier)));

                break;

            case "brightness":

                target.SetGenes(genes.With(brightness: SafeModify(genes.brightness, modifier)));

                break;

            case "saturation":

                target.SetGenes(genes.With(saturation: SafeModify(genes.saturation, modifier)));

                break;

            case "colordominance":
                target.SetGenes(genes.With(colorDominance: SafeModify(genes.colorDominance, modifier)));
                output.AppendLine($"Color dominance is now {target.GetGenes().colorDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "sizedominance":
                target.SetGenes(genes.With(sizeDominance: SafeModify(genes.sizeDominance, modifier)));
                output.AppendLine($"Size dominance is now {target.GetGenes().sizeDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "fatdominance":
                target.SetGenes(genes.With(fatDominance: SafeModify(genes.fatDominance, modifier)));
                output.AppendLine($"Fat dominance is now {target.GetGenes().fatDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "breastdominance":
                target.SetGenes(genes.With(breastDominance: SafeModify(genes.breastDominance, modifier)));
                output.AppendLine($"Breast dominance is now {target.GetGenes().breastDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "dickdominance":
                target.SetGenes(genes.With(dickDominance: SafeModify(genes.dickDominance, modifier)));
                output.AppendLine($"Dick size dominance is now {target.GetGenes().dickDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "dicktypedominance":
                target.SetGenes(genes.With(dickTypeDominance: SafeModify(genes.dickTypeDominance, modifier)));
                output.AppendLine($"Dick type dominance is now {target.GetGenes().dickTypeDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "balldominance":
                target.SetGenes(genes.With(ballDominance: SafeModify(genes.ballDominance, modifier)));
                output.AppendLine($"Ball dominance is now {target.GetGenes().ballDominance} (neutral: {KoboldGenes.DefaultDominance}).");
                break;

            case "grabs":
                // How many things the kobold can carry at once; at least 1.
                target.SetGenes(genes.With(grabCount: (byte)Mathf.Max(SafeModify(genes.grabCount, modifier), 1)));
                output.AppendLine($"Grab count is now {target.GetGenes().grabCount}.");
                break;

            case "impregnate":
                {
                    ReagentContents alloc = new ReagentContents();
                    if (ReagentDatabase.TryGetAsset("Cum", out var cumReagent)) {
                        alloc.AddMix(cumReagent.GetReagent(Mathf.Abs(modifier)));
                    }

                    target.bellyContainer.AddMix(alloc, GenericReagentContainer.InjectType.Inject);
                }

                break;

            default:

                throw new CheatsProcessor.CommandException($"Invalid body part specified: {args[2]}");
        }
    }

    public override IEnumerable<AutocompleteResult> Autocomplete(int argumentIndex, string[] arguments, string text) {
        if (!CheatsProcessor.GetCheatsEnabled()) {
            yield break;
        }
        switch(argumentIndex) {
            case 1:
                foreach(var arg in arg1) {
                    if (arg.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                        yield return new(arg);
                    }
                }
                break;
            case 2:
                foreach (var arg in arg2) {
                    if (arg.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                        yield return new(arg);
                    }
                }
                break;
        }
    }
}
