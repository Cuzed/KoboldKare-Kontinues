using System.Collections.Generic;
using SimpleJSON;
using UnityEngine;

// KoboldKare Kontinues: keeps track of whose cum is in a kobold's belly and whose egg mass it turned into, so every
// egg gets the father its egg mass came from (the original game only remembered whoever came in last).
// - Each partner gets an entry; cum from the same kobold is added to its entry (with its newest genes).
// - Cum turned into egg mass by potassium counts for each partner in proportion to their cum.
// - Eggs are taken oldest first: a breeder's small eggs follow the order the partners came in; a big egg's father
//   is the partner who gave most of its egg mass.
// - Egg mass of unknown origin (older saves, cheats) uses the belly's last father, as in the original game.
// Only the owner of the kobold digests and lays eggs, so only its copy matters; it is saved with the kobold.
public class BellyFathers {
    private class Entry {
        public int sourceId;       // PhotonView ID of the father kobold, -1 if not a kobold (e.g. a bucket of cum)
        public KoboldGenes genes;
        public float cum;
        public float eggs;
    }

    private const float epsilon = 0.01f;
    private readonly List<Entry> entries = new List<Entry>();

    public void AddCum(int sourceId, KoboldGenes genes, float volume) {
        if (genes == null || volume <= 0f) {
            return;
        }
        Entry entry = entries.Find(e => sourceId >= 0 ? e.sourceId == sourceId : e.sourceId < 0 && e.genes == genes);
        if (entry == null) {
            entry = new Entry { sourceId = sourceId };
            entries.Add(entry);
        }
        entry.genes = genes;
        entry.cum += volume;
    }

    // Cum left the belly without becoming eggs (it ran out): this share of it is still there.
    public void KeepCumShare(float share) {
        foreach (var e in entries) {
            e.cum *= Mathf.Clamp01(share);
        }
        Cleanup();
    }

    // foreignProcessed: partner cum turned into egg mass just now (PotassiumConsumption); foreignLeft: partner cum still in the belly.
    // Partner cum that isn't tracked (cheats, older saves) leaves its egg mass untracked: it counts as the unknown father's.
    public void Digest(float foreignProcessed, float foreignLeft, float eggsPerCum) {
        if (foreignProcessed <= 0f) {
            return;
        }
        float tracked = 0f;
        foreach (var e in entries) {
            tracked += e.cum;
        }
        // Cum can leave the belly in other ways (spilling): scale the tracked amounts down to what is really there.
        float total = Mathf.Max(foreignProcessed + foreignLeft, epsilon);
        if (tracked > total) {
            float scale = total / tracked;
            foreach (var e in entries) {
                e.cum *= scale;
            }
        }
        foreach (var e in entries) {
            float digested = Mathf.Min(foreignProcessed * e.cum / total, e.cum);
            e.cum -= digested;
            e.eggs += digested * eggsPerCum;
        }
        Cleanup();
    }

    // Takes eggVolume of egg mass, oldest first. availableEggs = egg mass really in the belly; anything not
    // tracked counts as the oldest, from the unknown father. Returns the father with the biggest part, or
    // unknownFather if that's the biggest part.
    public KoboldGenes TakeEgg(float eggVolume, float availableEggs, KoboldGenes unknownFather) {
        float tracked = 0f;
        foreach (var e in entries) {
            tracked += e.eggs;
        }
        if (tracked > availableEggs && tracked > 0f) {
            float scale = availableEggs / tracked;
            foreach (var e in entries) {
                e.eggs *= scale;
            }
            tracked = availableEggs;
        }

        float left = eggVolume;
        float unknownTaken = Mathf.Min(Mathf.Max(availableEggs - tracked, 0f), left);
        left -= unknownTaken;
        KoboldGenes father = unknownFather;
        float biggest = unknownTaken;
        foreach (var e in entries) {
            if (left <= 0f) {
                break;
            }
            float taken = Mathf.Min(e.eggs, left);
            e.eggs -= taken;
            left -= taken;
            if (taken > biggest) {
                biggest = taken;
                father = e.genes;
            }
        }
        Cleanup();
        return father;
    }

    public void Clear() {
        entries.Clear();
    }

    private void Cleanup() {
        entries.RemoveAll(e => e.cum < epsilon && e.eggs < epsilon);
    }

    public void Save(JSONNode node, string key) {
        var array = new JSONArray();
        foreach (var e in entries) {
            JSONNode entryNode = JSONNode.Parse("{}");
            entryNode["cum"] = e.cum;
            entryNode["eggs"] = e.eggs;
            e.genes.Save(entryNode, "genes");
            array.Add(entryNode);
        }
        node[key] = array;
    }

    public void Load(JSONNode node, string key) {
        entries.Clear();
        if (!node.HasKey(key)) {
            return;
        }
        foreach (JSONNode entryNode in node[key].AsArray.Children) {
            var genes = new KoboldGenes();
            genes.Load(entryNode, "genes");
            // Photon IDs change between sessions; loaded partners only merge with themselves.
            entries.Add(new Entry { sourceId = -1, genes = genes, cum = entryNode["cum"].AsFloat, eggs = entryNode["eggs"].AsFloat });
        }
    }
}
