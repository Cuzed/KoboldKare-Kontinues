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
        "balls",
        "bellycapacity",
        "boobs",
        "breeder",
        "brightness",
        "dick",
        "dickthickness",
        "energy",
        "fat",
        "foodcapacity",
        "genes",
        "grabs",
        "height",
        "hue",
        "impregnate",
        "keyword",
        "saturation",
        "sex",
    };

    public override string GetArg0() => "/sculpt";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);

        static void Usage() {
            throw new CheatsProcessor.CommandException("Usage: /sculpt {self,target} {dick,balls,boobs,height,fat,foodcapacity,bellycapacity,dickthickness,energy,clothinghue,hue,brightness,saturation,impregnate,grabs,breeder} [set] {modifier} (set is optional)\n" +
                                                       "       /sculpt {self,target} genes (shows all genes)\n" +
                                                       "       /sculpt {self,target} keyword {name,none} (only sets the keyword, no mutation)\n" +
                                                       "       /sculpt {self,target} sex {female,male,futa} (female removes the dick, male/futa give one if needed)");
        }

        if (!CheatsProcessor.GetCheatsEnabled()) {
            throw new CheatsProcessor.CommandException("Cheats are not enabled, use `/cheats 1` to enable cheats.");
        }

        bool showGenesOnly = args.Length == 3 && args[2].ToLowerInvariant() == "genes";
        // keyword takes a name instead of a number.
        bool keywordPart = args.Length == 4 && args[2].ToLowerInvariant() == "keyword";
        KoboldKeyword newKeyword = KoboldKeyword.None;
        if (keywordPart && !KoboldKeywords.TryParse(args[3], out newKeyword)) {
            throw new CheatsProcessor.CommandException($"Unknown keyword: {args[3]}. Known: {string.Join(", ", Enum.GetNames(typeof(KoboldKeyword)))}");
        }
        // sex takes a name too.
        bool sexPart = args.Length == 4 && args[2].ToLowerInvariant() == "sex";
        KoboldGenes.Sex newSex = KoboldGenes.Sex.Female;
        if (sexPart && !Enum.TryParse(args[3], true, out newSex)) {
            throw new CheatsProcessor.CommandException($"Unknown sex: {args[3]}. Known: female, male, futa");
        }
        if (!showGenesOnly && args.Length != 4 && args.Length != 5) {
            Usage();
        }

        var targetType = args[1];
        var part = args[2];
        bool set = false;
        var modifier = 0.0f;

        if (showGenesOnly || keywordPart || sexPart) {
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

        switch(part.ToLowerInvariant()) {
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

            case "grabs":
                // How many things the kobold can carry at once; at least 1.
                target.SetGenes(genes.With(grabCount: (byte)Mathf.Max(SafeModify(genes.grabCount, modifier), 1)));
                output.AppendLine($"Grab count is now {target.GetGenes().grabCount}.");
                break;

            case "breeder":
                // /sculpt target breeder set 1 (or 0). Without set, any modifier toggles it.
                {
                    var g = genes.With();
                    g.breeder = set ? modifier >= 0.5f : !genes.breeder;
                    target.SetGenes(g);
                    output.AppendLine(g.breeder ? "Now a breeder (many small eggs)." : "No longer a breeder (lays eggs as in the original game).");
                }
                break;

            case "keyword":
                {
                    var g = genes.With();
                    g.keyword = newKeyword;
                    target.SetGenes(g);
                    output.AppendLine(newKeyword == KoboldKeyword.None ? "No keyword any more." : $"Keyword is now {KoboldKeywords.Name(newKeyword)}.");
                }
                break;

            case "sex":
                {
                    var g = genes.With();
                    if (newSex == KoboldGenes.Sex.Female) {
                        g.dickEquip = CommandDick.unEquipID;
                    } else {
                        if (!g.HasDick) {
                            g.dickEquip = 1;   // the first dick type; change it with /dick
                        }
                        g.male = newSex == KoboldGenes.Sex.Male;
                    }
                    target.SetGenes(g);
                    output.AppendLine($"Now {g.sex}.");
                }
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
            case 3:
                if (arguments.Length > 2 && arguments[2].Equals("sex", StringComparison.OrdinalIgnoreCase)) {
                    foreach (var name in new[] { "female", "male", "futa" }) {
                        if (name.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                            yield return new(name);
                        }
                    }
                }
                if (arguments.Length > 2 && arguments[2].Equals("keyword", StringComparison.OrdinalIgnoreCase)) {
                    foreach (var name in Enum.GetNames(typeof(KoboldKeyword))) {
                        if (name.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                            yield return new(name.ToLowerInvariant());
                        }
                    }
                }
                break;
        }
    }
}
