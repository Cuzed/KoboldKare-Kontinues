using System;
using System.Collections;
using System.Collections.Generic;
using KoboldKare;
using NetStack.Quantization;
using NetStack.Serialization;
using Photon.Pun;
using UnityEngine;
using Random = UnityEngine.Random;

public class BucketWeapon : GenericWeapon {
    public delegate void FoodCreateAction(BucketWeapon bucket, ScriptableReagent food);

    public static event FoodCreateAction foodCreated;
    [SerializeField]
    private PhotonGameObjectReference bucketSplashProjectile;
    [SerializeField]
    private GenericReagentContainer container;
    [SerializeField]
    private Animator bucketAnimator;
    [SerializeField]
    private GameObject defaultBucketDisplay;

    [SerializeField]
    private Rigidbody body;

    private static readonly int Fire = Animator.StringToHash("Fire");
    private Kobold playerFired;

    [SerializeField] private AudioPack bucketSlosh;
    private AudioSource audioSource;

    private WaitForSeconds waitForSeconds;
    [SerializeField] private int projectileCount = 1;
    [SerializeField] private float projectileVolume = 10f;
    [SerializeField] private float projectileSpeed = 10f;

    private GameObject currentDisplay;

    void Start() {
        if (audioSource == null) {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.maxDistance = 20f;
            audioSource.minDistance = 0.2f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.spatialBlend = 1f;
            audioSource.loop = false;
        }

        container.OnChange += OnReagentsChanged;
        audioSource.enabled = false;
        waitForSeconds = new WaitForSeconds(5f);
        defaultBucketDisplay.SetActive(true);
        OnReagentsChanged(container.GetContents(), GenericReagentContainer.InjectType.Inject);
    }

    private void OnDestroy() {
        if (container != null) {
            container.OnChange -= OnReagentsChanged;
        }
    }

    void OnReagentsChanged(ReagentContents contents, GenericReagentContainer.InjectType injectType) {
        GameObject bestDisplay = null;
        float bestVolume = 0f;
        byte bestID = 0;
        foreach (var reagent in contents) {
            if (!ReagentDatabase.TryGetAsset(reagent.id, out var match) || !match.GetDisplayPrefab()) {
                continue;
            }
            if (reagent.volume < 5f) {
                continue;
            }
            if (reagent.volume > bestVolume) {
                bestDisplay = match.GetDisplayPrefab();
                bestVolume = reagent.volume;
                bestID = reagent.id;
            }
        }

        if ((!bestDisplay && currentDisplay) || (currentDisplay && bestDisplay && !currentDisplay.name.Contains(bestDisplay.name))) {
            Destroy(currentDisplay);
            currentDisplay = null;
            defaultBucketDisplay.SetActive(true);
        }

        if (bestDisplay && !currentDisplay) {
            if (ReagentDatabase.TryGetAsset(bestID, out var match)) {
                foodCreated?.Invoke(this, match);
            }
            currentDisplay = Instantiate(bestDisplay, transform);
            defaultBucketDisplay.SetActive(false);
        }
    }

    [PunRPC]
    protected override void OnFireRPC(int viewID) {
        base.OnFireRPC(viewID);
        bucketAnimator.SetTrigger(Fire);
        playerFired = PhotonNetwork.GetPhotonView(viewID).GetComponentInParent<Kobold>();
        PhotonProfiler.LogReceive(sizeof(int));
    }

    // Called from the animator
    public void OnFireComplete() {
        if (!photonView.IsMine) {
            return;
        }

        if (container.volume < 0.1f) {
            return;
        }
        if (TryFeedLookedAtKobold()) {
            return;
        }
        for (int i = 0; i < projectileCount; i++) {
            Vector3 velocity = GetWeaponBarrelTransform().forward * projectileSpeed;
            if (playerFired != null) {
                velocity += playerFired.body.velocity * 0.5f;
            }

            velocity += Random.insideUnitSphere * i * 2f;
            BitBuffer instantiationData = new BitBuffer(16);
            instantiationData.AddReagentContents(container.Spill(projectileVolume));
            instantiationData.AddUShort(HalfPrecision.Quantize(velocity.x));
            instantiationData.AddUShort(HalfPrecision.Quantize(velocity.y));
            instantiationData.AddUShort(HalfPrecision.Quantize(velocity.z));
            instantiationData.AddKoboldGenes(container.GetGenes());
            GameObject obj = PhotonNetwork.Instantiate(bucketSplashProjectile.photonName,
                GetWeaponBarrelTransform().position,
                GetWeaponBarrelTransform().rotation, 0, new object[] { instantiationData });
            obj.GetComponent<Projectile>().LaunchFrom(body);
        }

        audioSource.enabled = true;
        bucketSlosh.Play(audioSource);
    }

    // KoboldKare Kontinues: feeding by hand (bucket and trough). Looking at another kobold up close, it pours feedVolume
    // straight into its mouth instead of throwing, so nothing is lost or shared with things nearby.
    private const float feedReach = 2f;
    private const float feedVolume = 10f;

    private bool TryFeedLookedAtKobold() {
        if (playerFired == null) {
            return false;
        }
        Kobold target = FindLookedAtKobold(playerFired);
        if (target == null || target.bellyContainer == null) {
            return false;
        }
        BitBuffer buffer = new BitBuffer(4);
        buffer.AddReagentContents(container.Spill(feedVolume));
        target.bellyContainer.photonView.RPC(nameof(GenericReagentContainer.AddMixRPC), RpcTarget.All, buffer,
            container.photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);
        audioSource.enabled = true;
        bucketSlosh.Play(audioSource);
        return true;
    }

    private static Kobold FindLookedAtKobold(Kobold feeder) {
        Animator animator = feeder.GetComponentInChildren<Animator>();
        CharacterControllerAnimator eyes = feeder.GetComponentInChildren<CharacterControllerAnimator>(true);
        if (animator == null || eyes == null) {
            return null;
        }
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) {
            return null;
        }
        // Your own kobold aims with the crosshair (camera), others with their eyes. Held things (the bucket itself)
        // and your own body are skipped; the target must be within reach of the feeder's head.
        Ray ray = new Ray(head.position, eyes.eyeDir);
        if (feeder == PhotonNetwork.LocalPlayer?.TagObject as Kobold && Camera.main != null) {
            ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }
        RaycastHit[] hits = Physics.RaycastAll(ray, 20f);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits) {
            Kobold kobold = hit.collider.GetComponentInParent<Kobold>();
            if (kobold != null && kobold != feeder) {
                return Vector3.Distance(head.position, hit.point) <= feedReach ? kobold : null;
            }
        }
        return null;
    }

    IEnumerator WaitSomeTimeThenDisableAudio() {
        yield return waitForSeconds;
        audioSource.enabled = false;
    }

    private void OnValidate() {
        bucketSplashProjectile.OnValidate();
    }
}
