using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

// KoboldKare Kontinues: the shift hand (PrecisionGrabber's preview hand) can rub kobolds.
// - Rubbing a dick: stimulation and a harder dick, like thrusting.
// - Rubbing the breasts: a little stimulation, and every bit of rubbing squeezes out a spurt of milk (a twelfth of a
//   milking, filling what it hits). Like the milking table, a milking's worth of spurts costs one energy; without
//   energy nothing comes.
// Rubbing is moving the hand over the same spot of a kobold (move the mouse while holding shift). Only the player
// sees their hand, so the rubbing is measured on their client (Rubbing) and sent a few times a second to the kobold's
// owner (Kobold.RubRPC), who applies it (TouchReceiver).
public enum TouchedPart : byte { Dick, Breasts }

// On the player's client: what the hand is rubbing right now.
public class Rubbing {
    private const float sendEvery = 0.2f;          // seconds
    private const float dickRadius = 0.12f;        // how close to a dick's centre line counts as the dick (size 1)
    private const float nippleRadius = 0.12f;      // how close to a nipple counts as the breasts, grows with them

    private Collider lastCollider;
    private Vector3 lastLocalPoint;
    private Kobold rubbed;
    private TouchedPart rubbedPart;
    private float meters;
    private float timer;

    // Every frame the hand is on something.
    public void Touch(RaycastHit hit) {
        Kobold k = hit.collider.GetComponentInParent<Kobold>();
        if (k == null || !TryFindPart(k, hit.point, out TouchedPart part)) {
            Release();
            return;
        }
        if (k != rubbed || part != rubbedPart) {
            Send();
            rubbed = k;
            rubbedPart = part;
            lastCollider = null;
        }
        // How far the hand moved over the body since the last frame (the point it was on moves with the body).
        if (lastCollider == hit.collider) {
            float scale = Mathf.Max(k.transform.lossyScale.x, 0.1f);
            meters += Vector3.Distance(hit.collider.transform.TransformPoint(lastLocalPoint), hit.point) / scale;
        }
        lastCollider = hit.collider;
        lastLocalPoint = hit.collider.transform.InverseTransformPoint(hit.point);

        timer += Time.deltaTime;
        if (timer >= sendEvery) {
            Send();
        }
    }

    // The hand is off (nothing under it, shift let go, or grabbing).
    public void Release() {
        Send();
        rubbed = null;
        lastCollider = null;
    }

    private void Send() {
        timer = 0f;
        if (rubbed != null && meters > 0.001f) {
            Player owner = rubbed.photonView.Owner;
            if (owner != null) {
                rubbed.photonView.RPC(nameof(Kobold.RubRPC), owner, (byte)rubbedPart, meters);
            } else {
                rubbed.photonView.RPC(nameof(Kobold.RubRPC), RpcTarget.MasterClient, (byte)rubbedPart, meters);
            }
        }
        meters = 0f;
    }

    private static bool TryFindPart(Kobold k, Vector3 point, out TouchedPart part) {
        float scale = Mathf.Max(k.transform.lossyScale.x, 0.1f);
        foreach (var dick in k.activeDicks) {
            if (dick.dick != null && DistanceToDick(dick.dick, point) < dickRadius * scale) {
                part = TouchedPart.Dick;
                return true;
            }
        }
        IReadOnlyList<Transform> nipples = k.Lactator.Nipples;
        float breasts = k.ShownBreastSize;
        if (nipples != null && breasts > 1f) {
            float radius = nippleRadius * scale * (1f + Mathf.Sqrt(breasts) / 5f);
            foreach (Transform nipple in nipples) {
                if (nipple != null && Vector3.Distance(nipple.position, point) < radius) {
                    part = TouchedPart.Breasts;
                    return true;
                }
            }
        }
        part = default;
        return false;
    }

    // Distance from the dick's centre line, sampled along it.
    private static float DistanceToDick(PenetrationTech.Penetrator dick, Vector3 point) {
        var path = dick.GetPath();
        float length = dick.GetWorldLength();
        float closest = float.MaxValue;
        const int samples = 8;
        for (int i = 0; i <= samples; i++) {
            Vector3 onDick = path.GetPositionFromDistance(length * i / samples);
            closest = Mathf.Min(closest, Vector3.Distance(onDick, point));
        }
        return closest;
    }
}

// On the rubbed kobold's owner: applies the rubbing (Kobold.RubRPC).
public class TouchReceiver {
    private const float dickStimulationPerMeter = 1.5f;
    private const float dickErectionPerMeter = 0.3f;
    private const float breastStimulationPerMeter = 0.3f;
    private const float metersPerSpurt = 0.4f;         // this much rubbing squeezes out one spurt

    private float towardsSpurt;
    private int spurtsPaidFor;   // spurts left from the last energy spent

    public void Rubbed(Kobold k, TouchedPart part, float meters) {
        meters = Mathf.Clamp(meters, 0f, 5f);   // a lag spike is no long rub
        switch (part) {
            case TouchedPart.Dick:
                if (k.activeDicks.Count > 0) {
                    k.PumpUpDick(meters * dickErectionPerMeter);
                    k.AddStimulation(meters * dickStimulationPerMeter);
                }
                break;
            case TouchedPart.Breasts:
                k.AddStimulation(meters * breastStimulationPerMeter);
                towardsSpurt += meters;
                while (towardsSpurt >= metersPerSpurt) {
                    towardsSpurt -= metersPerSpurt;
                    if (!PayForSpurt(k)) {
                        towardsSpurt = 0f;
                        break;
                    }
                    k.photonView.RPC(nameof(Kobold.MilkSpurtRPC), RpcTarget.All);
                }
                break;
        }
    }

    private bool PayForSpurt(Kobold k) {
        if (spurtsPaidFor <= 0) {
            if (!k.TryConsumeEnergy(1)) {
                return false;
            }
            spurtsPaidFor = MilkLactator.PulsesPerMilking;
        }
        spurtsPaidFor--;
        return true;
    }
}
