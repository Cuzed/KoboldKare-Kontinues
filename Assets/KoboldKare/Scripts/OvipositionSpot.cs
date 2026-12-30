using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using NetStack.Serialization;
using PenetrationTech;
using Photon.Pun;
using UnityEngine;
using Vilar.AnimationStation;

public class OvipositionSpot : GenericUsable, IAnimationStationSet {
    public delegate void OvipositionAction(int koboldID, int eggID);
    public static event OvipositionAction oviposition;
        
    [SerializeField]
    private Sprite useSprite;
    [SerializeField]
    private AnimationStation station;
    [SerializeField]
    private PhotonGameObjectReference eggPrefab;

    private ReadOnlyCollection<AnimationStation> readOnlyStations;
    
    private float lastEggCheckTime = 0;
    private const float eggDelaySeconds = 6f;

    public override Sprite GetSprite(Kobold k) {
        return useSprite;
    }
    
    // KoboldKare Kontinues: breeders lay many small eggs, at most breederEggVolume each; the rest stays for the next
    // egg. Everyone else behaves as in the original game (an egg takes all the egg mass there is right now).
    private const float breederEggVolume = 10f;
    private const float minEggVolume = 5f;

    // KoboldKare Kontinues: the Clutch keyword lays a clutch: split like a breeder (Clutch replaces breeder), the next
    // egg follows after clutchEggDelaySeconds instead of eggDelaySeconds, eggs slide out clutchPushFactor times
    // faster, and only the first egg of the clutch costs energy. A clutch has at most as many eggs as the kobold can
    // grab.
    private const float clutchEggDelaySeconds = 1f;   // long enough for the last egg to be out (it slides ~0.7 s)
    private const float clutchPushFactor = 3f;
    private Kobold clutchLayer;   // laying a clutch right now: the rest of it is free
    private int clutchEggs;       // eggs of the current clutch laid so far (at most the grab count)

    private bool ClutchGoing(Kobold k) => k != null && clutchLayer == k;

    private bool KoboldReadyToLayEgg(Kobold k){
        return ReagentDatabase.TryGetAsset("Egg", out var egg)
               && k.bellyContainer.GetVolumeOf(egg) > minEggVolume && (k.GetEnergy() >= 1f || ClutchGoing(k));
    }

    // How much egg mass goes into the next egg. A breeder's leftover too small for an egg of its own goes along.
    private static float EggVolumeToLay(Kobold k, float available) {
        KoboldGenes genes = k.GetGenes();
        bool splits = genes != null && (genes.breeder || KoboldKeywordEffects.LaysClutch(k));
        if (!splits || available - breederEggVolume <= minEggVolume) {
            return available;
        }
        return breederEggVolume;
    }
    
    public override bool CanUse(Kobold k) {
        return KoboldReadyToLayEgg(k) && station.info.user == null;
    }

    public override void LocalUse(Kobold k) {
        base.LocalUse(k);
        k.photonView.RPC(nameof(CharacterControllerAnimator.BeginAnimationRPC), RpcTarget.All, photonView.ViewID, 0);
    }

    private void BeginEggLayingRoutine(){
        float delay = ClutchGoing(station.info.user) ? clutchEggDelaySeconds : eggDelaySeconds;
        lastEggCheckTime = Time.timeSinceLevelLoad + delay;//don't bother checking again until the current one will be out
        StartCoroutine(EggLayingRoutine(delay));
    }
    
    public override void Use() {
        BeginEggLayingRoutine();
    }

    void Start() {
        List<AnimationStation> stations = new List<AnimationStation>();
        stations.Add(station);
        readOnlyStations = stations.AsReadOnly();
        ReagentDatabase.TryGetAsset("Egg", out var egg);
    }

    void Update(){
        if (clutchLayer != null && clutchLayer != station.info.user) {
            clutchLayer = null;   // left the nest: the clutch is over
        }
        if (Time.timeSinceLevelLoad-lastEggCheckTime < (ClutchGoing(station.info.user) ? 0f : 3f)) {
            return;
        }
        lastEggCheckTime = Time.timeSinceLevelLoad;
        
        Kobold k = station.info.user;
        if (k == null || !k.photonView.IsMine) {
            return;
        }
        
        if (!KoboldReadyToLayEgg(k)) {
            return;
        }
        
        BeginEggLayingRoutine();
    }

