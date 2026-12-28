using Naelstrof.Mozzarella;
using UnityEngine;

// Overflow: once its belly is (nearly) full, cum runs back out of it in a visible stream instead of just stopping.
public class OverflowKeyword : KeywordBase {
    private const float fullShare = 0.95f;       // starts leaking from this share of the stomach
    private const float leakPerSecond = 2f;      // cum units leaving the belly per second
    private const float leakInterval = 0.25f;    // the belly is changed this often (owner)
    private const float streamInterval = 0.4f;   // a new stream is shown this often (every client)

    public override KoboldKeyword Id => KoboldKeyword.Overflow;
    public override string Name => "Overflow";
    public override string Description => "a full belly runs over";
    public override string Color => "#E8F4FF";
    public override KoboldGenes.Trait? BoostTrait => KoboldGenes.Trait.Stomach;
    public override int BoostTier => 1;

    private float leakTimer;
    private float streamTimer;

    public override void Tick(float dt) {
        GenericReagentContainer belly = Self.bellyContainer;
        if (belly == null || belly.maxVolume <= 0f || !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float cumInBelly = belly.GetVolumeOf(cum);
        if (cumInBelly < 0.01f || belly.volume < belly.maxVolume * fullShare) {
            leakTimer = 0f;
            return;
        }
        // The belly is synced from the owner, so only the owner takes the cum out.
        leakTimer += dt;
        if (IsMine && leakTimer >= leakInterval) {
            belly.OverrideReagent(cum, Mathf.Max(cumInBelly - leakPerSecond * leakTimer, 0f));
            belly.OnReagentContentsChanged(GenericReagentContainer.InjectType.Metabolize);
            leakTimer = 0f;
        }
        streamTimer -= dt;
        if (streamTimer <= 0f) {
            streamTimer = streamInterval;
            ShowStream(cum);
        }
    }

    // A short stream out of the first hole that can lay eggs (looks only).
    private void ShowStream(ScriptableReagent cum) {
        foreach (var hole in Self.penetratables) {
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
            stream.SetVolumeMultiplier(leakPerSecond * streamInterval);
            return;
        }
    }
}
