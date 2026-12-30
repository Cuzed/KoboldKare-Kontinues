using UnityEngine;

// KoboldKare Kontinues: drunk precum (see Precum) goes into the metabolism and makes the kobold more arousable while
// it is in there: every unit makes the cum bar rise 5 % faster, without a cap (only the metabolism's size limits how
// much fits). Like the body juices it empties out of the metabolism again over time (TemporaryBodyEffects), and the
// bonus with it. Shown in the gene view.
[System.Serializable]
public class PrecumConsumption : ReagentConsumptionMetabolize {
    public const float bonusPerUnit = 0.05f;

    // How much faster the cum bar rises right now: 0.4 = 40 % faster.
    public static float ArousalBonus(Kobold k) {
        if (k == null || k.metabolizedContents == null || !ReagentDatabase.TryGetAsset(Precum.reagentName, out var precum)) {
            return 0f;
        }
        float units = k.metabolizedContents.GetVolumeOf((byte)ReagentDatabase.GetID(precum));
        return units * bonusPerUnit;
    }
}
