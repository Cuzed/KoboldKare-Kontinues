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
    
    // KoboldKare Kontinues: breeders lay many small eggs (up to breederEggVolume each) as soon as there is egg mass.
    // Everyone else lays one big egg: they wait until all cum in the belly has turned into egg mass.
    private const float breederEggVolume = 10f;
    private const float minEggVolume = 5f;
    private const float cumLeftThreshold = 0.5f;

    // Enough egg mass and energy for an egg: decides whether the nest can be used at all (as in the original game).
    private bool KoboldHasEgg(Kobold k) {
        return ReagentDatabase.TryGetAsset("Egg", out var egg)
               && k.bellyContainer.GetVolumeOf(egg) > minEggVolume && k.GetEnergy() >= 1f;
    }

    // Whether the egg comes out now. Non-breeders sit on the nest until all cum is digested.
    private bool KoboldReadyToLayEgg(Kobold k){
        if (!KoboldHasEgg(k)) {
            return false;
        }
        KoboldGenes genes = k.GetGenes();
        if (genes != null && genes.breeder) {
            return true;
        }
        return !ReagentDatabase.TryGetAsset("Cum", out var cum) || k.bellyContainer.GetVolumeOf(cum) < cumLeftThreshold;
    }

    // How much egg mass goes into the next egg. A breeder's leftover too small for an egg of its own goes along.
    private static float EggVolumeToLay(Kobold k, float available) {
        KoboldGenes genes = k.GetGenes();
        if (genes == null || !genes.breeder || available - breederEggVolume <= minEggVolume) {
            return available;
        }
        return breederEggVolume;
    }
    
    public override bool CanUse(Kobold k) {
        return KoboldHasEgg(k) && station.info.user == null;
    }

    public override void LocalUse(Kobold k) {
        base.LocalUse(k);
        k.photonView.RPC(nameof(CharacterControllerAnimator.BeginAnimationRPC), RpcTarget.All, photonView.ViewID, 0);
    }

    private void BeginEggLayingRoutine(){
        lastEggCheckTime = Time.timeSinceLevelLoad + eggDelaySeconds;//don't bother checking again until the current one will be out
        StartCoroutine(EggLayingRoutine());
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
        if (Time.timeSinceLevelLoad-lastEggCheckTime < 3f) {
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

    IEnumerator EggLayingRoutine() {
        yield return new WaitForSeconds(eggDelaySeconds);
        Kobold k = station.info.user;
        if (k == null || !k.photonView.IsMine) {
            yield break;
        }
        
        // Not ready yet (non-breeder still digesting cum): stay on the nest, Update checks again.
        if (!KoboldReadyToLayEgg(k)) {
            yield break;
        }
        if (!k.TryConsumeEnergy(1)) {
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
        if (ReagentDatabase.TryGetAsset("Egg", out var egg)) {
            float available = k.bellyContainer.GetVolumeOf(egg);
            eggVolume = EggVolumeToLay(k, available);
            k.bellyContainer.OverrideReagent(egg, available - eggVolume);
        }

        if (targetPenetrable == null) {
            Debug.LogError("Kobold without a hole tried to make an egg!");
            yield break;
        }

        CatmullSpline path = targetPenetrable.GetPath();
        KoboldGenes mixedGenes = KoboldGenes.Mix(k.GetComponent<Kobold>().GetGenes(),k.bellyContainer.GetGenes());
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
            pushAmount += Time.deltaTime*0.15f;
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
