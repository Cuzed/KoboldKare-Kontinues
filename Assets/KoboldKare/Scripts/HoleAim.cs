using PenetrationTech;
using UnityEngine;

// KoboldKare Kontinues: aiming with the crosshair. The dicks of the kobold you control go for the hole you look at
// (within a few degrees of the crosshair); look elsewhere and they pick the hole they point at, like everyone else.
// Penetrator.SeekHole asks this through Penetrator.aimAngle.
public static class HoleAim {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register() {
        Penetrator.aimAngle = AimAngle;
    }

    private static float AimAngle(Penetrator penetrator, Vector3 holePosition) {
        if (!PlayerPossession.TryGetPlayerInstance(out PlayerPossession player) || player.kobold == null) {
            return float.NaN;
        }
        if (!IsDickOf(player.kobold, penetrator)) {
            return float.NaN;
        }
        Camera cam = Camera.main;
        if (cam == null) {
            return float.NaN;
        }
        Transform view = cam.transform;
        return Vector3.Angle(view.forward, holePosition - view.position);
    }

    private static bool IsDickOf(Kobold kobold, Penetrator penetrator) {
        foreach (var dickSet in kobold.activeDicks) {
            if (dickSet.dick == penetrator) {
                return true;
            }
        }
        return false;
    }
}
