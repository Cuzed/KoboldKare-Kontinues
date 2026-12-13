using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KoboldKare;
using Photon.Pun;
using SimpleJSON;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.VFX;

public class GenericPurchasable : GenericUsable, IPunObservable, ISavable {

    [SerializeField]
    public PhotonGameObjectReference spawn;
    [SerializeField]
    private float price;
    // KoboldKare Kontinues: the price of what is shown right now; items with a ShopPrice set their own.
    private float currentPrice;

    [SerializeField]
    private Sprite displaySprite;

    [SerializeField]
    private Shader displayShader;

    private string purchasablePhotonName;
    
    [SerializeField]
    private AudioPack purchaseSoundPack;
    private bool inStock {
        get {
            if (display) {
                return display.activeInHierarchy;
            }
            return false;
        }
    }
    private GameObject display;
    private AudioSource source;
    [SerializeField]
    private MoneyFloater floater;

    public virtual void Start() {
        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Custom;
        source.minDistance = 0f;
        source.maxDistance = 25f;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, GameManager.instance.volumeCurve);
        source.outputAudioMixerGroup = GameManager.instance.soundEffectGroup;
        slots.Add(this);
        string pick = PickSpawn();
        if (!string.IsNullOrEmpty(pick)) {
            SwapTo(pick);
        }
        ShopFilter.changed += OnShopFilterChanged;
    }

    // KoboldKare Kontinues: random slots (spawn from a database) only pick what the shop menu (F4) allows, and among
    // that what the other slots show least: nothing twice while there are enough items, and with too few items the
    // doubles spread evenly. If nothing is allowed, they pick from everything as before rather than stay empty.
    private static readonly List<GenericPurchasable> slots = new List<GenericPurchasable>();

    private string PickSpawn() {
        if (spawn == null) {
            return null;
        }
        PrefabDatabase optional = spawn.GetOptionalDatabase();
        var database = optional != null ? PrefabDatabaseDatabase.GetDatabase(optional.name) : null;
        if (database) {
            var shownElsewhere = new Dictionary<string, int>();
            foreach (var slot in slots) {
                if (slot != this && slot.inStock) {
                    shownElsewhere.TryGetValue(slot.purchasablePhotonName, out int count);
                    shownElsewhere[slot.purchasablePhotonName] = count + 1;
                }
            }
            int TimesShown(PrefabDatabase.PrefabReferenceInfo info) {
                return shownElsewhere.TryGetValue(info.GetKey(), out int count) ? count : 0;
            }
            var allowed = database.GetValidPrefabReferenceInfos().FindAll(ShopFilter.IsAllowed);
            if (allowed.Count > 0) {
                int fewest = allowed.Min(TimesShown);
                var leastShown = allowed.FindAll(info => TimesShown(info) == fewest);
                return leastShown[Random.Range(0, leastShown.Count)].GetKey();
            }
        }
        return spawn.photonName;
    }

    // KoboldKare Kontinues: the reroll button of the shop menu (F4). Random slots that have something on offer pick
    // again; sold-out ones keep waiting for their restock. Only the host decides what the shop shows.
    public static void RerollAll() {
        if (!PhotonNetwork.IsMasterClient) {
            return;
        }
        foreach (var slot in slots) {
            if (slot.inStock && slot.spawn?.GetOptionalDatabase() != null) {
                string pick = slot.PickSpawn();
                if (!string.IsNullOrEmpty(pick)) {
                    slot.SwapTo(pick);
                }
            }
        }
    }

    private bool ShowsBlockedItem() {
        PrefabDatabase optional = spawn?.GetOptionalDatabase();
        if (optional == null || string.IsNullOrEmpty(purchasablePhotonName)) {
            return false;
        }
        var database = PrefabDatabaseDatabase.GetDatabase(optional.name);
        var info = database ? database.GetValidPrefabReferenceInfos().Find(i => i.GetKey() == purchasablePhotonName) : null;
        return info != null && !ShopFilter.IsAllowed(info);
    }

    private void OnShopFilterChanged() {
        if (PhotonNetwork.IsMasterClient && inStock && ShowsBlockedItem()) {
            string pick = PickSpawn();
            if (!string.IsNullOrEmpty(pick)) {
                SwapTo(pick);
            }
        }
    }
    public override Sprite GetSprite(Kobold k) {
        return displaySprite;
    }

    public static GameObject GenerateDisplay(GameObject targetPrefab, Shader displayShader, Transform parent) {
        GameObject newDisplay = new GameObject("Display");
        newDisplay.transform.SetParent(parent);
        newDisplay.transform.localPosition = Vector3.zero;
        newDisplay.transform.localRotation = Quaternion.identity;
        List<Renderer> displayRenderers = new List<Renderer>(targetPrefab.GetComponentsInChildren<Renderer>());
        LODGroup checkGroup = targetPrefab.GetComponentInChildren<LODGroup>();
        if (checkGroup != null) {
            var lods = checkGroup.GetLODs();
            for (int i = 1; i < lods.Length; i++) {
                var renderers = lods[i].renderers;
                foreach (var t in renderers) {
                    if (displayRenderers.Contains(t)) {
                        displayRenderers.Remove(t);
                    }
                }
            }
        }

        foreach (var r in displayRenderers) {
            if (!r.enabled) {
                continue;
            }

            if (r is SkinnedMeshRenderer targetSkinnedMeshRenderer) {
                var obj = new GameObject("DisplayPart", typeof(MeshRenderer), typeof(MeshFilter));
                obj.transform.SetParent(newDisplay.transform);
                obj.transform.localPosition = targetPrefab.transform.InverseTransformPoint(r.transform.position);
                obj.transform.localRotation = Quaternion.Inverse(targetPrefab.transform.rotation) * r.transform.rotation;
                if (targetSkinnedMeshRenderer.rootBone == null) {
                    obj.transform.localScale = targetSkinnedMeshRenderer.transform.lossyScale;
                } else {
                    obj.transform.localScale = targetSkinnedMeshRenderer.rootBone.lossyScale;
                }
                var meshRenderer = obj.GetComponent<MeshRenderer>();
                List<Material> newMaterials = new List<Material>();
                foreach (var mat in targetSkinnedMeshRenderer.sharedMaterials) {
                    newMaterials.Add(Material.Instantiate(mat));
                }

                foreach (var mat in newMaterials) {
                    mat.shader = displayShader;
                }

                meshRenderer.materials = newMaterials.ToArray();
                var meshFilter = obj.GetComponent<MeshFilter>();
                meshFilter.sharedMesh = targetSkinnedMeshRenderer.sharedMesh;
            }

            if (r is MeshRenderer targetMeshRenderer) {
                var obj = new GameObject("DisplayPart", typeof(MeshRenderer), typeof(MeshFilter));
                obj.transform.SetParent(newDisplay.transform);
                obj.transform.localPosition = targetPrefab.transform.InverseTransformPoint(r.transform.position);
                obj.transform.localRotation =
                    Quaternion.Inverse(targetPrefab.transform.rotation) * r.transform.rotation;
                obj.transform.localScale = r.transform.lossyScale;
                var meshRenderer = obj.GetComponent<MeshRenderer>();
                List<Material> newMaterials = new List<Material>();
                foreach (var mat in targetMeshRenderer.sharedMaterials) {
                    newMaterials.Add(Material.Instantiate(mat));
                }

                foreach (var mat in newMaterials) {
                    mat.shader = displayShader;
                }

                meshRenderer.sharedMaterials = newMaterials.ToArray();
                var meshFilter = obj.GetComponent<MeshFilter>();
                var targetMeshFilter = r.GetComponent<MeshFilter>();
                meshFilter.sharedMesh = targetMeshFilter.sharedMesh;
            }
        }

        return newDisplay;
    }

    protected void SwapTo(string targetPurchasable) {
        if (purchasablePhotonName == targetPurchasable || !ModManager.GetReady()) {
            return;
        }
        if (display != null) {
            Destroy(display);
        }
        purchasablePhotonName = targetPurchasable;
        var targetPrefab = ((DefaultPool)PhotonNetwork.PrefabPool).ResourceCache[targetPurchasable];
        display = GenerateDisplay(targetPrefab, displayShader, transform);
        
        Bounds encapsulate = new Bounds(transform.position, Vector3.zero);
        foreach(var r in display.GetComponentsInChildren<Renderer>()) {
            encapsulate.Encapsulate(r.bounds);
        }
        floater.SetBounds(encapsulate);
        display.SetActive(inStock);
        if (targetPrefab.TryGetComponent(out ShopPrice shopPrice)) {
            currentPrice = shopPrice.price;
            floater.SetText(currentPrice.ToString(), shopPrice.label);
        } else {
            currentPrice = price;
            floater.SetText(price.ToString());
        }
    }
    public virtual void OnDestroy() {
        ShopFilter.changed -= OnShopFilterChanged;
        slots.Remove(this);
    }
    public virtual void OnRestock(object nothing) {
        SwapTo(PickSpawn());
        if (!display.activeInHierarchy) {
            display.SetActive(true);
            floater.gameObject.SetActive(true);
        }
    }
    public override void LocalUse(Kobold k) {
        //base.LocalUse(k);
        photonView.RPC("RPCUse", RpcTarget.All);
        k.GetComponent<MoneyHolder>().ChargeMoney(currentPrice);
    }
    public override bool CanUse(Kobold k) {
        return (display != null && display.activeInHierarchy) && (k == null || k.GetComponent<MoneyHolder>().HasMoney(currentPrice));
    }
    [PunRPC]
    public override void Use() {
        purchaseSoundPack.Play(source);
        floater.gameObject.SetActive(false);
        display.SetActive(false);
        if (PhotonNetwork.IsMasterClient && !string.IsNullOrEmpty(purchasablePhotonName)) {
            PhotonNetwork.InstantiateRoomObject(purchasablePhotonName, transform.position, Quaternion.identity);
            StartCoroutine(Restock());
        }
        PhotonProfiler.LogReceive(1);
    }
    public override void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info) {
        if (stream.IsWriting) {
            stream.SendNext(inStock);
            stream.SendNext(purchasablePhotonName);
        } else {
            display.SetActive((bool)stream.ReceiveNext());
            string currentPurchasable = (string)stream.ReceiveNext();
            SwapTo(currentPurchasable);
            PhotonProfiler.LogReceive(sizeof(bool)+currentPurchasable.Length);
        }
    }
    public override void Save(JSONNode node) {
        base.Save(node);
        node["inStock"] = inStock;
        node["purchasable"] = purchasablePhotonName;
    }

    public override void Load(JSONNode node) {
        base.Load(node);
        display.SetActive(node["inStock"]);
        if (node.HasKey("purchasable")) {
            SwapTo(node["purchasable"]);
        }
        // Older saves, or the item has been blocked in the shop menu since: pick again.
        if (!node.HasKey("purchasable") || ShowsBlockedItem()) {
            SwapTo(PickSpawn());
        }
    }

    private IEnumerator Restock() {
        yield return new WaitForSeconds(30f);
        OnRestock(null);
    }
}
