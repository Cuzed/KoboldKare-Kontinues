using System;
using System.Collections.Generic;
using NetStack.Quantization;
using NetStack.Serialization;
using Photon.Pun;
using SimpleJSON;
using UnityEngine;
using UnityEngine.Assertions;
using Random = UnityEngine.Random;

public static class KoboldGenesBitBufferExtension {
    public static void AddKoboldGenes(this BitBuffer buffer, KoboldGenes genes) {
        if (genes == null) {
            buffer.AddBool(false);
            return;
        }
        buffer.AddBool(true);
        ushort maxEnergyQ = HalfPrecision.Quantize(genes.maxEnergy);
        ushort baseSizeQ = HalfPrecision.Quantize(genes.baseSize);
        ushort fatSizeQ = HalfPrecision.Quantize(genes.fatSize);
        ushort ballSizeQ = HalfPrecision.Quantize(genes.ballSize);
        ushort dickSizeQ = HalfPrecision.Quantize(genes.dickSize);
        ushort breastSizeQ = HalfPrecision.Quantize(genes.breastSize);
        ushort bellySizeQ = HalfPrecision.Quantize(genes.bellySize);
        ushort metabolizeCapacitySizeQ = HalfPrecision.Quantize(genes.metabolizeCapacitySize);
        ushort dickThicknessQ = HalfPrecision.Quantize(genes.dickThickness);
        buffer.AddUShort(maxEnergyQ);
        buffer.AddUShort(baseSizeQ);
        buffer.AddUShort(fatSizeQ);
        buffer.AddUShort(ballSizeQ);
        buffer.AddUShort(dickSizeQ);
        buffer.AddUShort(breastSizeQ);
        buffer.AddUShort(bellySizeQ);
        buffer.AddUShort(metabolizeCapacitySizeQ);
        buffer.AddUShort(dickThicknessQ);
        buffer.AddByte(genes.hue);
        buffer.AddByte(genes.clothingHue);
        buffer.AddByte(genes.brightness);
        buffer.AddByte(genes.saturation);
        buffer.AddShort(genes.dickEquip);
        buffer.AddByte(genes.grabCount);
        buffer.AddByte(genes.species);
        buffer.AddUInt(genes.juiceMarks);
        buffer.AddULong(genes.juiceStrengths);
        buffer.AddUShort(genes.mutations);
        buffer.AddUShort(genes.mutationTiers);
        buffer.AddUShort(genes.mutationsDown);
        buffer.AddUShort(genes.mutationsUp);
        buffer.AddBool(genes.breeder);
        buffer.AddUShort(HalfPrecision.Quantize(genes.breastBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.dickBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.thicknessBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.ballBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.sizeBoost));
        buffer.AddByte((byte)genes.keyword);
        buffer.AddBool(genes.male);
    }
    public static KoboldGenes ReadKoboldGenes(this BitBuffer buffer) {
        if (!buffer.ReadBool()) {
            return null;
        }
        return new KoboldGenes {
            maxEnergy = HalfPrecision.Dequantize(buffer.ReadUShort()),
            baseSize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            fatSize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            ballSize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            dickSize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            breastSize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            bellySize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            metabolizeCapacitySize = HalfPrecision.Dequantize(buffer.ReadUShort()),
            dickThickness = HalfPrecision.Dequantize(buffer.ReadUShort()),
            hue = buffer.ReadByte(),
            clothingHue = buffer.ReadByte(),
            brightness = buffer.ReadByte(),
            saturation = buffer.ReadByte(),
            dickEquip = buffer.ReadShort(),
            grabCount = buffer.ReadByte(),
            species = buffer.ReadByte(),
            juiceMarks = buffer.ReadUInt(),
            juiceStrengths = buffer.ReadULong(),
            mutations = buffer.ReadUShort(),
            mutationTiers = buffer.ReadUShort(),
            mutationsDown = buffer.ReadUShort(),
            mutationsUp = buffer.ReadUShort(),
            breeder = buffer.ReadBool(),
            breastBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            dickBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            thicknessBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            ballBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            sizeBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            keyword = (KoboldKeyword)buffer.ReadByte(),
            male = buffer.ReadBool()
        };
    }
}

[System.Serializable]
public class KoboldGenes {
    public float maxEnergy = 5f;
    public float baseSize = 20f;
    public float fatSize;
    public float ballSize;
    public float dickSize;
    public float breastSize;
    public float bellySize = 20f;
    public float metabolizeCapacitySize = 20f;
    public float dickThickness;
    public byte hue;
    public byte clothingHue;
    public byte brightness = 128;
    public byte saturation = 128;
    public short dickEquip = CommandDick.unEquipID;
    public byte grabCount = 1;
    public byte species = 0;

    // --- Breeding (KoboldKare Kontinues) ---
    // A child is a copy of one parent (50/50) with small variations; nothing is blended, so nothing waters down.
    // Breeding juices mark single traits of the drinker for its next children (see BreedingJuiceConsumption):
    // inherit (this trait comes from me), boost or shrink (my value moved by an amount the partner decides).
    // Crossing different kobolds sometimes gives a mutant: new dick type and/or species, maybe a new colour,
    // and one or two body traits far off - the way to get new traits into a line.
    public enum Trait { Breast, Dick, Balls, Size, Stomach, Metabolism, Energy, Color, DickType, Species }
    public const int TraitCount = 10;
    public const int BodyTraitCount = 7;   // Breast..Energy are numbers, the rest can only be inherited
    public enum JuiceMark : byte { None = 0, Inherit = 1, Boost = 2, Shrink = 3 }

