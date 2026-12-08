using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[System.Serializable]
public class YogurtConsumption : ReagentConsumptionEvent {
    // KoboldKare Kontinues: the serialized value (20 in the asset) is no longer used; the cap is adjustable
    // with /yogurt and remembered between sessions.
#pragma warning disable 0414
    [SerializeField] private float maxPerGeneration = 30f;
#pragma warning restore 0414

    public const float defaultMaxPerKobold = 40f;
    private const string maxPref = "KontinuesYogurtMaxPerKobold";
    // How much a single kobold can raise its metabolism with yogurt over its life.
    public static float MaxPerKobold {
        get => PlayerPrefs.GetFloat(maxPref, defaultMaxPerKobold);
        set => PlayerPrefs.SetFloat(maxPref, Mathf.Max(0f, value));
    }

    public override void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed,
        ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        float allowedMix = Mathf.Max(MaxPerKobold - reagentMemory.GetVolumeOf(scriptableReagent), 0f);
        float mixAmount = Mathf.Min(amountProcessed, allowedMix);
        reagentMemory.AddMix(scriptableReagent.GetReagent(mixAmount));
        genes.metabolizeCapacitySize += mixAmount;
        amountProcessed = mixAmount;
        base.OnConsume(k, scriptableReagent, ref amountProcessed, ref reagentMemory, ref addBack, ref genes, ref energy);
    }
}
