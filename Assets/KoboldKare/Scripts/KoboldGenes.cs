using System;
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
        buffer.AddByte(genes.colorDominance);
        buffer.AddByte(genes.sizeDominance);
        buffer.AddByte(genes.fatDominance);
        buffer.AddByte(genes.breastDominance);
        buffer.AddByte(genes.dickDominance);
        buffer.AddByte(genes.dickTypeDominance);
        buffer.AddByte(genes.ballDominance);
        buffer.AddByte(KoboldGenes.TrendToByte(genes.hueTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.brightnessTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.saturationTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.breastTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.dickTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.thicknessTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.ballTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.sizeTrend));
        buffer.AddByte(KoboldGenes.TrendToByte(genes.fatTrend));
        buffer.AddUShort(HalfPrecision.Quantize(genes.breastBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.dickBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.thicknessBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.ballBoost));
        buffer.AddUShort(HalfPrecision.Quantize(genes.sizeBoost));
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
            colorDominance = buffer.ReadByte(),
            sizeDominance = buffer.ReadByte(),
            fatDominance = buffer.ReadByte(),
            breastDominance = buffer.ReadByte(),
            dickDominance = buffer.ReadByte(),
            dickTypeDominance = buffer.ReadByte(),
            ballDominance = buffer.ReadByte(),
            hueTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            brightnessTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            saturationTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            breastTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            dickTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            thicknessTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            ballTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            sizeTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            fatTrend = KoboldGenes.TrendFromByte(buffer.ReadByte()),
            breastBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            dickBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            thicknessBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            ballBoost = HalfPrecision.Dequantize(buffer.ReadUShort()),
            sizeBoost = HalfPrecision.Dequantize(buffer.ReadUShort())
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

    // --- Dominance (KoboldKare Kontinues) ---
    // Every trait group is inherited whole from one parent, nothing is blended, so combining finished lines
    // doesn't water their values down. Dominance (0-255) decides which parent a group comes from:
    // chance = own / (own + other), limited to minInheritChance..maxInheritChance. Both at default = 50/50.
    // A group's values, trends and dominance always come from the same parent, so a dominance always
    // belongs to the value it came with and can't push someone else's values through.
    public const byte DefaultDominance = 128;
    public byte colorDominance = DefaultDominance;     // hue, brightness, saturation
    public byte sizeDominance = DefaultDominance;      // baseSize
    public byte fatDominance = DefaultDominance;       // fatSize
    public byte breastDominance = DefaultDominance;    // breast size
    public byte dickDominance = DefaultDominance;      // dick length and thickness
    public byte dickTypeDominance = DefaultDominance;  // dick shape (or no dick)
    public byte ballDominance = DefaultDominance;      // ball size

    // --- Trends (KoboldKare Kontinues) ---
    // Per value, -1..1: the direction the value tends to mutate in. Inherited together with its value.
    // Every generation a trend falls back a bit towards 0, and the random part of that generation's change
    // feeds into it. So picking the children that moved your way also picks children whose trend points your way,
    // and a line bred in one direction keeps speeding up; unselected values calm down by themselves.
    // The stronger a trend, the more likely a big jump in its direction.
    public float hueTrend, brightnessTrend, saturationTrend;
    public float breastTrend;
    public float dickTrend;       // dick length
    public float thicknessTrend;  // dick thickness
    public float ballTrend, sizeTrend, fatTrend;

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

    // --- Mutation tuning (KoboldKare Kontinues) ---
    // Sizes are in "natural spreads" (the spreads Randomize() uses for fresh kobolds); big values move proportionally faster.
    public static float baseMutationStrength = 0.3f;    // random change per generation
    public static float cloneMutationFactor = 0.5f;     // mutation factor for identical parents...
    public static float maxCrossMutationFactor = 1.5f;  // ...up to this for completely different parents
    public static float trendShift = 0.5f;              // trend 1 moves a value by this many spreads per generation
    public static float trendDecay = 0.9f;              // how much of the trend is left after a generation
    public static float trendMomentum = 0.4f;           // how much a generation's random change feeds the trend
    public static float jumpTrendFeed = 0.25f;          // big jumps feed the trend only this much (else trends run away)
    public static float trendNoise = 0.15f;
    public static float baseJumpChance = 0.01f;         // big jump chance per value without trend...
    public static float trendJumpChance = 0.4f;         // ...plus this times trend²
    public static float jumpMultiplier = 3f;            // big jump = about this many times the normal change
    public static float minInheritChance = 0.2f;
    public static float maxInheritChance = 0.8f;
    public static float dominanceMutation = 3f;         // dominance noise per generation (of 255)
    public static float dominancePull = 0.02f;          // dominance falls back this share towards neutral per generation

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
            byte? saturation = null, short? dickEquip = null, float? dickThickness = null, byte? grabCount = null, byte? species = null,
            byte? colorDominance = null, byte? sizeDominance = null, byte? fatDominance = null, byte? breastDominance = null, byte? dickDominance = null,
            byte? dickTypeDominance = null, byte? ballDominance = null) {
        // Start from a full copy, so fields that aren't parameters here (like the trends) are kept.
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
        g.colorDominance = colorDominance ?? this.colorDominance;
        g.sizeDominance = sizeDominance ?? this.sizeDominance;
        g.fatDominance = fatDominance ?? this.fatDominance;
        g.breastDominance = breastDominance ?? this.breastDominance;
        g.dickDominance = dickDominance ?? this.dickDominance;
        g.dickTypeDominance = dickTypeDominance ?? this.dickTypeDominance;
        g.ballDominance = ballDominance ?? this.ballDominance;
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
        // Fresh kobolds vary a little in dominance too, so there is something to select for from the start.
        colorDominance = RandomDominance(standardDeviationMultiplier);
        sizeDominance = RandomDominance(standardDeviationMultiplier);
        fatDominance = RandomDominance(standardDeviationMultiplier);
        breastDominance = RandomDominance(standardDeviationMultiplier);
        dickDominance = RandomDominance(standardDeviationMultiplier);
        dickTypeDominance = RandomDominance(standardDeviationMultiplier);
        ballDominance = RandomDominance(standardDeviationMultiplier);
        hueTrend = brightnessTrend = saturationTrend = breastTrend = dickTrend = thicknessTrend = ballTrend = sizeTrend = fatTrend = 0f;
        breastBoost = dickBoost = thicknessBoost = ballBoost = sizeBoost = 0f;
        if (string.IsNullOrEmpty(koboldName) && GameManager.GetPlayerDatabase().TryGetRandom(out var info)) {
            koboldName = info.GetKey();
        }
        species = GetPlayerIndex(koboldName);
        return this;
    }

    public static KoboldGenes Mix(KoboldGenes a, KoboldGenes b) {
        KoboldGenes c;
        // This should never happen.
        if (a == null && b == null) {
            Debug.LogError("Tried to mix two null gene pools, how does this happen?");
            return new KoboldGenes().Randomize("Kobold");
        }
        
        // Single parent? Also shouldn't happen.
        if (a == null) {
            return b.WithoutBoosts();
        }
        if (b == null) {
            return a.WithoutBoosts();
        }

        // Only bred values are inherited; whatever fruits etc. added on top stays with the parent.
        a = a.WithoutBoosts();
        b = b.WithoutBoosts();

        // Every trait group comes whole from one parent; dominance decides which one.
        bool colorFromA = PickA(a.colorDominance, b.colorDominance);
        bool sizeFromA = PickA(a.sizeDominance, b.sizeDominance);
        bool fatFromA = PickA(a.fatDominance, b.fatDominance);
        bool breastFromA = PickA(a.breastDominance, b.breastDominance);
        bool dickFromA = PickA(a.dickDominance, b.dickDominance);
        bool dickTypeFromA = PickA(a.dickTypeDominance, b.dickTypeDominance);
        bool ballFromA = PickA(a.ballDominance, b.ballDominance);

        c = (KoboldGenes)a.MemberwiseClone();

        KoboldGenes color = colorFromA ? a : b;
        c.hue = color.hue;
        c.brightness = color.brightness;
        c.saturation = color.saturation;
        c.hueTrend = color.hueTrend;
        c.brightnessTrend = color.brightnessTrend;
        c.saturationTrend = color.saturationTrend;
        c.colorDominance = color.colorDominance;

        KoboldGenes size = sizeFromA ? a : b;
        c.baseSize = size.baseSize;
        c.sizeTrend = size.sizeTrend;
        c.sizeDominance = size.sizeDominance;

        KoboldGenes fat = fatFromA ? a : b;
        c.fatSize = fat.fatSize;
        c.fatTrend = fat.fatTrend;
        c.fatDominance = fat.fatDominance;

        KoboldGenes breast = breastFromA ? a : b;
        c.breastSize = breast.breastSize;
        c.breastTrend = breast.breastTrend;
        c.breastDominance = breast.breastDominance;

        KoboldGenes dick = dickFromA ? a : b;
        c.dickSize = dick.dickSize;
        c.dickThickness = dick.dickThickness;
        c.dickTrend = dick.dickTrend;
        c.thicknessTrend = dick.thicknessTrend;
        c.dickDominance = dick.dickDominance;

        KoboldGenes dickType = dickTypeFromA ? a : b;
        c.dickEquip = dickType.dickEquip;
        c.dickTypeDominance = dickType.dickTypeDominance;

        KoboldGenes balls = ballFromA ? a : b;
        c.ballSize = balls.ballSize;
        c.ballTrend = balls.ballTrend;
        c.ballDominance = balls.ballDominance;

        // Not part of the breeding system, these stay as in the original game.
        c.species = Random.Range(0f, 1f) < 0.5f ? a.species : b.species;
        c.bellySize = Mathf.Lerp(a.bellySize, b.bellySize, 0.5f);
        c.metabolizeCapacitySize = Mathf.Lerp(a.metabolizeCapacitySize, b.metabolizeCapacitySize, 0.5f);
        c.maxEnergy = Mathf.Lerp(a.maxEnergy, b.maxEnergy, 0.5f);
        c.grabCount = (byte)Mathf.Max(Mathf.RoundToInt(Mathf.Lerp(a.grabCount, b.grabCount, 0.5f)),1);
        // If species don't match, we have a 30% chance to mutate to a new species!
        if (a.species != b.species && Random.Range(0f, 1f) > 0.7f) {
            int maxSpecies = Mathf.Max(a.species, b.species);
            c.species = (byte)((maxSpecies+1)%GameManager.GetPlayerDatabase().GetValidPrefabReferenceInfos().Count);
        }

        float distance = GeneticDistance(a, b);
        float factor = CrossMutationFactor(distance);
        string jumps = c.Mutate(factor);
        c.clothingHue = c.hue;

        static string From(bool fromA) => fromA ? "A" : "B";
        Debug.Log($"[Breeding] parent distance {distance:0.00} -> mutation x{factor:0.00}; inherited: color {From(colorFromA)}, size {From(sizeFromA)}, fat {From(fatFromA)}, " +
                  $"breast {From(breastFromA)}, dick sizes {From(dickFromA)}, dick type {From(dickTypeFromA)}, balls {From(ballFromA)}" +
                  (jumps != null ? $"; big jumps: {jumps}" : "") +
                  $"\nA: {a}\nB: {b}\nChild: {c}");
        return c;
    }

    // Chance that a group is inherited from the parent with dominance `own` (0.2..0.8).
    public static float InheritChance(byte own, byte other) {
        int total = own + other;
        float chance = total == 0 ? 0.5f : own / (float)total;
        return Mathf.Clamp(chance, minInheritChance, maxInheritChance);
    }

    private static bool PickA(byte dominanceA, byte dominanceB) {
        return Random.Range(0f, 1f) < InheritChance(dominanceA, dominanceB);
    }

    private static byte RandomDominance(float standardDeviationMultiplier) {
        return (byte)Mathf.RoundToInt((float)NextGaussian(DefaultDominance, 24f * standardDeviationMultiplier, 0f, 255f));
    }

    // How different two kobolds are, 0 (identical) to 1 (very different). Every trait group counts equally;
    // a difference of two "natural spreads" counts as fully different.
    public static float GeneticDistance(KoboldGenes a, KoboldGenes b) {
        if (a == null || b == null) {
            return 0f;
        }
        a = a.WithoutBoosts();
        b = b.WithoutBoosts();
        int hueDiff = Mathf.Abs(a.hue - b.hue);
        float hue = Mathf.Min(hueDiff, 256 - hueDiff) / 128f;
        float color = (hue + Diff(a.brightness, b.brightness, 35f) + Diff(a.saturation, b.saturation, 35f)) / 3f;
        float size = Diff(a.baseSize, b.baseSize, 2.5f);
        float fat = Diff(a.fatSize, b.fatSize, 3.2f);
        float breast = Diff(a.breastSize, b.breastSize, 5.5f);
        float dick = (Diff(a.dickSize, b.dickSize, 5.5f) + Diff(a.dickThickness, b.dickThickness, 0.12f)) / 2f;
        float balls = Diff(a.ballSize, b.ballSize, 5.5f);
        float dickType = a.dickEquip == b.dickEquip ? 0f : 1f;
        float species = a.species == b.species ? 0f : 1f;
        return (color + size + fat + breast + dick + balls + dickType + species) / 8f;
    }

    private static float Diff(float x, float y, float spread) {
        return Mathf.Clamp01(Mathf.Abs(x - y) / (2f * spread));
    }

    // Crossing bonus: identical parents mutate at half strength, very different ones at up to 1.5x.
    public static float CrossMutationFactor(float distance) {
        return Mathf.Lerp(cloneMutationFactor, maxCrossMutationFactor, distance);
    }

    // Chance for a big jump on a value with this trend.
    public static float JumpChance(float trend) {
        return baseJumpChance + trendJumpChance * trend * trend;
    }

    public static byte TrendToByte(float trend) {
        return (byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(trend, -1f, 1f) * 127f);
    }

    public static float TrendFromByte(byte value) {
        return Mathf.Clamp((sbyte)value / 127f, -1f, 1f);
    }

    private static float Noise(float standardDeviation) {
        return (float)NextGaussian(0.0, standardDeviation);
    }

    // Mutates every bred value along its trend, and the dominances a little.
    // Spreads match the standard deviations Randomize() uses for fresh kobolds; "typical" is the size above
    // which a value mutates proportionally (a 40 cm dick moves in bigger steps than a 10 cm one).
    // Returns a description of the big jumps, or null.
    private string Mutate(float factor) {
        var jumps = new System.Text.StringBuilder();
        const float none = float.PositiveInfinity;

        hue = (byte)(Mathf.RoundToInt(Mathf.Repeat(MutateValue("hue", hue, ref hueTrend, -none, none, 40f, 0f, factor, jumps), 256f)) % 256);
        brightness = (byte)Mathf.RoundToInt(MutateValue("brightness", brightness, ref brightnessTrend, 0f, 255f, 35f, 0f, factor, jumps));
        saturation = (byte)Mathf.RoundToInt(MutateValue("saturation", saturation, ref saturationTrend, 0f, 255f, 35f, 0f, factor, jumps));
        breastSize = MutateValue("breast", breastSize, ref breastTrend, 0f, none, 5.5f, 10f, factor, jumps);
        dickSize = MutateValue("dick size", dickSize, ref dickTrend, 0f, none, 5.5f, 10f, factor, jumps);
        // dickThickness is a shape ratio the game only uses between 0 and 1 (higher = longer and thinner).
        dickThickness = MutateValue("dick shape", Mathf.Clamp01(dickThickness), ref thicknessTrend, 0f, 1f, 0.12f, 0f, factor, jumps);
        ballSize = MutateValue("balls", ballSize, ref ballTrend, 0f, none, 5.5f, 10f, factor, jumps);
        fatSize = MutateValue("fat", fatSize, ref fatTrend, 0f, none, 3.2f, 3.2f, factor, jumps);
        baseSize = MutateValue("size", baseSize, ref sizeTrend, 1f, none, 2.5f, 20f, factor, jumps);

        colorDominance = MutateDominance(colorDominance, factor);
        sizeDominance = MutateDominance(sizeDominance, factor);
        fatDominance = MutateDominance(fatDominance, factor);
        breastDominance = MutateDominance(breastDominance, factor);
        dickDominance = MutateDominance(dickDominance, factor);
        dickTypeDominance = MutateDominance(dickTypeDominance, factor);
        ballDominance = MutateDominance(ballDominance, factor);
        return jumps.Length > 0 ? jumps.ToString() : null;
    }

    private static float MutateValue(string name, float value, ref float trend, float min, float max, float spread, float typical, float factor, System.Text.StringBuilder jumps) {
        // Big values move in bigger steps, but only with the square root of their size;
        // growing proportionally made big values (and their jumps) explode.
        float step = spread * (typical > 0f ? Mathf.Sqrt(Mathf.Max(1f, value / typical)) : 1f);
        float deviation = baseMutationStrength * factor * step;
        // Near a limit the noise shrinks (both ways), so a value sitting at a limit isn't pushed away from it on its own.
        float headroom = Mathf.Min(value - min, max - value);
        if (deviation > 0f && !float.IsInfinity(headroom)) {
            deviation *= Mathf.Clamp(headroom / deviation, 0.2f, 1f);
        }

        float newTrend = Mathf.Clamp(trend * trendDecay + Noise(trendNoise * factor), -1f, 1f);
        float randomPart = Noise(deviation);
        float jump = 0f;
        if (Random.Range(0f, 1f) < JumpChance(newTrend)) {
            float direction = Mathf.Abs(newTrend) > 0.05f ? Mathf.Sign(newTrend) : (Random.Range(0f, 1f) < 0.5f ? -1f : 1f);
            // Without a real trend a jump is only half as big, so a random jump doesn't throw the trend around as much.
            float trendStrength = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(Mathf.Abs(newTrend) * 2f));
            jump = direction * baseMutationStrength * factor * step * jumpMultiplier * trendStrength * (0.5f + Mathf.Abs((float)RandomGaussian()));
            if (jumps.Length > 0) {
                jumps.Append(", ");
            }
            jumps.Append($"{name} {(jump > 0f ? "+" : "")}{jump:0.00}");
        }
        // Children that happened to move in some direction carry a trend that way, so selecting them selects the trend.
        // Jumps feed in only partly, so one lucky jump doesn't catapult the trend to the maximum.
        trend = Mathf.Clamp(newTrend + trendMomentum * (randomPart + jump * jumpTrendFeed) / step, -1f, 1f);
        return SoftLimit(value, newTrend * trendShift * step + randomPart + jump, min, max);
    }

    // Applies a change, but slows it down smoothly as it approaches a limit instead of cutting it off there
    // (cutting off would push values sitting at a limit away from it every generation).
    private static float SoftLimit(float value, float delta, float min, float max) {
        if (delta < 0f && !float.IsInfinity(min)) {
            float room = Mathf.Max(value - min, 0f);
            delta = room <= 0f ? 0f : -room * (1f - Mathf.Exp(delta / room));
        } else if (delta > 0f && !float.IsInfinity(max)) {
            float room = Mathf.Max(max - value, 0f);
            delta = room <= 0f ? 0f : room * (1f - Mathf.Exp(-delta / room));
        }
        return Mathf.Clamp(value + delta, min, max);
    }

    // Small noise plus a slow pull back to neutral, so dominance only stays high where you breed for it.
    private static byte MutateDominance(byte dominance, float factor) {
        float value = dominance + (DefaultDominance - dominance) * dominancePull + Noise(dominanceMutation * factor);
        return (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0f, 255f));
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
        rootNode["colorDominance"] = (int)colorDominance;
        rootNode["sizeDominance"] = (int)sizeDominance;
        rootNode["fatDominance"] = (int)fatDominance;
        rootNode["breastDominance"] = (int)breastDominance;
        rootNode["dickDominance"] = (int)dickDominance;
        rootNode["dickTypeDominance"] = (int)dickTypeDominance;
        rootNode["ballDominance"] = (int)ballDominance;
        rootNode["hueTrend"] = hueTrend;
        rootNode["brightnessTrend"] = brightnessTrend;
        rootNode["saturationTrend"] = saturationTrend;
        rootNode["breastTrend"] = breastTrend;
        rootNode["dickTrend"] = dickTrend;
        rootNode["thicknessTrend"] = thicknessTrend;
        rootNode["ballTrend"] = ballTrend;
        rootNode["sizeTrend"] = sizeTrend;
        rootNode["fatTrend"] = fatTrend;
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
        // Saves from before dominance existed load as neutral.
        colorDominance = LoadDominance(rootNode, "colorDominance");
        sizeDominance = LoadDominance(rootNode, "sizeDominance");
        fatDominance = LoadDominance(rootNode, "fatDominance");
        breastDominance = LoadDominance(rootNode, "breastDominance");
        dickDominance = LoadDominance(rootNode, "dickDominance");
        dickTypeDominance = LoadDominance(rootNode, "dickTypeDominance");
        // Balls used to share the dick dominance, so saves from before the split keep that value.
        ballDominance = rootNode.HasKey("ballDominance") ? LoadDominance(rootNode, "ballDominance") : dickDominance;
        // Saves from before trends existed load without trend.
        hueTrend = LoadTrend(rootNode, "hueTrend");
        brightnessTrend = LoadTrend(rootNode, "brightnessTrend");
        saturationTrend = LoadTrend(rootNode, "saturationTrend");
        breastTrend = LoadTrend(rootNode, "breastTrend");
        dickTrend = LoadTrend(rootNode, "dickTrend");
        thicknessTrend = LoadTrend(rootNode, "thicknessTrend");
        ballTrend = LoadTrend(rootNode, "ballTrend");
        sizeTrend = LoadTrend(rootNode, "sizeTrend");
        fatTrend = LoadTrend(rootNode, "fatTrend");
        // Saves from before boosts existed: everything counts as bred.
        breastBoost = rootNode["breastBoost"].AsFloat;
        dickBoost = rootNode["dickBoost"].AsFloat;
        thicknessBoost = rootNode["thicknessBoost"].AsFloat;
        ballBoost = rootNode["ballBoost"].AsFloat;
        sizeBoost = rootNode["sizeBoost"].AsFloat;
    }

    private static byte LoadDominance(JSONNode rootNode, string key) {
        return rootNode.HasKey(key) ? (byte)Mathf.Clamp(rootNode[key].AsInt, 0, 255) : DefaultDominance;
    }

    private static float LoadTrend(JSONNode rootNode, string key) {
        return rootNode.HasKey(key) ? Mathf.Clamp(rootNode[key].AsFloat, -1f, 1f) : 0f;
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
           dominance (color/size/fat/breast/dick sizes/dick type/balls): {colorDominance}/{sizeDominance}/{fatDominance}/{breastDominance}/{dickDominance}/{dickTypeDominance}/{ballDominance}
           trends (breast/dick length/dick thickness/balls/size/fat/hue/brightness/saturation): {breastTrend:0.00}/{dickTrend:0.00}/{thicknessTrend:0.00}/{ballTrend:0.00}/{sizeTrend:0.00}/{fatTrend:0.00}/{hueTrend:0.00}/{brightnessTrend:0.00}/{saturationTrend:0.00}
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