    // 2 bits per trait: what juice the kobold is under, and 6 bits per trait: how strong (0..1 as 0..63).
    // Worked out from the juices in the metabolism (see BreedingJuiceConsumption.UpdateMarks); not saved, the metabolism is.
    public uint juiceMarks;
    public ulong juiceStrengths;
    // 1 bit per trait: what mutated when this kobold was born. Shown in the gene view, not inherited.
    public ushort mutations;
    // 2 bits per body trait: how strong its mutation was (0 unknown/none, 1 noticeable, 2 strong, 3 extreme).
    public ushort mutationTiers;
    // 1 bit per body trait each: its mutation grew / shrank it (neither: unknown, e.g. older mutants).
    public ushort mutationsUp;
    public ushort mutationsDown;
    // Breeder: lays many small eggs (one per bit of egg mass) instead of one big egg once all cum is digested.
    // Not inherited: every kobold (random or bred) is a breeder by a 50/50 coin flip.
    public bool breeder;
    // Keyword: rare trait only a mutation gives, passed on only between clones (see KoboldKeywords).
    public KoboldKeyword keyword;
    // Bit in `mutations` (after the traits): the keyword came from this kobold's own mutation.
    private const int keywordMutationBit = 15;

    public bool HasNewKeyword => (mutations & (1 << keywordMutationBit)) != 0;

    // --- Sex (KoboldKare Kontinues) ---
    // Follows the dick: without one a kobold is female; with one it is male if `male` is set, else futa.
    // Female and futa lay eggs and have a usable vagina. A male has neither: cum in its belly makes no egg mass
    // (it is digested like a kobold's own cum) and slowly runs back out (see MaleBelly).
    // `male` is inherited with the dick (it goes wherever dickEquip goes). Default false = futa, so kobolds from
    // before this existed keep laying eggs.
    public enum Sex : byte { Female, Male, Futa }
    public bool male;
    public static float maleShareOfDicks = 0.5f;   // random kobolds with a dick, and kobolds getting a dick by mutation

    public bool HasDick => dickEquip != CommandDick.unEquipID;
    public Sex sex => !HasDick ? Sex.Female : male ? Sex.Male : Sex.Futa;

    // A kobold that gets a dick it didn't have: male or futa by chance.
    private void GiveDick(short newDick) {
        if (!HasDick) {
            male = Random.Range(0f, 1f) < maleShareOfDicks;
        }
        dickEquip = newDick;
    }

    public JuiceMark GetMark(Trait trait) {
        return (JuiceMark)((juiceMarks >> ((int)trait * 2)) & 3u);
    }

    public static uint SetMark(uint marks, Trait trait, JuiceMark mark) {
        int shift = (int)trait * 2;
        return (marks & ~(3u << shift)) | ((uint)mark << shift);
    }

    public float GetStrength(Trait trait) {
        return ((juiceStrengths >> ((int)trait * 6)) & 63ul) / 63f;
    }

    public static ulong SetStrength(ulong strengths, Trait trait, float strength) {
        int shift = (int)trait * 6;
        ulong value = (ulong)Mathf.RoundToInt(Mathf.Clamp01(strength) * 63f);
        return (strengths & ~(63ul << shift)) | (value << shift);
    }

    // 0 = unknown (older kobolds, colour, dick type, species), 1 noticeable, 2 strong, 3 extreme.
    public int GetMutationTier(Trait trait) {
        return (int)trait < BodyTraitCount ? (mutationTiers >> ((int)trait * 2)) & 3 : 0;
    }

    // +1 grew, -1 shrank, 0 unknown (older kobolds, colour, dick type, species).
    public int GetMutationDirection(Trait trait) {
        int bit = 1 << (int)trait;
        return (mutationsUp & bit) != 0 ? 1 : (mutationsDown & bit) != 0 ? -1 : 0;
    }

    public bool IsMutated(Trait trait) {
        return (mutations & (1 << (int)trait)) != 0;
    }

    // --- Breeding tuning (KoboldKare Kontinues) ---
    public static bool logMixes = true;              // [Breeding] lines in Player.log (off during /breedtest)
    public static float dickSwitchChance = 0.2f;     // normal child: with a dick born without, or without one gets the partner's
    public static float noise = 0.03f;              // normal variation of every number, as a share of the value
    public static float hueNoise = 2f;               // normal hue variation (of 256)
    public static float mutantChancePerDistance = 0.4f; // mutant chance = this x genetic distance (0 for clones) ...
    public static float maxMutantChance = 0.25f;     // ... but never more than this
    public static float boostShare = 0.25f;          // boost juice: my value + this share of the partner's value
    public static float dickTypeMutationChance = 0.7f;
    public static float speciesMutationChance = 0.5f;
    public static float colorMutationChance = 0.3f;
    public static float secondTraitChance = 0.25f;   // chance that a mutant has a second body trait mutated
    public static float minHueJump = 40f;            // a colour mutation moves the hue at least this far
    // Mutation strength tiers for body traits: chance, then change range (+0.5 = 50% bigger, or 1/1.5 smaller).
    public static float strongChance = 0.3f;
    public static float extremeChance = 0.1f;       // the rest (60 %) is noticeable
    public static float growChance = 0.65f;          // a body mutation grows the trait, otherwise it shrinks (flipped for shrink juice)
    public static float typeMutationChance = 0.5f;   // share of mutants whose dick type and/or species changes
    public static int juicedMutationWeight = 3;      // a boost/shrink juiced trait is this much likelier to be the mutated one
    public static Vector2 noticeableRange = new Vector2(0.25f, 0.5f);
    public static Vector2 strongRange = new Vector2(0.5f, 1f);
    public static Vector2 extremeRange = new Vector2(1f, 3f);

    // Per body trait: lowest value, and a typical value (used for distance, and so that small values can still grow).
    private static readonly float[] traitMin = { 0f, 1f, 1f, 5f, 5f, 5f, 1f };
    private static readonly float[] traitTypical = { 10f, 10f, 10f, 20f, 20f, 20f, 5f };
    public static readonly string[] traitNames = { "Breast", "Dick size", "Balls", "Size", "Stomach", "Metabolism", "Energy", "Color", "Dick type", "Species" };

