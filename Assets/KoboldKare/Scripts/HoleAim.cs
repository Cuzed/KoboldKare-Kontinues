using PenetrationTech;
using UnityEngine;

// KoboldKare Kontinues: aiming with the crosshair. The dicks of the kobold you control go for the hole nearest to
// the spot on the body you look at. A hole that opens away from you counts as a bit further off, so looking at a
// kobold from the front gets the vagina, from behind the anus, even though both lie close together.
// Look at nothing near a hole and the dicks pick the hole they point at, like everyone else.
// Penetrator.SeekHole asks this through Penetrator.aimScore.
public static class HoleAim {
    private const float aimRadius = 0.35f;        // metres from the looked-at spot a hole may be
    private const float facingAwayPenalty = 0.3f; // metres added for a hole that opens straight away from you
    private const float maxDistance = 10f;

    private static int checkedFrame = -1;
    private static bool hasSpot;
    private static Vector3 spot;
    private static Vector3 viewForward;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register() {
        Penetrator.aimScore = AimScore;
    }

    private static float AimScore(Penetrator penetrator, Penetrable hole) {
        if (!PlayerPossession.TryGetPlayerInstance(out PlayerPossession player) || player.kobold == null) {
            return float.NaN;
        }
        if (!IsDickOf(player.kobold, penetrator) || !FindSpot(player.kobold)) {
            return float.NaN;
        }
        float distance = Vector3.Distance(hole.GetPath().GetPositionFromT(0f), spot);
        if (distance > aimRadius) {
            return float.NaN;
        }
        // The hole's path goes into the body: along the view means it opens towards you.
        float towards = Vector3.Dot(hole.GetPath().GetVelocityFromT(0f).normalized, viewForward);
        return distance + (1f - towards) * 0.5f * facingAwayPenalty;
    }

    // The spot under the crosshair on anything but your own kobold, once per frame.
    private static bool FindSpot(Kobold self) {
        if (checkedFrame == Time.frameCount) {
            return hasSpot;
        }
        checkedFrame = Time.frameCount;
        hasSpot = false;
        Camera cam = Camera.main;
        if (cam == null) {
            return false;
        }
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        viewForward = ray.direction;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in hits) {
            if (hit.distance >= nearest || hit.collider.GetComponentInParent<Kobold>() == self) {
                continue;
            }
            nearest = hit.distance;
            spot = hit.point;
            hasSpot = true;
        }
        return hasSpot;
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
