using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ReagentConsumptionEvent {
    // KoboldKare Kontinues: energy from food and drinks is multiplied by this (default 2x the original game).
    // Adjustable with /foodenergy, remembered between sessions.
    public const float defaultEnergyMultiplier = 2f;
    private const string energyMultiplierPref = "KontinuesFoodEnergyMultiplier";
    public static float EnergyMultiplier {
        get => PlayerPrefs.GetFloat(energyMultiplierPref, defaultEnergyMultiplier);
        set => PlayerPrefs.SetFloat(energyMultiplierPref, Mathf.Max(0f, value));
    }

    public virtual void OnConsume(Kobold k, ScriptableReagent scriptableReagent, ref float amountProcessed, ref ReagentContents reagentMemory, ref ReagentContents addBack, ref KoboldGenes genes, ref float energy) {
        energy += amountProcessed * scriptableReagent.GetCalories() * EnergyMultiplier;
    }

    public virtual void OnValidate() {
    }
}
