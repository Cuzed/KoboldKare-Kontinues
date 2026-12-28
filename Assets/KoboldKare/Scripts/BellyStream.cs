using Naelstrof.Mozzarella;
using UnityEngine;

// KoboldKare Kontinues: cum running out of a kobold (see BellyFlow). Finds a kobold's holes, takes cum out of the
// belly (owner only, the belly is synced from there) and shows a short stream out of a hole (every client, looks only).
public static class BellyStream {
    public enum Hole { Vagina, Anus, Mouth }

    // Which hole a penetrable set is, from its flags on the kobold prefab.
    public static Hole KindOf(Kobold.PenetrableSet set) {
        if (set.isFemaleExclusiveAnatomy) {
            return Hole.Vagina;
        }
        return set.canLayEgg ? Hole.Anus : Hole.Mouth;
    }

    public static bool IsUsable(Kobold.PenetrableSet set) {
        return set != null && set.penetratable != null && set.penetratable.gameObject.activeInHierarchy;
    }

    // The kobold's hole of this kind, or null if it has none it can use (a male's vagina).
    public static Kobold.PenetrableSet Find(Kobold k, Hole kind) {
        foreach (var set in k.penetratables) {
            if (IsUsable(set) && KindOf(set) == kind) {
                return set;
            }
        }
        return null;
    }

    // Takes up to `volume` of cum out of the belly. Only on the owner.
    public static void Drain(Kobold k, float volume) {
        GenericReagentContainer belly = k.bellyContainer;
        if (!k.photonView.IsMine || belly == null || volume <= 0f || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float inBelly = belly.GetVolumeOf(cum);
        belly.OverrideReagent(cum, Mathf.Max(inBelly - volume, 0f));
        belly.OnReagentContentsChanged(GenericReagentContainer.InjectType.Metabolize);
    }

    // A short stream of about `volume` of cum out of `hole`.
    public static void Show(Kobold.PenetrableSet hole, float volume) {
        if (!IsUsable(hole) || volume <= 0f || !ReagentDatabase.TryGetAsset("Cum", out var cum) ||
            !MozzarellaPool.instance.TryInstantiate(out Mozzarella stream)) {
            return;
        }
        var path = hole.penetratable.GetPath();
        Vector3 outward = -path.GetVelocityFromT(0f).normalized;
        stream.transform.SetPositionAndRotation(path.GetPositionFromT(0f), Quaternion.LookRotation(outward, Vector3.up));
        ReagentContents look = new ReagentContents();
        look.AddMix(cum.GetReagent(1f));
        stream.SetLineColor(look.GetColor());
        stream.SetVolumeMultiplier(volume);
    }
}
