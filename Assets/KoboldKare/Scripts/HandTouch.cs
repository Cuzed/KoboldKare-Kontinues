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
// Dicks have no colliders, so the mouse ray can't hit them: a dick counts as touched when the ray passes close to its
// centre line (the path PenetrationTech keeps for it), and the hand is put there (TryFindDick). The breasts are
// found from where the ray hits the body (near a nipple).
public class Rubbing {
    private const float sendEvery = 0.2f;          // seconds
    private const float dickRadius = 0.07f;        // how close to a dick's centre line counts (size 1, normal dick)
    private const float nippleRadius = 0.12f;      // how close to a nipple counts as the breasts, grows with them
    private const int dickSamples = 10;            // the centre line is checked in this many pieces

    private Transform lastAnchor;
    private Vector3 lastLocalPoint;
    private Kobold rubbed;
    private TouchedPart rubbedPart;
    private float meters;
    private float timer;

    // A dick of another kobold that the ray passes close to, nearer than maxDistance; where the ray meets its surface
    // and which way that surface faces, for the hand.
    public bool TryFindDick(Ray ray, float maxDistance, Kobold self, out Kobold owner, out Transform dickTransform,
        out Vector3 point, out Vector3 normal) {
        owner = null;
        dickTransform = null;
        point = default;
        normal = -ray.direction;
        float best = maxDistance;
        foreach (Kobold k in KoboldContacts.All) {
            if (k == null || k == self) {
                continue;
            }
            float scale = Mathf.Max(k.transform.lossyScale.x, 0.1f);
            float radius = dickRadius * scale * Kobold.DickInflaterSize(k.ShownDickSize);
            foreach (var dick in k.activeDicks) {
                if (dick.dick == null) {
                    continue;
                }
                var path = dick.dick.GetPath();
                float length = dick.dick.GetWorldLength();
                Vector3 previous = path.GetPositionFromDistance(0f);
                for (int i = 1; i <= dickSamples; i++) {
                    Vector3 next = path.GetPositionFromDistance(length * i / dickSamples);
                    float along = ClosestOnRay(ray, previous, next, out Vector3 onRay, out Vector3 onDick);
                    float off = Vector3.Distance(onRay, onDick);
                    if (along > 0f && along < best && off < radius) {
                        // Back along the ray to where it enters the dick (treated as a tube of `radius`).
                        Vector3 surface = onRay - ray.direction * Mathf.Sqrt(radius * radius - off * off);
                        best = along;
                        owner = k;
                        dickTransform = dick.dick.transform;
                        point = surface;
                        Vector3 outward = surface - ClosestOnSegment(previous, next, surface);
                        normal = outward.sqrMagnitude > 1e-8f ? outward.normalized : -ray.direction;
                    }
                    previous = next;
                }
            }
        }
        return owner != null;
    }

    // Every frame the hand is on a dick (from TryFindDick).
    public void TouchDick(Kobold k, Transform dick, Vector3 point) {
        Touch(k, TouchedPart.Dick, dick, point);
    }

    // Every frame the hand is on something else; counts if that is a kobold's breasts.
    public void Touch(RaycastHit hit) {
        Kobold k = hit.collider.GetComponentInParent<Kobold>();
        if (k == null || !NearNipple(k, hit.point)) {
            Release();
            return;
        }
        Touch(k, TouchedPart.Breasts, hit.collider.transform, hit.point);
    }

    private void Touch(Kobold k, TouchedPart part, Transform anchor, Vector3 point) {
        if (k != rubbed || part != rubbedPart) {
            Send();
            rubbed = k;
            rubbedPart = part;
            lastAnchor = null;
        }
        // How far the hand moved over the body since the last frame (the spot it was on moves with the body).
        if (lastAnchor == anchor) {
            float scale = Mathf.Max(k.transform.lossyScale.x, 0.1f);
            meters += Vector3.Distance(anchor.TransformPoint(lastLocalPoint), point) / scale;
        }
        lastAnchor = anchor;
        lastLocalPoint = anchor.InverseTransformPoint(point);

        timer += Time.deltaTime;
        if (timer >= sendEvery) {
            Send();
        }
    }

    // The hand is off (nothing under it, shift let go, or grabbing).
    public void Release() {
        Send();
        rubbed = null;
        lastAnchor = null;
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

    private static bool NearNipple(Kobold k, Vector3 point) {
        IReadOnlyList<Transform> nipples = k.Lactator.Nipples;
        float breasts = k.ShownBreastSize;
        if (nipples == null || breasts <= 1f) {
            return false;
        }
        float scale = Mathf.Max(k.transform.lossyScale.x, 0.1f);
        float radius = nippleRadius * scale * (1f + Mathf.Sqrt(breasts) / 5f);
        foreach (Transform nipple in nipples) {
            if (nipple != null && Vector3.Distance(nipple.position, point) < radius) {
                return true;
            }
        }
        return false;
    }

    private static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 p) {
        Vector3 ab = b - a;
        float s = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return a + ab * s;
    }

    // Closest points of the ray and the segment a-b; returns how far along the ray that is.
    private static float ClosestOnRay(Ray ray, Vector3 a, Vector3 b, out Vector3 onRay, out Vector3 onSegment) {
        Vector3 d1 = ray.direction, d2 = b - a, r = ray.origin - a;
        float aa = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
        float c = Vector3.Dot(d1, r), bb = Vector3.Dot(d1, d2);
        float denom = aa * e - bb * bb;
        float s = e > 1e-6f && denom > 1e-6f ? Mathf.Clamp01((aa * f - bb * c) / denom) : 0f;   // along the segment
        float t = (bb * s - c) / Mathf.Max(aa, 1e-6f);                                          // along the ray
        onSegment = a + d2 * s;
        onRay = ray.origin + d1 * t;
        return t;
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
