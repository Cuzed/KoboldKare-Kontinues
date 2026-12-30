using System;
using System.Collections.Generic;
using System.Text;
using Photon.Pun;
using UnityEngine;

// KoboldKare Kontinues: /testmode for fast breeding tests.
// Turning it on buys every construction contract for free, opens every star door and makes
// each plant growth stage take seconds instead of 30. Turning it off only restores the growth time;
// whatever was unlocked stays unlocked, so use a separate save for testing.
// While it is on, a performance log runs (PerfLog).
[Serializable]
public class CommandTestMode : Command {
    public const float testGrowSeconds = 2f;
    public const float normalGrowSeconds = 30f;

    public static bool enabled { get; private set; }

    public static float GetPlantGrowSeconds() => enabled ? testGrowSeconds : normalGrowSeconds;

    public override string GetArg0() => "/testmode";

    public override void Execute(StringBuilder output, Kobold k, string[] args) {
        base.Execute(output, k, args);
        if (!CheatsProcessor.GetCheatsEnabled()) {
            throw new CheatsProcessor.CommandException("Cheats are not enabled, use `/cheats 1` to enable cheats.");
        }
        if (!PhotonNetwork.IsMasterClient) {
            throw new CheatsProcessor.CommandException("Only the host can toggle test mode.");
        }

        bool newState = !enabled;
        if (args.Length == 2) {
            switch (args[1].ToLowerInvariant()) {
                case "1": case "on": newState = true; break;
                case "0": case "off": newState = false; break;
                default: throw new CheatsProcessor.CommandException("Usage: /testmode [on|off]");
            }
        } else if (args.Length != 1) {
            throw new CheatsProcessor.CommandException("Usage: /testmode [on|off]");
        }

        enabled = newState;
        // While test mode is on, a performance log runs (see PerfLog).
        PerfLog.SetRunning(enabled);
        if (!enabled) {
            output.AppendLine($"Test mode off. Plants grow in {normalGrowSeconds:0}s per stage again (unlocks stay). Performance log stopped.");
            return;
        }
        output.AppendLine($"Performance log: {PerfLog.FilePath}");

        int contracts = 0;
        foreach (var contract in UnityEngine.Object.FindObjectsOfType<ConstructionContract>()) {
            if (contract.IsBought()) {
                continue;
            }
            contract.photonView.RPC(nameof(GenericUsable.RPCUse), RpcTarget.All);
            contracts++;
        }

        int doors = 0;
        foreach (var door in UnityEngine.Object.FindObjectsOfType<StarDoor>()) {
            door.photonView.RPC(nameof(GenericUsable.RPCUse), RpcTarget.All);
            doors++;
        }

        output.AppendLine($"Test mode on. Plants grow in {testGrowSeconds:0}s per stage. " +
                          $"Unlocked {contracts} construction contract(s) and opened {doors} star door(s).");
    }

    public override IEnumerable<AutocompleteResult> Autocomplete(int argumentIndex, string[] arguments, string text) {
        if (!CheatsProcessor.GetCheatsEnabled() || argumentIndex != 1) {
            yield break;
        }
        foreach (var option in new[] { "on", "off" }) {
            if (option.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                yield return new(option);
            }
        }
    }
}
