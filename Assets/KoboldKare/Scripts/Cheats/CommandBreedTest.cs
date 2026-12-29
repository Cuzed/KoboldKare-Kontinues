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
        int newKeywords = 0;
        var sexes = new int[3];
        var keywordCounts = new int[KoboldKeywords.Count + 1];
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
                sexes[(int)child.sex]++;
                if (child.keyword != KoboldKeyword.None) {
                    keywordCounts[(int)child.keyword]++;
                    if (child.HasNewKeyword) {
                        newKeywords++;
                    }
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
        output.AppendLine($"You {a.sex}, partner {b.sex} -> children: {sexes[(int)KoboldGenes.Sex.Female]} female, " +
                          $"{sexes[(int)KoboldGenes.Sex.Male]} male, {sexes[(int)KoboldGenes.Sex.Futa]} futa");
        KoboldGenes bredA = a.WithoutBoosts();
        KoboldGenes bredB = b.WithoutBoosts();
        for (int t = 0; t < KoboldGenes.BodyTraitCount; t++) {
            var trait = (KoboldGenes.Trait)t;
            output.AppendLine($"{KoboldGenes.traitNames[t]}: you {bredA.GetBodyValue(trait):0.0}, partner {bredB.GetBodyValue(trait):0.0} -> " +
                              $"children avg {sum[t] / count:0.0} ({min[t]:0.0}..{max[t]:0.0}), mutated {mutated[t]}x");
        }
        output.AppendLine($"Mutated: color {mutated[(int)KoboldGenes.Trait.Color]}x, dick type {mutated[(int)KoboldGenes.Trait.DickType]}x, species {mutated[(int)KoboldGenes.Trait.Species]}x");

        // Keywords: what the parents have, whether they count as clones, and what the children got.
        float cloneDistance = KoboldGenes.GeneticDistance(a, b, false);
        bool clones = cloneDistance < KoboldKeywords.cloneDistance;
        output.AppendLine($"Keywords: you {KoboldKeywords.Name(a.keyword)}, partner {KoboldKeywords.Name(b.keyword)} · " +
                          $"clone difference {cloneDistance:P0} ({(clones ? "close enough, keywords are passed on" : $"too different, needs under {KoboldKeywords.cloneDistance:P0}")})");
        var got = new StringBuilder();
        for (int i = 1; i < keywordCounts.Length; i++) {
            if (keywordCounts[i] > 0) {
                got.Append(got.Length > 0 ? ", " : "").Append($"{KoboldKeywords.Name((KoboldKeyword)i)} {keywordCounts[i]}x");
            }
        }
        output.AppendLine($"Children with keywords: {(got.Length > 0 ? got.ToString() : "none")} ({newKeywords} new by mutation)");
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
