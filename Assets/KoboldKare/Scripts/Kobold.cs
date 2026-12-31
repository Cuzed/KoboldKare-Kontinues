using System;
using System.Collections;
using System.Collections.Generic;
using JigglePhysics;
using UnityEngine;
using Photon.Pun;
using PenetrationTech;
using Naelstrof.Inflatable;
using NetStack.Quantization;
using NetStack.Serialization;
using SimpleJSON;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class Kobold : GeneHolder, IGrabbable, IPunObservable, IPunInstantiateMagicCallback, ISavable, IValuedGood {
    [System.Serializable]
    public class PenetrableSet {
        public Penetrable penetratable;
        public Rigidbody ragdollAttachBody;
        public bool isFemaleExclusiveAnatomy = false;
        public bool canLayEgg = true;
        public bool isSelfPenetrableOnRagdoll = false;
    }

    public delegate void EnergyChangedAction(float value, float maxValue);
    public delegate void KoboldSpawnAction(Kobold kobold);
    public event EnergyChangedAction energyChanged;
    public static event KoboldSpawnAction spawned;

    public List<PenetrableSet> penetratables = new List<PenetrableSet>();

    [SerializeField]
    private List<Equipment.AttachPointReference> attachPoints;

    public Transform GetAttachPointTransform(Equipment.AttachPoint attachPoint) {
        foreach (var point in attachPoints) {
            if (point.attachPoint == attachPoint) {
                return point.targetTransform;
            }
        }

        return null;
    }

    [HideInInspector]
    public Rigidbody body;
    

    public GenericReagentContainer bellyContainer { get; private set; }

    // KoboldKare Kontinues: how much of the cum in the belly is this kobold's own (e.g. from cumming while laying
    // eggs). Own cum doesn't change the father and is digested for energy only, without making egg mass.
    private float ownCumInBelly;

    public void AddOwnCum(float volume) {
        ownCumInBelly += Mathf.Max(volume, 0f);
    }

    // Share (0..1) of the cum just digested that was this kobold's own. remaining = cum still in the belly.
    public float TakeOwnCumShare(float processed, float remaining) {
        float total = processed + remaining;
        if (total <= 0f || ownCumInBelly <= 0f) {
            ownCumInBelly = 0f;
            return 0f;
        }
        ownCumInBelly = Mathf.Min(ownCumInBelly, total);
        float share = ownCumInBelly / total;
        ownCumInBelly -= processed * share;
        return share;
    }

    public float OwnCumInBelly => ownCumInBelly;

    // Cum left the belly some other way (running out): this share of it is still there.
    public void KeepOwnCumShare(float share) {
        ownCumInBelly *= Mathf.Clamp01(share);
    }

    // The bit of cum that is out of the belly while it is being digested (ProcessReagents); cum that isn't used goes back.
    public float CumBeingDigested { get; private set; }

    // KoboldKare Kontinues: whose cum and egg mass is in the belly, so each egg gets the right father.
    public readonly BellyFathers fathers = new BellyFathers();
    [FormerlySerializedAs("belly")] [SerializeField]
    private Inflatable bellyInflater;
    private Grabber grabber => GetComponent<Grabber>();
    [SerializeField]
    private Inflatable fatnessInflater;
    public Inflatable sizeInflater;
    [FormerlySerializedAs("boobs")] [SerializeField]
    private Inflatable boobsInflater;
    [SerializeField]
    private LayerMask heartHitMask;
    [SerializeField] private PhotonGameObjectReference heartPrefab;
    
    private UsableColliderComparer usableColliderComparer;
    public ReagentContents metabolizedContents;
    
    private float energy = 1f;

    [SerializeField]
    private AudioPack tummyGrumbles;
    [FormerlySerializedAs("gurglePack")] [SerializeField]
    private AudioPack garglePack;
    
    [HideInInspector]
    public List<DickDescriptor.DickSet> activeDicks = new List<DickDescriptor.DickSet>();
    private AudioSource gargleSource;
    private AudioSource tummyGrumbleSource;
    
    [SerializeField]
    private List<Renderer> koboldBodyRenderers;

    public IReadOnlyList<Renderer> BodyRenderers => koboldBodyRenderers;

    public void AddKoboldBodyRenderer(Renderer renderer) {
        if (!renderer) {
            return;
        }
        if (koboldBodyRenderers.Contains(renderer)) {
            return;
        }
        
        koboldBodyRenderers.Add(renderer);
        for (int i = koboldBodyRenderers.Count-1; i >= 0; i--) {
            if (!koboldBodyRenderers[i]) {
                koboldBodyRenderers.RemoveAt(i);
            }
        }
        
        var array = koboldBodyRenderers.ToArray();
        foreach (JiggleRigRendererLOD lod in GetComponentsInChildren<JiggleRigRendererLOD>()) {
            if (lod) {
                lod.SetRenderers(array);
            }
        }
        foreach (var inflater in GetAllInflatableListeners()) {
            if (inflater is InflatableBreast inflatableBreast) {
                inflatableBreast.AddTargetRenderer((SkinnedMeshRenderer)renderer);
            }

            if (inflater is InflatableBelly belly) {
                belly.AddTargetRenderer((SkinnedMeshRenderer)renderer);
            }

            if (inflater is InflatableBlendShape inflatableBlendShape) {
                inflatableBlendShape.AddTargetRenderer((SkinnedMeshRenderer)renderer);
            }
        }

    }
    
    public void RemoveKoboldBodyRenderer(Renderer renderer) {
        if (!koboldBodyRenderers.Contains(renderer)) {
            return;
        }
        koboldBodyRenderers.Remove(renderer);
        for (int i = 0; i < koboldBodyRenderers.Count; i++) {
            if (!koboldBodyRenderers[i]) {
                koboldBodyRenderers.RemoveAt(i);
            }
        }
        var array = koboldBodyRenderers.ToArray();
        foreach (JiggleRigRendererLOD lod in GetComponentsInChildren<JiggleRigRendererLOD>()) {
            lod.SetRenderers(array);
        }
        foreach (var inflater in GetAllInflatableListeners()) {
            if (inflater is InflatableBreast inflatableBreast) {
                inflatableBreast.RemoveTargetRenderer((SkinnedMeshRenderer)renderer);
            }

            if (inflater is InflatableBelly belly) {
                belly.RemoveTargetRenderer((SkinnedMeshRenderer)renderer);
            }

            if (inflater is InflatableBlendShape inflatableBlendShape) {
                inflatableBlendShape.RemoveTargetRenderer((SkinnedMeshRenderer)renderer);
            }
        }
    }

    public List<Renderer> GetKoboldBodyRenderers() => koboldBodyRenderers;
    //private float internalSex = 0f;
    
    [SerializeField]
    private MilkLactator milkLactator;
    
    public Transform hip;
    private KoboldCharacterController controller;
    
    [HideInInspector]
    public float stimulation = 0f;
    // KoboldKare Kontinues: the stimulation needed to cum grows with the ball size (bigger balls hold more and take
    // longer), but less than in step: 10 x (balls / 10)^0.785, so balls 10 -> 10, 30 -> 24, 250 -> 125 (half of
    // the ball size), 3 -> 3.9. No lower limit. Kobolds without a dick use their (invisible) ball gene the same way.
    private const float stimulationMaxAtTenBalls = 10f;
    private const float stimulationBallExponent = 0.785f;
    public float stimulationMax {
        get {
            if (GetGenes() == null) {
                return stimulationMaxAtTenBalls;
            }
            float balls = Mathf.Max(ShownBallSize, 0.1f);
            return stimulationMaxAtTenBalls * Mathf.Pow(balls / 10f, stimulationBallExponent);
        }
    }

    // KoboldKare Kontinues: the balls as they are right now: the gene (fruits included) plus what a keyword adds for
    // now (Hyper, Mirror). This is what an orgasm gives, and what it takes to get there.
    public float ShownBallSize {
        get {
            KoboldGenes genes = GetGenes();
            if (genes == null) {
                return 0f;
            }
            return Mathf.Max(genes.ballSize + (keywordEffects != null ? keywordEffects.ballBonus : 0f), 0f);
        }
    }

    // Dick and breasts as they look right now, the same way (used by Mirror).
    public float ShownDickSize {
        get {
            KoboldGenes genes = GetGenes();
            return genes == null ? 0f : Mathf.Max(genes.dickSize + (keywordEffects != null ? keywordEffects.dickBonus : 0f), 0f);
        }
    }

    public float ShownBreastSize {
        get {
            KoboldGenes genes = GetGenes();
            return genes == null ? 0f : Mathf.Max(genes.breastSize + (keywordEffects != null ? keywordEffects.breastBonus : 0f), 0f);
        }
    }
    [HideInInspector]
    public float stimulationMin = -20f;

    // KoboldKare Kontinues: the cum load for the HUD cum bar. Capacity is what one orgasm gives (the ball size, per dick).
    // The load fills with arousal (with a dick the threshold is the ball size, so the bar fills point by point) and
    // empties pulse by pulse while cumming. Cumming resets arousal to stimulationMin,
    // so the bar stays empty for a while afterwards.
    // Without a dick there is no load: the bar has a fixed length (cumBarWithoutDick) and just shows how close the
    // kobold is to cumming.
    public const float cumBarWithoutDick = 20f;
    public float GetCumLoad(out float capacity) {
        capacity = 0f;
        float load = 0f;
        KoboldGenes genes = GetGenes();
        if (genes == null) {
            return 0f;
        }
        float arousal = StimulationShare;
        if (activeDicks.Count == 0) {
            capacity = cumBarWithoutDick;
            return cumBarWithoutDick * arousal;
        }
        float balls = ShownBallSize;
        foreach (var dickSet in activeDicks) {
            capacity += balls;
            float fill;
            if (dickSet.cumPulsesLeft > 0 && dickSet.cumPulses > 0) {
                fill = Mathf.Clamp01((float)dickSet.cumPulsesLeft / dickSet.cumPulses);
            } else if (dickSet.cumQueued > 0) {
                fill = 1f;
            } else {
                fill = arousal;
            }
            load += balls * fill;
        }
        return load;
    }

    // How full the cum bar is, 0..1: fills towards cumming, empties pulse by pulse while cumming.
    public float CumBarShare {
        get {
            float load = GetCumLoad(out float capacity);
            return capacity > 0f ? Mathf.Clamp01(load / capacity) : 0f;
        }
    }

    private float lastPumpTime = 0f;
    public bool grabbed { get; private set; }
    private List<Vector3> savedJointAnchors = new List<Vector3>();
    private float arousal = 0f;   // the original game's name for how hard the dick is (erection), not the cum bar
    // KoboldKare Kontinues: how close the kobold is to cumming, 0..1 (what the cum bar shows). Only the owner's value
    // is right; stimulation is not synced.
    public float StimulationShare => Mathf.Clamp01(stimulation / stimulationMax);
    // KoboldKare Kontinues: what the throbbing (DickThrob, FemaleThrob) follows: the cum bar, or as if it was fuller
    // while the kobold lies exhausted or pushes out held cum.
    public float ThrobShare => Mathf.Max(StimulationShare, exhaustion != null ? exhaustion.ThrobShare : 0f,
        bellyFlow != null ? bellyFlow.PushThrobShare : 0f);
    // KoboldKare Kontinues: live effects of the kobold's keyword (see KoboldKeywordEffects).
    public KoboldKeywordEffects keywordEffects { get; private set; }
    public BellyFlow bellyFlow { get; private set; }
    private Precum precum;   // KoboldKare Kontinues: leaking when very aroused (see there)
    private FemaleThrob femaleThrob;   // KoboldKare Kontinues: vagina contractions and lower belly (see there)

    private ReagentContents consumedReagents;
    private ReagentContents addbackReagents;
    private static Collider[] colliders = new Collider[32];
    public delegate void CarriedAction(bool carried);
    public delegate void QuaffAction();

    public event CarriedAction carriedChanged;
    public event QuaffAction quaff;
    private GameObject dickObject;
    private bool initialized = false;
    
    public IEnumerable<InflatableListener> GetAllInflatableListeners() {
        foreach (var listener in bellyInflater.GetInflatableListeners()) {
            yield return listener;
        }
        foreach (var listener in fatnessInflater.GetInflatableListeners()) {
            yield return listener;
        }
        foreach (var listener in boobsInflater.GetInflatableListeners()) {
            yield return listener;
        }
    }
    private class UsableColliderComparer : IComparer<Collider> {
        private Vector3 checkPoint;

        public void SetCheckPoint(Vector3 position) {
            checkPoint = position;
        }

        public int Compare(Collider x, Collider y) {
            if (ReferenceEquals(x, y)) return 0;
            if (ReferenceEquals(null, y)) return 1;
            if (ReferenceEquals(null, x)) return -1;
            float closestX = Vector3.Distance(checkPoint, x.ClosestPointOnBounds(checkPoint));
            float closestY =  Vector3.Distance(checkPoint,y.ClosestPointOnBounds(checkPoint));
            return closestX.CompareTo(closestY);
        }
    }
    
    [PunRPC]
    public void MilkRoutine() {
        keywordEffects.OnMilked();
        milkLactator.StartMilking(this);
    }

    // KoboldKare Kontinues: rubbed by a player's shift hand (see HandTouch). Sent to the owner only.
    public MilkLactator Lactator => milkLactator;
    private readonly TouchReceiver touchReceiver = new TouchReceiver();

    [PunRPC]
    public void RubRPC(byte part, float meters) {
        if (photonView.IsMine) {
            touchReceiver.Rubbed(this, (TouchedPart)part, meters);
        }
    }

    // One spurt of milk squeezed out by rubbing (every client; the owner fills what it hits).
    [PunRPC]
    public void MilkSpurtRPC() {
        milkLactator.Spurt(this);
    }

    // KoboldKare Kontinues: whether this kobold moves its hips on its own during sex while nobody controls it
    // (AutoThrust; F6 while looking at it). Saved with the kobold and synced; new kobolds have it on.
    [HideInInspector]
    public bool autoThrust = true;

    [PunRPC]
    public void SetAutoThrustRPC(bool on) {
        autoThrust = on;
    }

    // KoboldKare Kontinues: told to crouch while nobody controls it (Crouching; F7 while looking at it). Saved and synced.
    [HideInInspector]
    public bool crouching;

    [PunRPC]
    public void SetCrouchingRPC(bool down) {
        crouching = down;
    }

    // KoboldKare Kontinues: a leak of precum out of dick number `index` or the vagina, running `length` times as long
    // as a normal one (see Precum; every client).
    [PunRPC]
    public void PrecumRPC(byte kind, byte index, float volume, float length) {
        precum.Show((Precum.Source)kind, index, volume, length);
    }

    // KoboldKare Kontinues: a longer leak of precum at once, running `length` times as long (Hot's heat wave). Owner only.
    public void PrecumLoad(float length) {
        precum.Load(length);
    }

    // KoboldKare Kontinues: collapsed after cumming with too little energy left, or rested again (every client).
    public Exhaustion Exhaustion => exhaustion;
    private Exhaustion exhaustion;
    public EggLaying EggLaying => eggLaying;
    private EggLaying eggLaying;
    public Crouching Crouching => crouch;
    private Crouching crouch;

    [PunRPC]
    public void ExhaustedRPC(bool down) {
        exhaustion.SetDown(down);
    }

    private Ragdoller ragdoller => GetComponent<Ragdoller>();
    // KoboldKare Kontinues: a kobold on a nest (or a breeder laying where it is) gets only 10 % stimulation. Eggs
    // often get stuck and slide back and forth, which made kobolds keep cumming (and losing energy) while laying.
    private const float nestStimulationFactor = 0.1f;

    public void AddStimulation(float s) {
        if (OvipositionSpot.IsOnNest(this) || eggLaying.IsLaying) {
            s *= nestStimulationFactor;
        }
        // KoboldKare Kontinues: its own keyword may make it faster (Hyper).
        if (s > 0f) {
            s *= KoboldKeywordEffects.OwnStimulationMultiplier(this);
            // KoboldKare Kontinues: drunk precum makes it more arousable while it is in the metabolism.
            s *= 1f + PrecumConsumption.ArousalBonus(this);
        }
        // KoboldKare Kontinues: keywords of partners may hold it back below what it needs to cum (Tease).
        float before = stimulation;
        stimulation += s;
        float cap = KoboldKeywordEffects.StimulationCap(this);
        if (cap < 1f) {
            stimulation = Mathf.Min(stimulation, Mathf.Max(before, stimulationMax * cap));
            float blocked = before + s - stimulation;
            if (blocked > 0f) {
                KoboldKeywordEffects.OnHeldBack(this, blocked);
            }
        }
        if (photonView.IsMine && stimulation >= stimulationMax && TryConsumeEnergy(1)) {
            photonView.RPC(nameof(Cum), RpcTarget.All);
        }
    }
    
    // Love, as a kobold without a dick makes when it cums: `love` into a heart nearby, or a new heart (which comes
    // with loveWhenCumming; more is added to it, less is taken out). Owner only.
    // (Pulled out of Cum by KoboldKare Kontinues so Succubus can make love too, and Tease can make it more.)
    public const float loveWhenCumming = 10f;
    public void MakeLove(float love = loveWhenCumming) {
        if (!photonView.IsMine || !ReagentDatabase.TryGetAsset("Love", out var loveReagent)) {
            return;
        }
        int hits = Physics.OverlapSphereNonAlloc(hip.position, 5f, colliders, heartHitMask);
        for (int i = 0; i < hits; i++) {
            // Found a nearby heart!
            PhotonView fruitView = colliders[i].GetComponentInParent<PhotonView>();
            if (fruitView != null && fruitView.name.Contains(heartPrefab.photonName)) {
                AddLoveTo(fruitView, loveReagent, love);
                return;
            }
        }

        // No nearby hearts, spawn a new one.
        BitBuffer buffer = new BitBuffer(16);
        buffer.AddKoboldGenes(GetGenes());
        GameObject heart = PhotonNetwork.Instantiate(heartPrefab.photonName, hip.transform.position, Quaternion.identity, 0, new object[] { buffer });
        if (heart == null) {
            return;
        }
        if (love > loveWhenCumming + 0.01f && heart.TryGetComponent(out PhotonView heartView)) {
            AddLoveTo(heartView, loveReagent, love - loveWhenCumming);
        } else if (love < loveWhenCumming - 0.01f && heart.TryGetComponent(out GenericReagentContainer heartContents)) {
            heartContents.Spill(loveWhenCumming - love);   // synced from the owner
        }
    }

    private void AddLoveTo(PhotonView heart, ScriptableReagent loveReagent, float love) {
        BitBuffer reagentBuffer = new BitBuffer(16);
        ReagentContents loveContents = new ReagentContents();
        loveContents.AddMix(loveReagent.GetReagent(love));
        reagentBuffer.AddReagentContents(loveContents);
        heart.RPC(nameof(GenericReagentContainer.ForceMixRPC), RpcTarget.All, reagentBuffer,
            photonView.ViewID, (byte)GenericReagentContainer.InjectType.Inject);
    }

    [PunRPC]
    public void Cum() {
        PerfLog.CountOrgasm();
        if (photonView.IsMine && activeDicks.Count == 0) {
            // Held back by a Tease, it makes more love (with a dick the bigger balls give the bigger load).
            // As much love as arousal it took (10 at balls 10).
            MakeLove(stimulationMax * keywordEffects.heldBack.Factor);
        }
        // KoboldKare Kontinues: the load is the balls as they are right now (see ShownBallSize), times what the
        // keyword adds (Cannon); taken now, before the keyword reacts to the orgasm (Hyper empties).
        float load = ShownBallSize * keywordEffects.LoadMultiplier;
        foreach(var dickSet in activeDicks) {
            // TODO: This is a really, really terrible way to make a dick cum lol. Clean this up.
            dickSet.descriptor.StartCoroutine(dickSet.descriptor.CumRoutine(dickSet, load));
        }
        PumpUpDick(1f);
        stimulation = stimulationMin;
        keywordEffects.OnOrgasm();
        KoboldKeywordEffects.OnOtherOrgasm(this);
        // KoboldKare Kontinues: with a vagina, a few strong contractions that push held cum out in bursts.
        femaleThrob.OnOrgasm();
        exhaustion.OnOrgasm();
    }

    // KoboldKare Kontinues: cum from a kobold with a keyword (Aphrodisiac, Nourishing) reached this kobold's belly.
    [PunRPC]
    public void KeywordCumReceivedRPC(byte giverKeyword, float volume) {
        keywordEffects.OnCumReceived((KoboldKeyword)giverKeyword, volume);
    }

    // KoboldKare Kontinues: growing egg mass pushed this much cum out of the full belly (see BellyFlow).
    [PunRPC]
    public void CumPushedOutRPC(float volume) {
        bellyFlow.Displace(volume);
    }

    // KoboldKare Kontinues: a kobold's dick came into my hole number `hole` (see BellyFlow).
    [PunRPC]
    public void CumInRPC(BitBuffer reagentData, int giverViewID, int hole, bool forced) {
        bellyFlow.ReceiveCum(reagentData.ReadReagentContents(), giverViewID, hole, forced);
    }

    private void OnEnable() {
        KoboldContacts.Register(this);
    }

    private void OnDisable() {
        KoboldContacts.Unregister(this);
    }

    public bool TryConsumeEnergy(byte amount) {
        if (energy < amount) {
            return false;
        }
        SetEnergyRPC(energy - amount);
        if (!photonView.IsMine) {
            photonView.RPC(nameof(Kobold.SetEnergyRPC), RpcTarget.Others, energy);
        }
        return true;
    }

    [PunRPC]
    public void SetEnergyRPC(float newEnergy) {
        // KoboldKare Kontinues: spending energy no longer burns fat directly; fat refills energy over time instead
        // (see BurnFat in ProcessReagents).
        energy = newEnergy;
        energy = Mathf.Max(0, energy);
        energyChanged?.Invoke(energy, GetGenes().maxEnergy);
    }

    private void RecursiveSetLayer(Transform t, int fromLayer, int toLayer) {
        for (int i = 0; i < t.childCount; i++) {
            RecursiveSetLayer(t.GetChild(i), fromLayer, toLayer);
        }
        if (t.gameObject.layer == fromLayer && t.GetComponent<Collider>() != null) {
            t.gameObject.layer = toLayer;
        }
    }
    private Color internalHBCS;
    private static readonly int BrightnessContrastSaturation = Shader.PropertyToID("_HueBrightnessContrastSaturation");

    public float GetEnergy() {
        return energy;
    }

    public Ragdoller GetRagdoller() => ragdoller;
    public float GetMaxEnergy() {
        if (GetGenes() == null) {
            return 1f;
        }

        return GetGenes().maxEnergy;
    }

    private float[] GetRandomProperties(float totalBudget, int count) {
        float[] properties = new float[count];
        float sum = 0f;
        for (int i=0;i<count;i++) {
            properties[i] = Random.Range(0f,totalBudget);
            sum += properties[i];
        }
        float x = totalBudget/sum;
        for (int i=0;i<count;i++) {
            properties[i] *= x;
        }
        return properties;
    }

    [PunRPC]
    public void SetDickRPC(short dickID) {
        SetGenes(GetGenes().With(dickEquip: dickID));
    }

    public override void SetGenes(KoboldGenes newGenes) {
        if (newGenes == null) {
            return;
        }

        // Removing the dick is now 0 instead of 255.
        // Dick IDs start at 1, but internally will remain starting at 0.
        // i.e. Getting the first dick from the dick database will be dickDatabase[dickID - 1].
        if (newGenes.dickEquip == CommandDick.unEquipID || GetGenes() == null || newGenes.dickEquip != GetGenes().dickEquip) {
            if (dickObject != null) {
                dickObject.GetComponentInChildren<DickDescriptor>().RemoveFrom(this);
                Destroy(dickObject);
            }
        }

        if ((GetGenes() == null || newGenes.dickEquip != GetGenes().dickEquip) && newGenes.dickEquip != CommandDick.unEquipID) {
            var dickDatabase = GameManager.GetPenisDatabase().GetValidPrefabReferenceInfos();
            PrefabDatabase.PrefabReferenceInfo selectedDick;
            if (newGenes.dickEquip <= dickDatabase.Count) {
                selectedDick = dickDatabase[newGenes.dickEquip - 1];
            } else {
                Debug.LogWarning($"Couldn't find dick with id {newGenes.dickEquip}, replacing with default dick.");
                selectedDick = dickDatabase[0];
            }

            dickObject = Instantiate(selectedDick.GetPrefab(), GetAttachPointTransform(Equipment.AttachPoint.Crotch));
            dickObject.GetComponentInChildren<DickDescriptor>().AttachTo(this);
        }
        ApplyVagina(newGenes);

        foreach (var dickSet in activeDicks) {
            foreach (var inflater in dickSet.dickSizeInflater.GetInflatableListeners()) {
                if (inflater is InflatableDick inflatableDick) {
                    inflatableDick.SetDickThickness(newGenes.dickThickness);
                }
            }
        }
        ApplyKeywordSizes(newGenes);
        grabber.SetMaxGrabCount(newGenes.grabCount);
        if (ragdoller.ragdolled) {
            sizeInflater.SetSizeInstant(Mathf.Max(Mathf.Log(1f + newGenes.baseSize / 20f, 2f), 0.2f));
        } else {
            sizeInflater.SetSize(Mathf.Max(Mathf.Log(1f + newGenes.baseSize / 20f, 2f), 0.2f), this);
        }

        fatnessInflater.SetSize(Mathf.Log(1f + newGenes.fatSize / 20f, 2f), this);
        bellyContainer.maxVolume = newGenes.bellySize;
        metabolizedContents.SetMaxVolume(newGenes.metabolizeCapacitySize);
        ApplyColor(newGenes);

        energyChanged?.Invoke(energy, newGenes.maxEnergy);
        base.SetGenes(newGenes);
    }

    // KoboldKare Kontinues: females and futas have a usable vagina, males don't (the original game switched it off
    // for everyone with a dick; DickDescriptor.AttachTo still does, this runs after it).
    private void ApplyVagina(KoboldGenes genes) {
        bool usable = genes.sex != KoboldGenes.Sex.Male;
        foreach (var hole in penetratables) {
            if (hole.isFemaleExclusiveAnatomy && hole.penetratable != null && hole.penetratable.gameObject.activeSelf != usable) {
                hole.penetratable.gameObject.SetActive(usable);
            }
        }
    }

    // KoboldKare Kontinues: keyword looks (Swell, Inflatee, Chameleon) changed; apply them to the current genes.
    public void RefreshKeywordDisplay(bool sizes, bool color) {
        KoboldGenes genes = GetGenes();
        if (genes == null) {
            return;
        }
        if (sizes) {
            ApplyKeywordSizes(genes);
        }
        if (color) {
            ApplyColor(genes);
        }
    }

    // How a dick size in points maps to the dick's size inflater (also used by DickThrob to swell on a pulse).
    public static float DickInflaterSize(float dickSize) => 0.5f + Mathf.Log(1f + Mathf.Max(dickSize, 0f) / 20f, 2f);

    // Dick, ball and breast size: bred value plus what the keyword adds for show (see KoboldKeywordEffects).
    private void ApplyKeywordSizes(KoboldGenes genes) {
        float dickSize = Mathf.Max(genes.dickSize + (keywordEffects != null ? keywordEffects.dickBonus : 0f), 0f);
        float ballSize = Mathf.Max(genes.ballSize + (keywordEffects != null ? keywordEffects.ballBonus : 0f), 0f);
        float breastSize = Mathf.Max(genes.breastSize + (keywordEffects != null ? keywordEffects.breastBonus : 0f), 0f);
        foreach (var dickSet in activeDicks) {
            dickSet.dickSizeInflater.SetSize(DickInflaterSize(dickSize), dickSet.descriptor);
            dickSet.ballSizeInflater.SetSize(0.5f+Mathf.Log(1f + ballSize / 20f, 2f), dickSet.descriptor);
        }
        boobsInflater.SetSize(Mathf.Log(1f + breastSize / 20f, 2f), this);
    }

    private void ApplyColor(KoboldGenes newGenes) {
        byte hue = newGenes.hue, brightness = newGenes.brightness, saturation = newGenes.saturation;
        if (keywordEffects != null) {
            keywordEffects.GetShownColor(newGenes, out hue, out brightness, out saturation);
            keywordEffects.MarkColorApplied(hue, brightness, saturation);
        }
        Vector4 hbcs = new Vector4(hue/255f, brightness/255f, 0.5f, saturation/255f);
        Vector4 chbcs = new Vector4(newGenes.clothingHue/255f, brightness/255f, 0.5f, saturation/255f);
        // Set color
        foreach (Renderer r in koboldBodyRenderers) {
            if (r == null) {
                continue;
            }
            foreach (Material m in r.materials) {
                // If it's an equipment, it will have the EquipmentComponent
                if (r.gameObject.GetComponent<EquipmentSkinnedMesh.EquipmentComponent>() != null)
                {
                    m.SetVector(BrightnessContrastSaturation, chbcs);
                } else
                {
                    m.SetVector(BrightnessContrastSaturation, hbcs);
                }
            }
            foreach (var dickSet in activeDicks) {
                foreach (var rendererMask in dickSet.dick.GetTargetRenderers()) {
                    if (rendererMask.renderer == null) {
                        continue;
                    }
                    foreach (Material m in rendererMask.renderer.materials) {
                        m.SetVector(BrightnessContrastSaturation, hbcs);
                    }
                }
            }
        }
    }
    private void Awake() {
        if (initialized) {
            return;
        }

        initialized = true;
        usableColliderComparer = new UsableColliderComparer();
        consumedReagents = new ReagentContents();
        addbackReagents = new ReagentContents();
        keywordEffects = gameObject.AddComponent<KoboldKeywordEffects>();
        bellyFlow = gameObject.AddComponent<BellyFlow>();
        femaleThrob = gameObject.AddComponent<FemaleThrob>();
        gameObject.AddComponent<AutoThrust>();   // KoboldKare Kontinues: thrusting on its own (see there)
        exhaustion = gameObject.AddComponent<Exhaustion>();   // KoboldKare Kontinues: collapsing without energy (see there)
        gameObject.AddComponent<ExhaustedFace>();
        eggLaying = gameObject.AddComponent<EggLaying>();   // KoboldKare Kontinues: eggs outside the nest (see there)
        crouch = gameObject.AddComponent<Crouching>();   // KoboldKare Kontinues: crouching without a player (see there)
        gameObject.AddComponent<ExhaustedHearts>();
        precum = gameObject.AddComponent<Precum>();   // KoboldKare Kontinues: leaking when very aroused (see there)
        bellyContainer = gameObject.AddComponent<GenericReagentContainer>();
        bellyContainer.type = GenericReagentContainer.ContainerType.Mouth;
        metabolizedContents = new ReagentContents(20f);
        bellyContainer.maxVolume = 20f;
        photonView.ObservedComponents.Add(bellyContainer);
        bellyInflater.OnEnable();
        sizeInflater.OnEnable();
        boobsInflater.OnEnable();
        fatnessInflater.OnEnable();
        milkLactator.Awake();

        if (tummyGrumbleSource == null) {
            tummyGrumbleSource = hip.gameObject.AddComponent<AudioSource>();
            tummyGrumbleSource.playOnAwake = false;
            tummyGrumbleSource.maxDistance = 10f;
            tummyGrumbleSource.minDistance = 0.2f;
            tummyGrumbleSource.rolloffMode = AudioRolloffMode.Linear;
            tummyGrumbleSource.spatialBlend = 1f;
            tummyGrumbleSource.loop = false;
        }
        
        if (gargleSource == null) {
            gargleSource = gameObject.AddComponent<AudioSource>();
            gargleSource.playOnAwake = false;
            gargleSource.maxDistance = 10f;
            gargleSource.minDistance = 0.2f;
            gargleSource.rolloffMode = AudioRolloffMode.Linear;
            gargleSource.spatialBlend = 1f;
            gargleSource.loop = true;
        }
        bellyInflater.AddListener(new InflatableSoundPack(tummyGrumbles, tummyGrumbleSource, this));
    }

    void Start() {
        controller = GetComponent<KoboldCharacterController>();
        body = GetComponent<Rigidbody>();
        lastPumpTime = Time.timeSinceLevelLoad;
        DayNightCycle.AddMetabolizationListener(OnMetabolizationEvent);
        bellyContainer.OnChange += OnBellyContentsChanged;
        PlayAreaEnforcer.AddTrackedObject(photonView);
        if (GetGenes() == null) {
            SetGenes(new KoboldGenes().Randomize(gameObject.name));
        }
    }
    private void OnDestroy() {
        DayNightCycle.RemoveMetabolizationListener(OnMetabolizationEvent);
        bellyContainer.OnChange -= OnBellyContentsChanged;
        PlayAreaEnforcer.RemoveTrackedObject(photonView);
    }
    [PunRPC]
    public void OnGrabRPC(int koboldID) {
        grabbed = true;
        carriedChanged?.Invoke(true);
        controller.frictionMultiplier = 0.1f;
        controller.enabled = false;
        
        if (photonView.IsMine) {
            photonView.RPC(nameof(CharacterControllerAnimator.StopAnimationRPC), RpcTarget.All);
        }
    }
    public void PumpUpDick(float amount) {
        if (amount > 0 ) {
            lastPumpTime = Time.timeSinceLevelLoad;
        }
        arousal += amount;
        arousal = Mathf.Clamp01(arousal);
    }
    public IEnumerator ThrowRoutine() {
        photonView.RPC(nameof(Ragdoller.PushRagdoll), RpcTarget.All);
        yield return new WaitForSeconds(3f);
        photonView.RPC(nameof(Ragdoller.PopRagdoll), RpcTarget.All);
    }

    private void OnValidate() {
        heartPrefab?.OnValidate();
    }

    public bool CanGrab(Kobold kobold) {
        return !controller.inputJump;
    }

    [PunRPC]
    public void OnReleaseRPC(int koboldID, Vector3 velocity) {
        carriedChanged?.Invoke(false);
        controller.frictionMultiplier = 1f;
        grabbed = false;
        controller.enabled = true;
        
        if (!photonView.IsMine) {
            return;
        }
        
        foreach (Rigidbody b in ragdoller.GetRagdollBodies()) {
            b.velocity = velocity;
        }

        if (velocity.magnitude > 3f) {
            StartCoroutine(ThrowRoutine());
        } else {
            int hits = Physics.OverlapSphereNonAlloc(transform.position, Mathf.Max(1f, Mathf.Log(1f+transform.localScale.x,2f)),
                colliders, GameManager.instance.usableHitMask, QueryTriggerInteraction.Collide);
            usableColliderComparer.SetCheckPoint(transform.position);
            Array.Sort(colliders, 0, hits, usableColliderComparer);
            for (int i=0;i<hits;i++) {
                Collider c = colliders[i];
                GenericUsable usable = c.GetComponentInParent<GenericUsable>();
                if (usable != null && usable.CanUse(this)) {
                    usable.LocalUse(this);
                    break;
                }
            }
        }
    }
    private readonly DickThrob dickThrob = new DickThrob();
    private void Update() {
        // Throbbing! KoboldKare Kontinues: the original wobble, plus a heartbeat from half the cum bar on (DickThrob).
        using var _ = PerfLog.Measure(PerfLog.Section.Throb);
        dickThrob.Update(this, arousal, Time.deltaTime);
    }
    private void FixedUpdate() {
        if (grabbed) {
            PumpUpDick(Time.deltaTime*0.1f);
        }
        if (!ragdoller.ragdolled) {
            body.angularVelocity -= body.angularVelocity*0.2f;
            float deflectionForgivenessDegrees = 5f;
            Vector3 cross = Vector3.Cross(body.transform.up, Vector3.up);
            float angleDiff = Mathf.Max(Vector3.Angle(body.transform.up, Vector3.up) - deflectionForgivenessDegrees, 0f);
            body.AddTorque(cross*angleDiff, ForceMode.Acceleration);
        }
        if (Time.timeSinceLevelLoad-lastPumpTime > 10f) {
            PumpUpDick(-Time.deltaTime * 0.01f);
        }
        GetHardWithArousal();
        StayHardWhileAroused();
    }

    // KoboldKare Kontinues: getting aroused makes the dick a bit harder: whenever the cum bar rises, the erection gets
    // a push (filling the whole bar adds erectionPerBar). Only a push; the floor is StayHardWhileAroused. Done by the
    // owner, who alone knows the stimulation; the erection itself is synced to everyone.
    private const float erectionPerBar = 1f;
    private float lastStimulationShare;
    private void GetHardWithArousal() {
        if (!photonView.IsMine) {
            return;
        }
        float share = StimulationShare;
        if (share > lastStimulationShare) {
            PumpUpDick((share - lastStimulationShare) * erectionPerBar);
        }
        lastStimulationShare = share;
    }
    // KoboldKare Kontinues: a very aroused dick doesn't go soft. From 85 % of the cum bar on it is fully hard. After
    // that, as the bar falls from 85 % to 50 % (after pulling out, say), it may get softer, but only as far as halfway:
    // the erection never drops below a line from 100 % (bar at 85 %) to 50 % (bar at 50 %). The line only counts on the
    // way down, after the bar was at 85 %: rising from below, nothing happens at 50 %. Below 50 % (or after cumming)
    // it goes soft as before.
    // Only a floor: rubbing and thrusting can still make it harder. Where the dick is below it (soft when the bar
    // reaches 85 %), it swells up over a few seconds instead of jumping. Softening by hand (the soften key) always
    // wins; when it is let go, the dick gets hard again up to the line within a second or two. Throbbing still comes
    // on top.
    private const float hardFrom = 0.85f;              // share of the cum bar from which it is fully hard
    private const float halfHardAt = 0.5f;             // and where the line ends, at half hard
    private const float swellPerSecond = 0.1f;         // swelling up to the floor: soft to fully hard in 10 seconds,
    private const float backAfterHandPerSecond = 0.5f; // but quickly back after softening by hand,
    private const float afterHandSeconds = 2f;         // for this long after the key is let go
    private bool keptHard;            // the bar was at hardFrom and hasn't fallen below halfHardAt since
    private float lastSoftenedByHand = float.NegativeInfinity;
    public static float ErectionFloor(float share) {
        if (share >= hardFrom) {
            return 1f;
        }
        if (share < halfHardAt) {
            return 0f;
        }
        return Mathf.Lerp(0.5f, 1f, (share - halfHardAt) / (hardFrom - halfHardAt));
    }
    private void StayHardWhileAroused() {
        if (!photonView.IsMine || activeDicks.Count == 0) {
            return;
        }
        float share = StimulationShare;
        if (stimulation < 0f || share < halfHardAt) {
            keptHard = false;
            return;
        }
        if (share >= hardFrom) {
            keptHard = true;
        }
        if (!keptHard) {
            return;
        }
        if (PlayerPossession.TryGetPlayerInstance(out var player) && player.kobold == this && player.SofteningByHand) {
            lastSoftenedByHand = Time.time;
            return;
        }
        float floor = ErectionFloor(share);
        if (arousal < floor) {
            float rate = Time.time - lastSoftenedByHand < afterHandSeconds ? backAfterHandPerSecond : swellPerSecond;
            arousal = Mathf.MoveTowards(arousal, floor, rate * Time.deltaTime);
        }
    }
    public void InteractTo(Vector3 worldPosition, Quaternion worldRotation) {
        PumpUpDick(Time.deltaTime * 0.02f);
    }
    public bool IsPenetrating(Kobold k) {
        return false;
    }

    public bool PhysicsGrabbable() { return true; }
    public Transform GrabTransform() {
        return hip;
    }
    private float FloorNearestPower(float baseNum, float target) {
        float f = baseNum;
        for(;f<=target;f*=baseNum) {}
        return f/baseNum;
    }

    // KoboldKare Kontinues: fat is an energy reserve. While energy isn't full, fat is burned at a fixed pace
    // and turned into energy (with some loss); at full energy no fat is burned. Overeating still makes fat.
    // Both adjustable in game with /fatburn and remembered between sessions.
    public const float defaultFatBurnEnergyPerMinute = 2f;
    public const float defaultFatToEnergy = 0.8f;
    public static float fatBurnEnergyPerMinute {
        get => PlayerPrefs.GetFloat("KontinuesFatBurnPerMinute", defaultFatBurnEnergyPerMinute);
        set => PlayerPrefs.SetFloat("KontinuesFatBurnPerMinute", Mathf.Max(0f, value));
    }
    public static float fatToEnergy {   // energy per unit of fat
        get => PlayerPrefs.GetFloat("KontinuesFatToEnergy", defaultFatToEnergy);
        set => PlayerPrefs.SetFloat("KontinuesFatToEnergy", Mathf.Max(0.01f, value));
    }

    private KoboldGenes BurnFat(KoboldGenes genes, ref float newEnergy, float deltaTime) {
        float maxEnergy = genes.maxEnergy;
        if (deltaTime <= 0f || genes.fatSize <= 0f || newEnergy >= maxEnergy) {
            return genes;
        }
        // A keyword may burn faster (Furnace).
        float perMinute = fatBurnEnergyPerMinute * KoboldKeywordEffects.FatBurnMultiplier(this);
        float gained = Mathf.Min(perMinute / 60f * deltaTime, maxEnergy - newEnergy, genes.fatSize * fatToEnergy);
        newEnergy += gained;
        return genes.With(fatSize: Mathf.Max(genes.fatSize - gained / fatToEnergy, 0f));
    }

    public void ProcessReagents(ReagentContents contents, float deltaTime = 0f) {
        addbackReagents.Clear();
        // KoboldKare Kontinues: work on a copy. Some juices change the genes in place, and other objects (cum that
        // was already given) may still hold this genes object, so changing it in place would change their genes too.
        KoboldGenes genes = GetGenes().With();
        // Body changes from what is digested here are temporary boosts (see TemporaryBodyEffects).
        var bodyBefore = TemporaryBodyEffects.Snapshot(genes);
        float newEnergy = energy;
        float passiveEnergyGeneration = 0.025f;
        if (newEnergy < 1f) {
            if (ragdoller.ragdolled) {
                passiveEnergyGeneration *= 4f;
            }
            newEnergy = Mathf.MoveTowards(newEnergy, 1.1f, passiveEnergyGeneration);
        }
        bool hasCum = ReagentDatabase.TryGetAsset("Cum", out var cum);
        CumBeingDigested = hasCum ? contents.GetVolumeOf(cum) : 0f;
        foreach (var pair in contents) {
            if (ReagentDatabase.TryGetAsset(pair.id, out var reagent)) {
                float processedAmount = pair.volume;
                reagent.GetConsumptionEvent().OnConsume(this, reagent, ref processedAmount, ref consumedReagents,
                    ref addbackReagents, ref genes, ref newEnergy);
                pair.volume -= processedAmount;
            }
        }
        CumBeingDigested = 0f;
        bellyContainer.AddMix(contents, GenericReagentContainer.InjectType.Inject); 
        // KoboldKare Kontinues: what comes back (egg mass) needs more room than there is: it pushes cum out.
        float noRoom = bellyContainer.volume + addbackReagents.volume - bellyContainer.maxVolume;
        if (hasCum && noRoom > 0.001f) {
            float pushedOut = Mathf.Min(noRoom, bellyContainer.GetVolumeOf(cum));
            if (pushedOut > 0.001f) {
                BellyStream.Drain(this, pushedOut);
                photonView.RPC(nameof(CumPushedOutRPC), RpcTarget.All, pushedOut);
            }
        }
        bellyContainer.AddMix(addbackReagents, GenericReagentContainer.InjectType.Inject);
        genes = TemporaryBodyEffects.RecordBoosts(genes, bodyBefore);
        genes = TemporaryBodyEffects.Decay(genes, metabolizedContents, deltaTime);
        // Breeding juice marks follow what is still in the metabolism.
        genes = BreedingJuiceConsumption.UpdateMarks(genes, metabolizedContents);
        genes = BurnFat(genes, ref newEnergy, deltaTime);
        float overflowEnergy = Mathf.Max(newEnergy - GetMaxEnergy(), 0f);
        if (overflowEnergy != 0f) {
            genes = genes.With(fatSize: genes.fatSize + overflowEnergy);
        }
        SetGenes(genes);
        
        if (Math.Abs(energy - newEnergy) > 0.001f) {
            energy = Mathf.Clamp(newEnergy, 0f, GetMaxEnergy());
            energyChanged?.Invoke(energy, GetMaxEnergy());
        }
    }
    
    private void OnMetabolizationEvent(float f) {
        if (!photonView.IsMine) {
            return;
        }
        stimulation = Mathf.MoveTowards(stimulation, 0f, f*0.08f);
        ReagentContents vol = bellyContainer.Metabolize(f);
        ProcessReagents(vol, f);
    }

    IEnumerator WaitAndThenStopGargling(float time) {
        yield return new WaitForSeconds(time);
        gargleSource.Pause();
        gargleSource.enabled = false;
    }
    // KoboldKare Kontinues: the belly looks as big as what is in it plus what its holes hold on top (BellyFlow).
    public void RefreshBellySize() {
        float held = bellyFlow != null ? bellyFlow.TotalHeld : 0f;
        bellyInflater.SetSize(Mathf.Log(1f + (bellyContainer.volume + held) / 80f, 2f), this);
    }

    private void OnBellyContentsChanged(ReagentContents contents, GenericReagentContainer.InjectType injectType) {
        RefreshBellySize();
        if (injectType != GenericReagentContainer.InjectType.Spray || bellyContainer.volume >= bellyContainer.maxVolume*0.99f) {
            return;
        }

        quaff?.Invoke();
        if (gargleSource.enabled == false || !gargleSource.isPlaying) {
            gargleSource.enabled = true;
            garglePack.Play(gargleSource);
            //gurgleSource.Play();
            gargleSource.pitch = 1f;
            StartCoroutine(WaitAndThenStopGargling(0.25f));
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info) {
        if (stream.IsWriting) {
            BitBuffer sendBuffer = new BitBuffer(32);
            sendBuffer.AddByte((byte)Mathf.RoundToInt(arousal * 255f));
            sendBuffer.AddReagentContents(metabolizedContents);
            sendBuffer.AddReagentContents(consumedReagents);
            ushort quantizedEnergy = HalfPrecision.Quantize(energy);
            sendBuffer.AddUShort(quantizedEnergy);
            sendBuffer.AddKoboldGenes(GetGenes());
            sendBuffer.AddBool(autoThrust);
            sendBuffer.AddBool(crouching);
            stream.SendNext(sendBuffer);
        } else {
            BitBuffer data = (BitBuffer)stream.ReceiveNext();
            arousal = data.ReadByte()/255f;
            metabolizedContents.Copy(data.ReadReagentContents());
            consumedReagents.Copy(data.ReadReagentContents());
            float newEnergy = HalfPrecision.Dequantize(data.ReadUShort());
            if (Math.Abs(newEnergy - energy) > 0.01f) {
                energy = newEnergy;
                energyChanged?.Invoke(energy, GetGenes().maxEnergy);
            }
            SetGenes(data.ReadKoboldGenes());
            autoThrust = data.ReadBool();
            crouching = data.ReadBool();
            PhotonProfiler.LogReceive(data.Length);
        }
    }

    public void OnPhotonInstantiate(PhotonMessageInfo info) {
        Awake();
        if (info.photonView.InstantiationData == null) {
            SetGenes(new KoboldGenes().Randomize(gameObject.name));
            spawned?.Invoke(this);
            return;
        }

        if (info.photonView.InstantiationData.Length > 0 && info.photonView.InstantiationData[0] is BitBuffer) {
            BitBuffer buffer = (BitBuffer)info.photonView.InstantiationData[0];
            // Might be a shared buffer
            buffer.SetReadPosition(0);
            SetGenes(buffer.ReadKoboldGenes());
            PhotonProfiler.LogReceive(buffer.Length);
        } else {
            SetGenes(new KoboldGenes().Randomize(gameObject.name));
        }
        
        spawned?.Invoke(this);
    }

    public void Save(JSONNode node) {
        GetGenes().Save(node, "genes");
        node["arousal"] = arousal;
        metabolizedContents.Save(node, "metabolizedContents");
        consumedReagents.Save(node, "consumedReagents");
        fathers.Save(node, "bellyFathers");
        node["autoThrust"] = autoThrust;
        node["crouching"] = crouching;
        node["exhausted"] = exhaustion.IsDown;
        node["stimulation"] = stimulation;   // an exhausted kobold stays down until it has recovered
        bool isPlayerControlled = (Kobold)PhotonNetwork.LocalPlayer.TagObject == this;
        node["isPlayerControlled"] = isPlayerControlled;
    }

    public void Load(JSONNode node) {
        KoboldGenes loadedGenes = new KoboldGenes();
        loadedGenes.Load(node, "genes");
        arousal = node["arousal"];
        metabolizedContents.Load(node, "metabolizedContents");
        consumedReagents.Load(node, "consumedReagents");
        fathers.Load(node, "bellyFathers");
        autoThrust = !node.HasKey("autoThrust") || node["autoThrust"].AsBool;
        crouching = node.HasKey("crouching") && node["crouching"].AsBool;
        stimulation = node.HasKey("stimulation") ? node["stimulation"].AsFloat : 0f;
        exhaustion.Load(node.HasKey("exhausted") && node["exhausted"].AsBool);
        bool isPlayerControlled = node["isPlayerControlled"];
        if (isPlayerControlled) {
            PhotonNetwork.LocalPlayer.TagObject = this;
            GetComponent<CharacterDescriptor>().SetPlayerControlled(CharacterDescriptor.ControlType.LocalPlayer);
        }
        SetGenes(loadedGenes);
    }

    public float GetWorth() {
        KoboldGenes genes = GetGenes();
        return 5f+(Mathf.Log(1f+(genes.baseSize + genes.dickSize + genes.breastSize + genes.fatSize),2)*6f);
    }
}
