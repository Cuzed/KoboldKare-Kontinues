using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// KoboldKare Kontinues: /breedtest [count] simulates children of you (laying the egg) and the kobold you look at,
// with the juices both of you are under right now, and shows what came out. Nothing is changed. Cheat.
[Serializable]
public class CommandBreedTest : Command {
    public override string GetArg0() => "/breedtest";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (!CheatsProcessor.GetCheatsEnabled()) {
            throw new CheatsProcessor.CommandException("Cheats are not enabled, use `/cheats 1` to enable cheats.");
        }
        int count = 100;
        if (args.Length > 2 || (args.Length == 2 && (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 1 || count > 10000))) {
            throw new CheatsProcessor.CommandException("Usage: /breedtest [count 1-10000] (look at the partner)");
        }

        Kobold partner = FindTarget(k);
        if (partner == null) {
            throw new CheatsProcessor.CommandException("Need to be facing the kobold you want to breed with.");
        }
        KoboldGenes a = k.GetGenes();
        KoboldGenes b = partner.GetGenes();

        int mutants = 0;
        var mutated = new int[KoboldGenes.TraitCount];
        var sum = new float[KoboldGenes.BodyTraitCount];
        var min = new float[KoboldGenes.BodyTraitCount];
        var max = new float[KoboldGenes.BodyTraitCount];
        for (int t = 0; t < KoboldGenes.BodyTraitCount; t++) {
            min[t] = float.MaxValue;
            max[t] = float.MinValue;
        }

        bool oldLog = KoboldGenes.logMixes;
        KoboldGenes.logMixes = false;
        try {
            for (int i = 0; i < count; i++) {
                KoboldGenes child = KoboldGenes.Mix(a, b);
                if (child.mutations != 0) {
                    mutants++;
                }
                for (int t = 0; t < KoboldGenes.TraitCount; t++) {
                    if (child.IsMutated((KoboldGenes.Trait)t)) {
                        mutated[t]++;
                    }
                }
                for (int t = 0; t < KoboldGenes.BodyTraitCount; t++) {
                    float value = child.GetBodyValue((KoboldGenes.Trait)t);
                    sum[t] += value;
                    min[t] = Mathf.Min(min[t], value);
                    max[t] = Mathf.Max(max[t], value);
                }
            }
        } finally {
            KoboldGenes.logMixes = oldLog;
        }

        float distance = KoboldGenes.GeneticDistance(a, b);
        output.AppendLine($"{count} children. Difference {distance:P0}, mutant chance {KoboldGenes.MutantChance(distance):P0}, got {mutants} mutant(s).");
        output.AppendLine($"Your juices: {a.MarksText()} · partner's juices: {b.MarksText()}");
        KoboldGenes bredA = a.WithoutBoosts();
        KoboldGenes bredB = b.WithoutBoosts();
        for (int t = 0; t < KoboldGenes.BodyTraitCount; t++) {
            var trait = (KoboldGenes.Trait)t;
            output.AppendLine($"{KoboldGenes.traitNames[t]}: you {bredA.GetBodyValue(trait):0.0}, partner {bredB.GetBodyValue(trait):0.0} -> " +
                              $"children avg {sum[t] / count:0.0} ({min[t]:0.0}..{max[t]:0.0}), mutated {mutated[t]}x");
        }
        output.AppendLine($"Mutated: color {mutated[(int)KoboldGenes.Trait.Color]}x, dick type {mutated[(int)KoboldGenes.Trait.DickType]}x, species {mutated[(int)KoboldGenes.Trait.Species]}x");
    }

    private static Kobold FindTarget(Kobold k) {
        Vector3 aimPosition = k.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
        Vector3 aimDir = k.GetComponentInChildren<CharacterControllerAnimator>(true).eyeDir;
        foreach (RaycastHit hit in Physics.RaycastAll(aimPosition, aimDir, 5f)) {
            Kobold b = hit.collider.GetComponentInParent<Kobold>();
            if (b != null && b != k) {
                return b;
            }
        }
        return null;
    }

    public override IEnumerable<AutocompleteResult> Autocomplete(int argumentIndex, string[] arguments, string text) {
        yield break;
    }
}
