using System.Collections.Generic;
using PenetrationTech;

// KoboldKare Kontinues: who is inside whom right now. Kobolds register themselves (Kobold.OnEnable / OnDisable).
// A "partner" is a kobold connected dick-in-hole, either way round. Only kobold dicks count, not toys or machines.
public static class KoboldContacts {
    private static readonly List<Kobold> kobolds = new List<Kobold>();
    public static IReadOnlyList<Kobold> All => kobolds;

    public static void Register(Kobold k) {
        if (k != null && !kobolds.Contains(k)) {
            kobolds.Add(k);
        }
    }

    public static void Unregister(Kobold k) {
        kobolds.Remove(k);
    }

    // A dick of `a` is inside a hole of `b`.
    public static bool IsPenetrating(Kobold a, Kobold b) {
        foreach (var set in a.activeDicks) {
            if (set.inside && set.dick != null && set.dick.TryGetPenetrable(out Penetrable hole) &&
                hole != null && hole.GetComponentInParent<Kobold>() == b) {
                return true;
            }
        }
        return false;
    }

    // A dick of `a` is inside the vagina or anus of `b`, not just the mouth.
    public static bool IsPenetratingHips(Kobold a, Kobold b) {
        foreach (var set in b.penetratables) {
            if (BellyStream.KindOf(set) == BellyStream.Hole.Mouth || set.penetratable == null) {
                continue;
            }
            foreach (var dickSet in a.activeDicks) {
                if (dickSet.inside && dickSet.dick != null && dickSet.dick.TryGetPenetrable(out Penetrable hole) &&
                    hole == set.penetratable) {
                    return true;
                }
            }
        }
        return false;
    }

    // A kobold's dick is inside this hole.
    public static bool IsPlugged(Penetrable hole) {
        if (hole == null) {
            return false;
        }
        foreach (Kobold k in kobolds) {
            if (k == null) {
                continue;
            }
            foreach (var set in k.activeDicks) {
                if (set.inside && set.dick != null && set.dick.TryGetPenetrable(out Penetrable inside) && inside == hole) {
                    return true;
                }
            }
        }
        return false;
    }

    // Some other kobold's dick is inside one of `k`'s holes.
    public static bool IsPenetrated(Kobold k) {
        foreach (Kobold other in kobolds) {
            if (other != null && other != k && IsPenetrating(other, k)) {
                return true;
            }
        }
        return false;
    }

    // Everyone `k` is having sex with right now, either way round. A new list.
    public static List<Kobold> GetPartners(Kobold k) {
        var partners = new List<Kobold>();
        foreach (Kobold other in kobolds) {
            if (other != null && other != k && (IsPenetrating(k, other) || IsPenetrating(other, k))) {
                partners.Add(other);
            }
        }
        return partners;
    }

    // Index of `hole` in k.penetratables, or -1.
    public static int HoleIndex(Kobold k, Penetrable hole) {
        for (int i = 0; i < k.penetratables.Count; i++) {
            if (k.penetratables[i].penetratable == hole) {
                return i;
            }
        }
        return -1;
    }
}
