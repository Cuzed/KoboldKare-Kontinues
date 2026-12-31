using PenetrationTech;
using UnityEngine;

// KoboldKare Kontinues: eggs laid wherever the kobold is, without a nest (OvipositionSpot). With a dick in the hole the
// egg waits. Laying is free: making the egg mass costs the energy (PotassiumConsumption).
// - Breeders: a small egg as soon as one is ready (10 egg mass, or what is left once nothing more is being made).
// - Clutch keyword: keeps all its egg mass until it cums, then all of it comes out at once: small eggs quickly one after
//   another.
// Kobolds nobody controls crouch down first and stand up again when no more eggs are coming (Crouching).
// Everyone else needs a nest. Added to every kobold in Kobold.Awake; the owner lays, the eggs themselves are networked.
public class EggLaying : MonoBehaviour {
    private const string eggPrefabName = "Egg";
    private const float breederSeconds = 6f;     // between two eggs, like on the nest
    private const float clutchSeconds = 1f;      // long enough for the last egg to be out (it slides about 0.7 s),
    private const float clutchPushFactor = 3f;   // because it comes out this much faster
    private const float checkInterval = 0.25f;

    // An egg is on its way out (or just was): it hardly stimulates, like on the nest (Kobold.AddStimulation).
    public bool IsLaying => Time.time < nextEggAt;

    // Crouched for an egg that is ready, or on its way out (owner only).
    public bool WantsToSquat { get; private set; }

    private Kobold kobold;
    private float nextCheck;
    private float nextEggAt;
    private bool clutchComing;   // came with a clutch inside: lays until there is no egg left

    private void Awake() {
        kobold = GetComponent<Kobold>();
    }

    // ClutchKeyword, when it cums.
    public void LayClutch() {
        clutchComing = kobold.photonView.IsMine;
    }

    // How many eggs `eggMass` makes when it is split into small ones.
    public static int CountEggs(float eggMass) {
        return eggMass <= OvipositionSpot.minEggVolume ? 0
            : Mathf.Max(Mathf.CeilToInt((eggMass - OvipositionSpot.minEggVolume) / OvipositionSpot.breederEggVolume), 1);
    }

    private void Update() {
        if (Time.time < nextCheck) {
            return;
        }
        nextCheck = Time.time + checkInterval;
        if (!kobold.photonView.IsMine || IsLaying) {
            return;
        }
        var hole = HoleForNextEgg(out float eggVolume, out bool clutch);
        WantsToSquat = hole != null;
        if (hole == null || !kobold.Crouching.IsReadyToLay) {
            return;
        }
        nextEggAt = Time.time + (clutch ? clutchSeconds : breederSeconds);
        // Not on this kobold: if it is removed meanwhile, the egg still has to be let go.
        GameManager.instance.StartCoroutine(OvipositionSpot.LayEgg(kobold, hole, eggPrefabName,
            eggVolume, OvipositionSpot.pushSpeed * (clutch ? clutchPushFactor : 1f)));
    }

    // Where the next egg comes out, or null if none is ready or it has to wait.
    private Penetrable HoleForNextEgg(out float eggVolume, out bool clutch) {
        eggVolume = 0f;
        clutch = KoboldKeywordEffects.LaysClutch(kobold);
        KoboldGenes genes = kobold.GetGenes();
        if (genes == null || genes.sex == KoboldGenes.Sex.Male || !ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            return null;
        }
        float available = kobold.bellyContainer.GetVolumeOf(egg);
        if (clutch) {
            clutchComing &= available > OvipositionSpot.minEggVolume;
            if (!clutchComing) {
                return null;
            }
        } else if (!genes.breeder || available <= (MoreToCome() ? OvipositionSpot.breederEggVolume : OvipositionSpot.minEggVolume)
                   || OvipositionSpot.IsOnNest(kobold)) {
            return null;
        }
        eggVolume = OvipositionSpot.EggVolumeToLay(kobold, available);
        var hole = OvipositionSpot.FindLayingHole(kobold);
        return hole == null || KoboldContacts.IsPlugged(hole) ? null : hole;
    }

    // Potassium is still turning cum into egg mass.
    private bool MoreToCome() {
        return ReagentDatabase.TryGetAsset("Potassium", out var potassium) && ReagentDatabase.TryGetAsset("Cum", out var cum)
               && kobold.bellyContainer.GetVolumeOf(potassium) > 0.05f && kobold.bellyContainer.GetVolumeOf(cum) > 0.05f;
    }
}
