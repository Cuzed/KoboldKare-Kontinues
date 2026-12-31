using UnityEngine;

// KoboldKare Kontinues: breeders lay their small eggs wherever they are, as soon as one is ready (10 egg mass, or what
// is left once no more potassium is in the belly). Everyone else, and the Clutch keyword, needs a nest (OvipositionSpot),
// which breeders can still use. With a dick in the hole the egg waits. Added to every kobold in Kobold.Awake; the owner
// lays, the egg itself is networked.
public class BreederLaying : MonoBehaviour {
    private const string eggPrefabName = "Egg";
    private const float secondsBetweenEggs = 6f;   // like on the nest
    private const float checkInterval = 1f;

    // An egg is on its way out (or just was): it hardly stimulates, like on the nest (Kobold.AddStimulation).
    public bool IsLaying => Time.time < nextEggAt;

    private Kobold kobold;
    private float nextCheck;
    private float nextEggAt;

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    private void Update() {
        if (Time.time < nextCheck) {
            return;
        }
        nextCheck = Time.time + checkInterval;
        if (!kobold.photonView.IsMine || IsLaying || !LaysAnywhere(kobold.GetGenes()) || OvipositionSpot.IsOnNest(kobold)
            || !ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            return;
        }
        float available = kobold.bellyContainer.GetVolumeOf(egg);
        bool moreToCome = ReagentDatabase.TryGetAsset("Potassium", out var potassium)
                          && ReagentDatabase.TryGetAsset("Cum", out var cum)
                          && kobold.bellyContainer.GetVolumeOf(potassium) > 0.05f && kobold.bellyContainer.GetVolumeOf(cum) > 0.05f;
        if (available < (moreToCome ? OvipositionSpot.breederEggVolume : OvipositionSpot.minEggVolume)) {
            return;
        }
        var hole = OvipositionSpot.FindLayingHole(kobold);
        if (hole == null || KoboldContacts.IsPlugged(hole)) {
            return;
        }
        nextEggAt = Time.time + secondsBetweenEggs;
        // Not on this kobold: if it is removed meanwhile, the egg still has to be let go.
        GameManager.instance.StartCoroutine(OvipositionSpot.LayEgg(kobold, hole, eggPrefabName,
            OvipositionSpot.EggVolumeToLay(kobold, available), OvipositionSpot.pushSpeed));
    }

    private bool LaysAnywhere(KoboldGenes genes) {
        return genes != null && genes.breeder && genes.sex != KoboldGenes.Sex.Male && !KoboldKeywordEffects.LaysClutch(kobold);
    }
}
