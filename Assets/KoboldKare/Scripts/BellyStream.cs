using Naelstrof.Mozzarella;
using NetStack.Serialization;
using Photon.Pun;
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
        float left = Mathf.Max(inBelly - volume, 0f);
        belly.OverrideReagent(cum, left);
        float kept = inBelly > 0f ? left / inBelly : 0f;
        k.KeepOwnCumShare(kept);
        k.fathers.KeepCumShare(kept);
        belly.OnReagentContentsChanged(GenericReagentContainer.InjectType.Metabolize);
    }

    // A short stream of about `volume` of cum out of `hole` (looks only).
    public static void Show(Kobold.PenetrableSet hole, float volume) {
        if (ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            Start(hole, cum, volume);
        }
    }

    // A thick drop of about `volume` of cum that slides out of `hole` and falls (looks only; Thick cum).
    public static void Drop(Kobold.PenetrableSet hole, float volume) {
        if (!ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        Mozzarella drop = Start(hole, cum, volume);
        if (drop != null) {
            drop.SetEmitDuration(dropSeconds);
            drop.SetVelocityScale(dropSpeed);
        }
    }
    private const float dropSeconds = 0.15f;   // comes out this quickly, so it falls as one blob
    private const float dropSpeed = 0.15f;     // and barely leaves the hole

    // A short stream of `volume` of `reagentName` out of `hole` that also fills what it hits (buckets, other kobolds),
    // like milk from the nipples. Call on every client; only the owner of `k` fills containers.
    public static void Spray(Kobold k, Kobold.PenetrableSet hole, string reagentName, float volume) {
        if (!ReagentDatabase.TryGetAsset(reagentName, out var reagent)) {
            return;
        }
        Mozzarella stream = Start(hole, reagent, volume);
        if (stream != null) {
            FillOnHit(stream, k, reagent, volume);
        }
    }

    // Like Drop, but of `reagentName`, and it fills what it hits (Precum). Call on every client. Longer `seconds` make a
    // slow trickle instead of one drop; `fill` (if given) is how much it fills, `volume` how thick it looks.
    public static void Drip(Kobold k, Kobold.PenetrableSet hole, string reagentName, float volume,
            float seconds = dropSeconds, float fill = -1f) {
        if (!ReagentDatabase.TryGetAsset(reagentName, out var reagent)) {
            return;
        }
        Mozzarella drop = Start(hole, reagent, volume);
        if (drop != null) {
            drop.SetEmitDuration(seconds);
            drop.SetVelocityScale(dropSpeed);
            FillOnHit(drop, k, reagent, fill >= 0f ? fill : volume);
        }
    }

    // Whatever `stream` hits (buckets, other kobolds, not `k` itself) gets up to `volume` of `reagent`, a tenth of
    // what is left per hit. Only the owner of `k` fills, the others just see the stream.
    public static void FillOnHit(Mozzarella stream, Kobold k, ScriptableReagent reagent, float volume) {
        ReagentContents alloc = new ReagentContents();
        alloc.AddMix(reagent.GetReagent(volume));
        stream.hitCallback += (hit, startPos, dir, length, hitVolume) => {
            if (k == null || !k.photonView.IsMine || alloc.volume <= 0f) {
                return;
            }
            GenericReagentContainer container = hit.collider.GetComponentInParent<GenericReagentContainer>();
            if (container == null || container == k.bellyContainer) {
                return;
            }
            BitBuffer buffer = new BitBuffer(4);
            buffer.AddReagentContents(alloc.Spill(alloc.volume * 0.1f));
            container.photonView.RPC(nameof(GenericReagentContainer.AddMixRPC), RpcTarget.All, buffer,
                k.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Spray);
        };
    }

    private static Mozzarella Start(Kobold.PenetrableSet hole, ScriptableReagent reagent, float volume) {
        if (!IsUsable(hole) || volume <= 0f || !MozzarellaPool.instance.TryInstantiate(out Mozzarella stream)) {
            return null;
        }
        var path = hole.penetratable.GetPath();
        Vector3 outward = -path.GetVelocityFromT(0f).normalized;
        stream.transform.SetPositionAndRotation(path.GetPositionFromT(0f), Quaternion.LookRotation(outward, Vector3.up));
        ReagentContents look = new ReagentContents();
        look.AddMix(reagent.GetReagent(1f));
        stream.SetLineColor(look.GetColor());
        stream.SetVolumeMultiplier(volume);
        return stream;
    }
}
