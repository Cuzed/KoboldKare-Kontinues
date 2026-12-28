using UnityEngine;

// KoboldKare Kontinues: cum in a male's belly runs back out by itself: a lot at first, then slower and slower
// (a share per second, so a full belly gushes and the last bit trickles). What is left once it's only a little
// is digested like a kobold's own cum (see CumConsumption). Added to every kobold by Kobold.Awake; only does
// something for males (see KoboldGenes.Sex).
public class MaleBelly : MonoBehaviour {
    private const float halfLifeSeconds = 20f;   // half of the cum is out after this long
    private const float stopBelow = 0.5f;        // less cum than this just digests
    private const float leakInterval = 0.25f;    // the belly is changed this often (owner)
    private const float streamInterval = 0.4f;   // a new stream is shown this often (every client)

    private Kobold kobold;
    private float leakTimer;
    private float streamTimer;

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void Update() {
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null || genes.sex != KoboldGenes.Sex.Male || kobold.bellyContainer == null ||
            !ReagentDatabase.TryGetAsset("Cum", out var cum)) {
            return;
        }
        float inBelly = kobold.bellyContainer.GetVolumeOf(cum);
        if (inBelly < stopBelow) {
            leakTimer = 0f;
            return;
        }
        leakTimer += Time.deltaTime;
        if (leakTimer >= leakInterval) {
            BellyStream.Drain(kobold, inBelly * (1f - Mathf.Pow(0.5f, leakTimer / halfLifeSeconds)));
            leakTimer = 0f;
        }
        streamTimer -= Time.deltaTime;
        if (streamTimer <= 0f) {
            streamTimer = streamInterval;
            // Thick while there is a lot, thin at the end.
            float perSecond = inBelly * Mathf.Log(2f) / halfLifeSeconds;
            BellyStream.Show(kobold, perSecond * streamInterval);
        }
    }
}
