using Naelstrof.Mozzarella;
using UnityEngine;

// KoboldKare Kontinues: cum running out of a kobold's belly. Takes cum out of the belly (owner only, the belly is
// synced from there) and shows a short stream out of the hole it lays eggs from (every client, looks only).
// Used by the Overflow keyword and by males (MaleBelly).
public static class BellyStream {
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

    // A short stream of about `volume` out of the first usable hole that lays eggs (vagina, else anus).
    public static void Show(Kobold k, float volume) {
        if (!ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        foreach (var hole in k.penetratables) {
            if (hole.penetratable == null || !hole.canLayEgg || !hole.penetratable.gameObject.activeInHierarchy) {
                continue;
            }
            if (!MozzarellaPool.instance.TryInstantiate(out Mozzarella stream)) {
                return;
            }
            var path = hole.penetratable.GetPath();
            Vector3 outward = -path.GetVelocityFromT(0f).normalized;
            stream.transform.SetPositionAndRotation(path.GetPositionFromT(0f), Quaternion.LookRotation(outward, Vector3.up));
            ReagentContents look = new ReagentContents();
            look.AddMix(cum.GetReagent(1f));
            stream.SetLineColor(look.GetColor());
            stream.SetVolumeMultiplier(volume);
            return;
        }
    }
}