    IEnumerator EggLayingRoutine(float delay) {
        yield return new WaitForSeconds(delay);
        Kobold k = station.info.user;
        if (k == null || !k.photonView.IsMine) {
            yield break;
        }

        if (!ClutchGoing(k) && !k.TryConsumeEnergy(1)) {
            yield break;
        }
        // Find a working penetrable that is enabled, prefer vaginas if we have em.
        Penetrable targetPenetrable = null;
        foreach (var penetrable in k.penetratables) {
            if (penetrable.isFemaleExclusiveAnatomy && penetrable.penetratable.isActiveAndEnabled) {
                targetPenetrable = penetrable.penetratable;
            }
        }

        if (targetPenetrable == null) {
            foreach (var penetrable in k.penetratables) {
                if (penetrable.penetratable.isActiveAndEnabled && penetrable.isFemaleExclusiveAnatomy && penetrable.canLayEgg) {
                    targetPenetrable = penetrable.penetratable;
                }
            }
        }
        
        if (targetPenetrable == null) {
            foreach (var penetrable in k.penetratables) {
                if (penetrable.penetratable.isActiveAndEnabled && penetrable.canLayEgg) {
                    targetPenetrable = penetrable.penetratable;
                }
            }
        }

        float eggVolume = 0f;
        // KoboldKare Kontinues: the father is whoever this egg mass came from (see BellyFathers).
        KoboldGenes father = k.bellyContainer.GetGenes();
        if (ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            float available = k.bellyContainer.GetVolumeOf(egg);
            eggVolume = EggVolumeToLay(k, available);
            father = k.fathers.TakeEgg(eggVolume, available, father);
            k.bellyContainer.OverrideReagent(egg, available - eggVolume);
            // A clutch goes on while there is egg mass for another egg, up to as many eggs as the kobold can grab
            // (grab count gene), so one clutch can be carried away at once. More egg mass is a new clutch later.
            clutchEggs = ClutchGoing(k) ? clutchEggs + 1 : 1;
            bool another = available - eggVolume > minEggVolume && clutchEggs < Mathf.Max(k.GetGenes().grabCount, 1);
            clutchLayer = KoboldKeywordEffects.LaysClutch(k) && another ? k : null;
        }
        float pushSpeed = 0.15f * (KoboldKeywordEffects.LaysClutch(k) ? clutchPushFactor : 1f);

        if (targetPenetrable == null) {
            Debug.LogError("Kobold without a hole tried to make an egg!");
            yield break;
        }

        CatmullSpline path = targetPenetrable.GetPath();
        KoboldGenes mixedGenes = KoboldGenes.Mix(k.GetComponent<Kobold>().GetGenes(), father);
        BitBuffer spawnData = new BitBuffer(16);
        spawnData.AddKoboldGenes(mixedGenes);
        Penetrator d = PhotonNetwork.Instantiate(eggPrefab.photonName,path.GetPositionFromT(0f), Quaternion.LookRotation(path.GetVelocityFromT(0f).normalized,Vector3.up), 0, new object[]{spawnData}).GetComponentInChildren<Penetrator>();
        if (d == null) {
            yield break;
        }

        ReagentContents eggContents = new ReagentContents();
        if (ReagentDatabase.TryGetAsset("ScrambledEgg", out var scrambled)) {
            eggContents.AddMix(scrambled.GetReagent(eggVolume));
        }

        BitBuffer buffer = new BitBuffer(4);
        buffer.AddReagentContents(eggContents);
        PhotonView eggView = d.gameObject.GetPhotonView();
        eggView.RPC(nameof(GenericReagentContainer.ForceMixRPC), RpcTarget.All, buffer, k.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);

        oviposition?.Invoke(k.photonView.ViewID, eggView.ViewID);
        Rigidbody body = d.GetComponentInChildren<Rigidbody>();
        //d.GetComponent<GenericReagentContainer>().OverrideReagent(ReagentDatabase.GetReagent("ScrambledEgg"), eggVolume);
        body.isKinematic = true;
        // Manually control penetration parameters
        d.Penetrate(targetPenetrable);
        float pushAmount = 0f;
        while (pushAmount < d.GetWorldLength()) {
            CatmullSpline p = targetPenetrable.GetPath();
            Vector3 position = p.GetPositionFromT(0f);
            Vector3 tangent = p.GetVelocityFromT(0f).normalized;
            pushAmount += Time.deltaTime*pushSpeed;
            body.transform.position = position - tangent * pushAmount;
            yield return null;
        }
        body.isKinematic = false;
    }

    public ReadOnlyCollection<AnimationStation> GetAnimationStations() {
        return readOnlyStations;
    }

    private void OnValidate() {
        eggPrefab.OnValidate();
    }
}