    public float GetBodyValue(Trait trait) {
        switch (trait) {
            case Trait.Breast: return breastSize;
            case Trait.Dick: return dickSize;
            case Trait.Balls: return ballSize;
            case Trait.Size: return baseSize;
            case Trait.Stomach: return bellySize;
            case Trait.Metabolism: return metabolizeCapacitySize;
            case Trait.Energy: return maxEnergy;
            default: throw new ArgumentOutOfRangeException(nameof(trait), $"{trait} is not a number");
        }
    }

    public void SetBodyValue(Trait trait, float value) {
        value = Mathf.Max(value, traitMin[(int)trait]);
        switch (trait) {
            case Trait.Breast: breastSize = value; break;
            case Trait.Dick: dickSize = value; break;
            case Trait.Balls: ballSize = value; break;
            case Trait.Size: baseSize = value; break;
            case Trait.Stomach: bellySize = value; break;
            case Trait.Metabolism: metabolizeCapacitySize = value; break;
            case Trait.Energy: maxEnergy = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(trait), $"{trait} is not a number");
        }
    }

    // Copies one trait from another kobold.
    private void CopyTrait(KoboldGenes from, Trait trait) {
        switch (trait) {
            case Trait.Color:
                hue = from.hue;
                brightness = from.brightness;
                saturation = from.saturation;
                break;
            case Trait.DickType:
                dickEquip = from.dickEquip;
                dickThickness = from.dickThickness;
                male = from.male;   // the sex goes with the dick
                break;
            case Trait.Species:
                species = from.species;
                break;
            default:
                SetBodyValue(trait, from.GetBodyValue(trait));
                break;
        }
    }

    // --- Temporary boosts (KoboldKare Kontinues) ---
    // What fruits, mushrooms and other body juices added on top of the bred value (negative for shrinking).
    // The fields above (breastSize etc.) are what the body shows, i.e. bred value + boost; only the bred value
    // is inherited. Boosts fade as the kobold's metabolism frees up again (see TemporaryBodyEffects).
    public float breastBoost, dickBoost, thicknessBoost, ballBoost, sizeBoost;

    public bool HasBoosts() {
        return breastBoost != 0f || dickBoost != 0f || thicknessBoost != 0f || ballBoost != 0f || sizeBoost != 0f;
    }

    // A copy with only the bred values (boosts removed). Used for breeding.
    public KoboldGenes WithoutBoosts() {
        KoboldGenes g = With();
        g.breastSize -= breastBoost;
        g.dickSize -= dickBoost;
        g.dickThickness -= thicknessBoost;
        g.ballSize -= ballBoost;
        g.baseSize -= sizeBoost;
        g.breastBoost = g.dickBoost = g.thicknessBoost = g.ballBoost = g.sizeBoost = 0f;
        return g;
    }

    private static double NextGaussian (double mean, double standard_deviation, double min, double max) {
        // While this is technically possible, don't want to churn numbers till the end of the universe to continue...
        Assert.IsTrue(mean + standard_deviation * 3f > min && mean - standard_deviation * 3f < max);
        double x;
        do {
            x = NextGaussian(mean, standard_deviation);
        } while (x < min || x > max);
        return x;
    }
    private static double NextGaussian(double mean, double standard_deviation) {
        return mean + RandomGaussian() * standard_deviation;
    }
    private static double RandomGaussian() {
        double u, v, s;
        do {
            u = 2.0f * Random.Range(0f,1f) - 1.0f;
            v = 2.0f * Random.Range(0f,1f) - 1.0f;
            s = u * u + v * v;
        } while (s >= 1.0 || s == 0f);

        double fac = Math.Sqrt(-2.0f * Math.Log(s) / s);
        return u * fac;
    }

    public KoboldGenes With(float? maxEnergy = null, float? baseSize = null, float? fatSize = null,
            float? ballSize = null, float? dickSize = null, float? breastSize = null, float? bellySize = null,
            float? metabolizeCapacitySize = null, byte? hue = null, byte? clothingHue = null, byte? brightness = null,
            byte? saturation = null, short? dickEquip = null, float? dickThickness = null, byte? grabCount = null, byte? species = null) {
        // Start from a full copy, so fields that aren't parameters here (boosts, juice marks, ...) are kept.
        KoboldGenes g = (KoboldGenes)MemberwiseClone();
        g.maxEnergy = maxEnergy ?? this.maxEnergy;
        g.baseSize = baseSize ?? this.baseSize;
        g.fatSize = fatSize ?? this.fatSize;
        g.ballSize = ballSize ?? this.ballSize;
        g.dickSize = dickSize ?? this.dickSize;
        g.breastSize = breastSize ?? this.breastSize;
        g.bellySize = bellySize ?? this.bellySize;
        g.metabolizeCapacitySize = metabolizeCapacitySize ?? this.metabolizeCapacitySize;
        g.hue = hue ?? this.hue;
        g.clothingHue = clothingHue ?? this.clothingHue;
        g.brightness = brightness ?? this.brightness;
        g.saturation = saturation ?? this.saturation;
        g.dickEquip = dickEquip ?? this.dickEquip;
        g.dickThickness = dickThickness ?? this.dickThickness;
        g.grabCount = grabCount ?? this.grabCount;
        g.species = species ?? this.species;
        return g;
    }

    private short GetRandomDick() {
        var penisDatabase = GameManager.GetPenisDatabase();
        var penises = penisDatabase.GetValidPrefabReferenceInfos();
        if (!penisDatabase.TryGetRandom(out var selectedPenis)) {
            throw new UnityException("Failed to get a penis, penis database is probably empty.");
        }
        return (short)penises.IndexOf(selectedPenis);
    }
    private short GetDickIndex(string name){
        var penisDatabase = GameManager.GetPenisDatabase();
        var dicks = penisDatabase.GetValidPrefabReferenceInfos();
        foreach (var info in dicks) {
            if (name.Contains(info.GetKey())) {
                return (short)(dicks.IndexOf(info)+1);
            }
        }
        return GetRandomDick();// Get random dick if can't find the correct one
    }
    private string GetDickName(short id){
        var penisDatabase = GameManager.GetPenisDatabase();
        var dicks = penisDatabase.GetValidPrefabReferenceInfos();
        if (id < 0 || id >= dicks.Count) {
            Debug.LogError($"Dick with ID {id} not found in database {penisDatabase} (only has {dicks.Count} elements).");
            return "None";
        }
        return dicks[id].GetKey();
    }
    private byte GetPlayerIndex(string name) {
        var playerDatabase = GameManager.GetPlayerDatabase();
        var players = playerDatabase.GetValidPrefabReferenceInfos();
        foreach (var info in players) {
            if (name.Contains(info.GetKey())) {
                return (byte)players.IndexOf(info);
            }
        }
        return 0;
    }

    private string GetPlayerName(byte id){
        var playerDatabase = GameManager.GetPlayerDatabase();
        var players = playerDatabase.GetValidPrefabReferenceInfos();
        return players[id].GetKey();
    }

    public KoboldGenes Randomize(string koboldName=null, float meanMultiplier=1f, float standardDeviationMultiplier=1f) {
        // Slight bias for kobolds with dicks, as they have more variety.
        if (Random.Range(0f,1f) > 0.4f) {
            breastSize = (float)NextGaussian(2.5f*meanMultiplier,2.5f*standardDeviationMultiplier,0f, float.MaxValue);
            dickEquip = GetRandomDick();
            male = Random.Range(0f, 1f) < maleShareOfDicks;
        } else {
            breastSize = (float)NextGaussian(15f*meanMultiplier,5.5f*standardDeviationMultiplier,0f, float.MaxValue);
            dickEquip = CommandDick.unEquipID;
        }

        ballSize = (float)NextGaussian(10f*meanMultiplier,5.5f*standardDeviationMultiplier,5f, float.MaxValue);
        dickSize = (float)NextGaussian(10f*meanMultiplier, 5.5f*standardDeviationMultiplier, 5f, float.MaxValue);
        // Since fatness only goes one way (and we have no skinniness factor), we only do half a gaussian curve.
        fatSize = (float)NextGaussian(0f,3.2f*standardDeviationMultiplier,0f, float.MaxValue);
        dickThickness = (float)NextGaussian(0.5f, 0.12f*standardDeviationMultiplier, 0f, float.MaxValue);
        baseSize = (float)NextGaussian(20f*meanMultiplier, 2.5f*standardDeviationMultiplier, 0f, float.MaxValue);//Random.Range(14f, 24f)*multiplier;
        hue = (byte)Random.Range(0, 255);
        clothingHue = hue;  // Let's not randomize this as the results might be weird more often than not
        brightness = (byte)Mathf.RoundToInt((float)NextGaussian(128f,35f*standardDeviationMultiplier, 0f,255f));
        saturation = (byte)Mathf.RoundToInt((float)NextGaussian(128f,35f*standardDeviationMultiplier, 0f,255f));
        breastBoost = dickBoost = thicknessBoost = ballBoost = sizeBoost = 0f;
        juiceMarks = 0;
        juiceStrengths = 0;
        mutations = 0;
        mutationTiers = 0;
        mutationsDown = 0;
        mutationsUp = 0;
        breeder = Random.Range(0f, 1f) < 0.5f;
        keyword = KoboldKeyword.None;
        if (string.IsNullOrEmpty(koboldName) && GameManager.GetPlayerDatabase().TryGetRandom(out var info)) {
            koboldName = info.GetKey();
        }
        species = GetPlayerIndex(koboldName);
        return this;
    }

    // a = the kobold laying the egg, b = the one whose cum it carries.
    public static KoboldGenes Mix(KoboldGenes a, KoboldGenes b) {
        // This should never happen.
        if (a == null && b == null) {
            Debug.LogError("Tried to mix two null gene pools, how does this happen?");
            return new KoboldGenes().Randomize("Kobold");
        }

        // Single parent? Also shouldn't happen.
        if (a == null || b == null) {
            KoboldGenes single = (a ?? b).WithoutBoosts();
            single.juiceMarks = 0;
            single.juiceStrengths = 0;
            single.mutations = 0;
            single.mutationTiers = 0;
            single.mutationsDown = 0;
            single.mutationsUp = 0;
            single.breeder = Random.Range(0f, 1f) < 0.5f;
            single.keyword = KoboldKeyword.None;
            return single;
        }

        // Only bred values are inherited; whatever fruits etc. added on top stays with the parent.
        a = a.WithoutBoosts();
        b = b.WithoutBoosts();
        var log = new System.Text.StringBuilder();

        // 1. The child is a copy of one parent.
        bool fromA = Random.Range(0f, 1f) < 0.5f;
        KoboldGenes c = (fromA ? a : b).With();
        c.juiceMarks = 0;
        c.juiceStrengths = 0;
        c.mutations = 0;
        c.mutationTiers = 0;
        c.mutationsDown = 0;
        c.mutationsUp = 0;
        log.Append($"[Breeding] copy of {(fromA ? "A" : "B")}");

        // 2. Juices. A juiced trait is decided by the drinker, whichever parent the rest comes from.
        //    If both parents are juiced for the same trait, chance decides whose juice counts.
        // Inherited traits are locked (an exact copy, never mutated). Boost/shrink juiced traits are not: mutations
        // prefer them and lean the juice's way (steered).
        var locked = new bool[TraitCount];
        var steered = new JuiceMark[TraitCount];
        for (int i = 0; i < TraitCount; i++) {
            Trait trait = (Trait)i;
            JuiceMark markA = a.GetMark(trait);
            JuiceMark markB = b.GetMark(trait);
            if (markA == JuiceMark.None && markB == JuiceMark.None) {
                continue;
            }
            bool drinkerIsA = markB == JuiceMark.None || (markA != JuiceMark.None && Random.Range(0f, 1f) < 0.5f);
            KoboldGenes drinker = drinkerIsA ? a : b;
            KoboldGenes partner = drinkerIsA ? b : a;
            JuiceMark mark = drinkerIsA ? markA : markB;
            float strength = drinker.GetStrength(trait);
            string who = drinkerIsA ? "A" : "B";
            if (mark == JuiceMark.Inherit || i >= BodyTraitCount) {
                // Strength is the chance that it works; otherwise the trait just comes with the copied parent.
                if (Random.Range(0f, 1f) >= strength) {
                    log.Append($"; {traitNames[i]}: inherit from {who} failed ({strength:P0})");
                    continue;
                }
                c.CopyTrait(drinker, trait);
                locked[i] = true;
            } else {
                c.SetBodyValue(trait, Juiced(mark, drinker.GetBodyValue(trait), partner.GetBodyValue(trait), strength));
                steered[i] = mark;
            }
            log.Append($"; {traitNames[i]}: {mark} {strength:P0} from {who}");
        }

        // 3. Small variation on every number.
        for (int i = 0; i < BodyTraitCount; i++) {
            Trait trait = (Trait)i;
            c.SetBodyValue(trait, c.GetBodyValue(trait) * (1f + Noise(noise)));
        }
        c.dickThickness = Mathf.Max(c.dickThickness * (1f + Noise(noise)), 0.01f);
        c.hue = (byte)Mathf.RoundToInt(Mathf.Repeat(c.hue + Noise(hueNoise), 256f));

        // 4. The keyword stays only between clones (copied parent has it, parents nearly identical).
        if (c.keyword != KoboldKeyword.None) {
            float cloneDistance = GeneticDistance(a, b, false);
            if (cloneDistance >= KoboldKeywords.cloneDistance) {
                c.keyword = KoboldKeyword.None;
            }
            log.Append($"; keyword {KoboldKeywords.Name((fromA ? a : b).keyword)} {(c.keyword != KoboldKeyword.None ? "kept" : "lost")} (clone difference {cloneDistance:P0})");
        }

        // 5. Maybe a mutant: the more different the parents, the likelier. Some mutations are a keyword instead.
        float distance = GeneticDistance(a, b);
        float mutantChance = MutantChance(distance);
        log.Append($"; difference {distance:P0}, mutant chance {mutantChance:P0}");
        if (Random.Range(0f, 1f) < mutantChance) {
            log.Append("; MUTANT:");
            if (Random.Range(0f, 1f) < KoboldKeywords.keywordChance) {
                c.MutateKeyword(KoboldKeywords.Random(), log);
            } else {
                c.Mutate(locked, steered, log);
            }
        } else if (!locked[(int)Trait.DickType]) {
            c.RollDick(fromA ? b : a, log);
        }

        // Breeder is not inherited: a coin flip for every child.
        c.breeder = Random.Range(0f, 1f) < 0.5f;
        c.maxEnergy = Mathf.Max(Mathf.Round(c.maxEnergy), traitMin[(int)Trait.Energy]);
        c.clothingHue = c.hue;
        if (logMixes) {
            Debug.Log($"{log}\nA: {a}\nB: {b}\nChild: {c}");
        }
        return c;
    }

    // Boost: my value plus a share of the partner's; a big partner gives a big step.
    // Shrink: the mirror image; the smaller the partner, the more it shrinks (up to twice the share).
    // Strength (0..1, from the juice amount) scales the step.
    public static float Juiced(JuiceMark mark, float own, float partner, float strength) {
        float share = boostShare * Mathf.Clamp01(strength);
        if (mark == JuiceMark.Boost) {
            return own + share * Mathf.Max(partner, 0f);
        }
        if (mark == JuiceMark.Shrink) {
            float total = own + Mathf.Max(partner, 0f);
            return total <= 0f ? own : own - 2f * share * own * (own / total);
        }
        return own;
    }

    public static float MutantChance(float distance) {
        return Mathf.Min(mutantChancePerDistance * Mathf.Clamp01(distance), maxMutantChance);
    }

    // Normal (non-mutant) children: with a dick there's a chance to be born without one; without, the same chance to
    // get the partner's dick. If neither parent has one, the child has none either.
    private void RollDick(KoboldGenes partner, System.Text.StringBuilder log) {
        if (Random.Range(0f, 1f) >= dickSwitchChance) {
            return;
        }
        if (dickEquip != CommandDick.unEquipID) {
            dickEquip = CommandDick.unEquipID;
            log.Append("; born without dick");
        } else if (partner.dickEquip != CommandDick.unEquipID) {
            dickEquip = partner.dickEquip;
            male = partner.male;   // and with it the partner's sex
            log.Append($"; got the partner's dick ({sex})");
        }
    }

    // Half of the mutants (typeMutationChance) change the dick type and/or species; every mutant maybe the colour and
    // one or two body traits. Inherited traits (locked) stay. Boost/shrink juiced traits (steered) are likelier to be
    // the mutated body trait and lean the juice's way.
    private void Mutate(bool[] locked, JuiceMark[] steered, System.Text.StringBuilder log) {
        if (Random.Range(0f, 1f) < typeMutationChance) {
            MutateType(locked, log);
        }

        if (!locked[(int)Trait.Color] && Random.Range(0f, 1f) < colorMutationChance) {
            MutateColor(log);
        }

        var candidates = new List<Trait>();
        var weights = new List<int>();
        int totalWeight = 0;
        for (int i = 0; i < BodyTraitCount; i++) {
            if (!locked[i] && IsMutationTrait((Trait)i)) {
                int weight = steered[i] != JuiceMark.None ? juicedMutationWeight : 1;
                candidates.Add((Trait)i);
                weights.Add(weight);
                totalWeight += weight;
            }
        }
        int count = Random.Range(0f, 1f) < secondTraitChance ? 2 : 1;
        for (int n = 0; n < count && candidates.Count > 0; n++) {
            int roll = Random.Range(0, totalWeight);
            int index = 0;
            while (roll >= weights[index]) {
                roll -= weights[index];
                index++;
            }
            Trait trait = candidates[index];
            totalWeight -= weights[index];
            candidates.RemoveAt(index);
            weights.RemoveAt(index);
            MutateBody(trait, steered[(int)trait], log);
        }
    }

    // A new dick type and/or species, at least one of the two. A mutant without a dick always gets one here.
    private void MutateType(bool[] locked, System.Text.StringBuilder log) {
        int speciesCount = GameManager.GetPlayerDatabase().GetValidPrefabReferenceInfos().Count;
        int dickCount = GameManager.GetPenisDatabase().GetValidPrefabReferenceInfos().Count;
        bool hasDick = dickEquip != CommandDick.unEquipID;
        bool canDick = !locked[(int)Trait.DickType] && (hasDick ? dickCount > 1 : dickCount > 0);
        bool canSpecies = !locked[(int)Trait.Species] && speciesCount > 1;

        bool newDick = canDick && (!hasDick || Random.Range(0f, 1f) < dickTypeMutationChance);
        bool newSpecies = canSpecies && Random.Range(0f, 1f) < speciesMutationChance;
        // At least one of the two always changes.
        if (!newDick && !newSpecies) {
            if (canDick && (!canSpecies || Random.Range(0f, 1f) < 0.5f)) {
                newDick = true;
            } else if (canSpecies) {
                newSpecies = true;
            }
        }
        if (newDick) {
            // A real dick type (1..count; 0 would be none), but not the current one.
            short pick = (short)Random.Range(1, hasDick ? dickCount : dickCount + 1);
            GiveDick(hasDick && pick >= dickEquip ? (short)(pick + 1) : pick);
            MarkMutated(Trait.DickType);
            log.Append($" dick type -> {dickEquip} ({sex})");
        }
        if (newSpecies) {
            int pick = Random.Range(0, speciesCount - 1);
            species = (byte)(pick >= species ? pick + 1 : pick);
            MarkMutated(Trait.Species);
            log.Append($" species -> {species}");
        }
    }

    // A new hue at least minHueJump away, with new brightness and saturation.
    private void MutateColor(System.Text.StringBuilder log) {
        float jump = Random.Range(minHueJump, 256f - minHueJump);
        hue = (byte)Mathf.RoundToInt(Mathf.Repeat(hue + jump, 256f));
        brightness = (byte)Mathf.RoundToInt((float)NextGaussian(128f, 35f, 0f, 255f));
        saturation = (byte)Mathf.RoundToInt((float)NextGaussian(128f, 35f, 0f, 255f));
        MarkMutated(Trait.Color);
        log.Append($" color -> hue {hue}");
    }

    // A keyword mutation: the keyword decides what changes (its mutation part, see KeywordBase). Replaces an older keyword.
    private void MutateKeyword(KoboldKeyword newKeyword, System.Text.StringBuilder log) {
        KeywordBase d = KoboldKeywords.Get(newKeyword);
        keyword = newKeyword;
        mutations |= (ushort)(1 << keywordMutationBit);
        log.Append($" keyword {d.Name}");
        bool hasDick = dickEquip != CommandDick.unEquipID;
        if (d.Dick == KeywordBase.DickRule.Ensure && !hasDick) {
            int dickCount = GameManager.GetPenisDatabase().GetValidPrefabReferenceInfos().Count;
            if (dickCount > 0) {
                GiveDick((short)Random.Range(1, dickCount + 1));
                MarkMutated(Trait.DickType);
                log.Append($" dick type -> {dickEquip} ({sex})");
            }
        } else if (d.Dick == KeywordBase.DickRule.Remove && hasDick) {
            dickEquip = CommandDick.unEquipID;
            MarkMutated(Trait.DickType);
            log.Append(" dick removed");
        }
        if (d.BoostTrait.HasValue) {
            Trait trait = d.BoostTrait.Value;
            MutateBodyFixed(trait, d.BoostTier, true, log);
            if (GetBodyValue(trait) < d.Minimum) {
                SetBodyValue(trait, d.Minimum);
                log.Append($" (raised to minimum {d.Minimum:0})");
            }
        }
        if (d.NewColor) {
            MutateColor(log);
        }
    }

    // Grows in growChance of the cases, shrinks otherwise; a shrink juice flips that.
    private void MutateBody(Trait trait, JuiceMark juice, System.Text.StringBuilder log) {
        float roll = Random.Range(0f, 1f);
        int tierLevel = roll < extremeChance ? 3 : roll < extremeChance + strongChance ? 2 : 1;
        bool up = Random.Range(0f, 1f) < (juice == JuiceMark.Shrink ? 1f - growChance : growChance);
        MutateBodyFixed(trait, tierLevel, up, log);
    }

    // tierLevel: 1 noticeable, 2 strong, 3 extreme.
    private void MutateBodyFixed(Trait trait, int tierLevel, bool up, System.Text.StringBuilder log) {
        Vector2 range = tierLevel >= 3 ? extremeRange : tierLevel == 2 ? strongRange : noticeableRange;
        string tier = tierLevel >= 3 ? "extreme" : tierLevel == 2 ? "strong" : "noticeable";
        mutationTiers = (ushort)((mutationTiers & ~(3 << ((int)trait * 2))) | (tierLevel << ((int)trait * 2)));
        float amount = Random.Range(range.x, range.y);
        float value = GetBodyValue(trait);
        // Growing works from the typical value at least, so a tiny value can still jump; shrinking divides.
        float newValue = up ? value + amount * Mathf.Max(value, traitTypical[(int)trait] * 0.5f) : value / (1f + amount);
        SetBodyValue(trait, newValue);
        int bit = 1 << (int)trait;
        mutationsUp = (ushort)(up ? mutationsUp | bit : mutationsUp & ~bit);
        mutationsDown = (ushort)(up ? mutationsDown & ~bit : mutationsDown | bit);
        MarkMutated(trait);
        log.Append($" {traitNames[(int)trait]} {tier} {(up ? "up" : "down")} {value:0.0}->{GetBodyValue(trait):0.0}");
    }

    private void MarkMutated(Trait trait) {
        mutations |= (ushort)(1 << (int)trait);
    }

    // How different two kobolds are, 0 (identical) to 1 (very different). Every trait counts equally.
    // KoboldKare Kontinues: stomach, metabolism and energy are left out of mutations: they neither mutate nor count
    // towards the difference (and so the mutant chance). They are only changed by breeding juices.
    private static bool IsMutationTrait(Trait trait) {
        return trait != Trait.Stomach && trait != Trait.Metabolism && trait != Trait.Energy;
    }

    // countDickType false: for the keyword clone check, where a dick more or less doesn't matter.
    public static float GeneticDistance(KoboldGenes a, KoboldGenes b, bool countDickType = true) {
        if (a == null || b == null) {
            return 0f;
        }
        a = a.WithoutBoosts();
        b = b.WithoutBoosts();
        float sum = 0f;
        int counted = countDickType ? 3 : 2; // colour, dick type, species
        for (int i = 0; i < BodyTraitCount; i++) {
            if (!IsMutationTrait((Trait)i)) {
                continue;
            }
            counted++;
            float x = a.GetBodyValue((Trait)i);
            float y = b.GetBodyValue((Trait)i);
            // Half again as big (or small) counts as fully different.
            sum += Mathf.Clamp01(2f * Mathf.Abs(x - y) / Mathf.Max(x, y, traitTypical[i]));
        }
        int hueDiff = Mathf.Abs(a.hue - b.hue);
        sum += Mathf.Clamp01(Mathf.Min(hueDiff, 256 - hueDiff) / 96f);
        if (countDickType) {
            sum += a.dickEquip == b.dickEquip ? 0f : 1f;
        }
        sum += a.species == b.species ? 0f : 1f;
        return sum / counted;
    }

    private static float Noise(float standardDeviation) {
        return (float)NextGaussian(0.0, standardDeviation);
    }

    /*public const short byteCount = sizeof(float) * 9 + sizeof(byte) * 5;
    public static short Serialize(StreamBuffer outStream, object customObject) {
        KoboldGenes genes = (KoboldGenes)customObject;
        byte[] bytes = new byte[byteCount];
        int index = 0;
        Protocol.Serialize(genes.maxEnergy, bytes, ref index);
        Protocol.Serialize(genes.baseSize, bytes, ref index);
        Protocol.Serialize(genes.fatSize, bytes, ref index);
        Protocol.Serialize(genes.ballSize, bytes, ref index);
        Protocol.Serialize(genes.dickSize, bytes, ref index);
        Protocol.Serialize(genes.breastSize, bytes, ref index);
        Protocol.Serialize(genes.bellySize, bytes, ref index);
        Protocol.Serialize(genes.metabolizeCapacitySize, bytes, ref index);
        bytes[index++] = genes.hue;
        bytes[index++] = genes.brightness;
        bytes[index++] = genes.saturation;
        bytes[index++] = genes.dickEquip;
        bytes[index++] = genes.grabCount;
        Protocol.Serialize(genes.dickThickness, bytes, ref index);
        outStream.Write(bytes, 0, byteCount);
        return byteCount;
    }
    public static object Deserialize(StreamBuffer inStream, short length) {
        KoboldGenes genes = new KoboldGenes();
        byte[] bytes = new byte[length];
        inStream.Read(bytes, 0, length);
        int index = 0;
        while (index < length) {
            Protocol.Deserialize(out genes.maxEnergy, bytes, ref index);
            Protocol.Deserialize(out genes.baseSize, bytes, ref index);
            Protocol.Deserialize(out genes.fatSize, bytes, ref index);
            Protocol.Deserialize(out genes.ballSize, bytes, ref index);
            Protocol.Deserialize(out genes.dickSize, bytes, ref index);
            Protocol.Deserialize(out genes.breastSize, bytes, ref index);
            Protocol.Deserialize(out genes.bellySize, bytes, ref index);
            Protocol.Deserialize(out genes.metabolizeCapacitySize, bytes, ref index);
            genes.hue = bytes[index++];
            genes.brightness = bytes[index++];
            genes.saturation = bytes[index++];
            genes.dickEquip = bytes[index++];
            genes.grabCount = bytes[index++];
            Protocol.Deserialize(out genes.dickThickness, bytes, ref index);
        }
        return genes;
    }*/

    public void Save(JSONNode node, string key) {
        JSONNode rootNode = JSONNode.Parse("{}");
        rootNode["maxEnergy"] = maxEnergy;
        rootNode["baseSize"] = baseSize;
        rootNode["fatSize"] = fatSize;
        rootNode["ballSize"] = ballSize;
        rootNode["dickSize"] = dickSize;
        rootNode["breastSize"] = breastSize;
        rootNode["bellySize"] = bellySize;
        rootNode["metabolizeCapacitySize"] = metabolizeCapacitySize;
        rootNode["hue"] = (int)hue;
        rootNode["clothingHue"] = (int)clothingHue;  // FIXME default value should be hue if clothingHue does not exist
        rootNode["brightness"] = (int)brightness;
        rootNode["saturation"] = (int)saturation;
        rootNode["dickEquip"] = dickEquip==CommandDick.unEquipID ? "None" : GetDickName((short)(dickEquip-1));
        rootNode["grabCount"] = (int)grabCount;
        rootNode["dickThickness"] = dickThickness;
        rootNode["species"] = GetPlayerName(species);
        rootNode["mutations"] = (int)mutations;
        rootNode["mutationTiers"] = (int)mutationTiers;
        rootNode["mutationsDown"] = (int)mutationsDown;
        rootNode["mutationsUp"] = (int)mutationsUp;
        rootNode["breeder"] = breeder;
        rootNode["keyword"] = keyword.ToString();
        rootNode["male"] = male;
        rootNode["breastBoost"] = breastBoost;
        rootNode["dickBoost"] = dickBoost;
        rootNode["thicknessBoost"] = thicknessBoost;
        rootNode["ballBoost"] = ballBoost;
        rootNode["sizeBoost"] = sizeBoost;
        node[key] = rootNode;
    }

    public void Load(JSONNode node, string key) {
        JSONNode rootNode = node[key];
        maxEnergy = rootNode["maxEnergy"];
        baseSize = rootNode["baseSize"];
        fatSize = rootNode["fatSize"];
        ballSize = rootNode["ballSize"];
        dickSize = rootNode["dickSize"];
        breastSize = rootNode["breastSize"];
        bellySize = rootNode["bellySize"];
        metabolizeCapacitySize = rootNode["metabolizeCapacitySize"];
        hue = (byte)rootNode["hue"].AsInt;
        if (!rootNode.HasKey("clothingHue"))
        {
            clothingHue = hue;  // Fallback to hue
        } else
        {
            clothingHue = (byte)rootNode["clothingHue"].AsInt;
        }
        brightness = (byte)rootNode["brightness"].AsInt;
        saturation = (byte)rootNode["saturation"].AsInt;
        dickEquip = rootNode["dickEquip"]=="None" ? CommandDick.unEquipID : (short)GetDickIndex(rootNode["dickEquip"]);
        grabCount = (byte)rootNode["grabCount"].AsInt;
        species = (byte)GetPlayerIndex(rootNode["species"]);
        dickThickness = rootNode["dickThickness"];
        // Older saves (dominance and trends) simply drop those values.
        juiceMarks = 0;
        juiceStrengths = 0;
        mutations = (ushort)rootNode["mutations"].AsInt;
        mutationTiers = (ushort)rootNode["mutationTiers"].AsInt;
        mutationsDown = (ushort)rootNode["mutationsDown"].AsInt;
        mutationsUp = (ushort)rootNode["mutationsUp"].AsInt;
        // Saves from before breeders existed: decided once by chance, then saved.
        breeder = rootNode.HasKey("breeder") ? rootNode["breeder"].AsBool : Random.Range(0f, 1f) < 0.5f;
        // Saved by name, so the order of keywords can change. Older saves and unknown names: none.
        KoboldKeywords.TryParse(rootNode["keyword"], out keyword);
        // Saves from before sexes existed: not male, so kobolds with a dick are futas and keep laying eggs.
        male = rootNode["male"].AsBool;
        // Saves from before boosts existed: everything counts as bred.
        breastBoost = rootNode["breastBoost"].AsFloat;
        dickBoost = rootNode["dickBoost"].AsFloat;
        thicknessBoost = rootNode["thicknessBoost"].AsFloat;
        ballBoost = rootNode["ballBoost"].AsFloat;
        sizeBoost = rootNode["sizeBoost"].AsFloat;
    }

    public string MarksText() {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < TraitCount; i++) {
            JuiceMark mark = GetMark((Trait)i);
            if (mark != JuiceMark.None) {
                text.Append(text.Length > 0 ? ", " : "").Append($"{traitNames[i]} {mark} {GetStrength((Trait)i):P0}");
            }
        }
        return text.Length > 0 ? text.ToString() : "none";
    }

    public string MutationsText() {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < TraitCount; i++) {
            if (IsMutated((Trait)i)) {
                text.Append(text.Length > 0 ? ", " : "").Append(traitNames[i]);
            }
        }
        if (HasNewKeyword) {
            text.Append(text.Length > 0 ? ", " : "").Append($"keyword {KoboldKeywords.Name(keyword)}");
        }
        return text.Length > 0 ? text.ToString() : "none";
    }

    public override string ToString() {
        return $@"Kobold Genes:
           maxEnergy: {maxEnergy}
           baseSize: {baseSize}
           fatSize: {fatSize}
           ballSize: {ballSize}
           dickSize: {dickSize}
           breastSize: {breastSize}
           bellySize: {bellySize}
           metabolizeCapacitySize: {metabolizeCapacitySize}
           hue: {hue}
           clothingHue: {clothingHue}
           brightness: {brightness}
           saturation: {saturation}
           dickEquip: {dickEquip}
           grabCount: {grabCount}
           dickThickness: {dickThickness}
           species: {species}
           breeder: {breeder}
           keyword: {KoboldKeywords.Name(keyword)}
           sex: {sex}
           juices: {MarksText()}
           mutated: {MutationsText()}
           temporary boosts (breast/dick size/dick shape/balls/size): {breastBoost:0.00}/{dickBoost:0.00}/{thicknessBoost:0.00}/{ballBoost:0.00}/{sizeBoost:0.00}";
    }
}

public class GeneHolder : MonoBehaviourPun {
    private KoboldGenes genes;

    public delegate void GenesChangedAction(KoboldGenes newGenes);

    public event GenesChangedAction genesChanged;

    public KoboldGenes GetGenes() {
        return genes;
    }
    public virtual void SetGenes(KoboldGenes newGenes) {
        genes = newGenes;
        genesChanged?.Invoke(newGenes);
    }
}
