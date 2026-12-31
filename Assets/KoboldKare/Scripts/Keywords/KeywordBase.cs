using System.Collections.Generic;
using PenetrationTech;
using UnityEngine;

// KoboldKare Kontinues: one keyword = one subclass of this, in its own file in this folder, holding everything the
// keyword does: what its mutation changes (top part) and what it does in play (bottom part, all optional).
// Register new keywords in KoboldKeywords. See KoboldKeywords for the rules (chance, clones, one per kobold).
//
// Every kobold with a keyword gets its own instance (Attach is called), so fields may hold state such as timers.
// Mutation questions and OnCumReceivedBy are asked of a shared instance without a kobold.
public abstract class KeywordBase {
    public enum DickRule { Keep, Ensure, Remove }

    // ---------- Mutation part ----------
    public abstract KoboldKeyword Id { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }          // short, for the gene view
    public virtual string Color => "#7FE0FF";             // gene view tag colour
    public virtual DickRule Dick => DickRule.Keep;
    public virtual KoboldGenes.Trait? BoostTrait => null; // body trait the mutation grows
    public virtual int BoostTier => 1;                    // 1 noticeable, 2 strong, 3 extreme
    public virtual float Minimum => 0f;                   // BoostTrait is at least this after the mutation
    public virtual bool NewColor => false;

    // ---------- Play part ----------
    protected Kobold Self { get; private set; }
    protected KoboldGenes Genes => Self.GetGenes();
    protected bool IsMine => Self.photonView.IsMine;

    public void Attach(Kobold self) {
        Self = self;
    }

    // Every frame, on every client. Anything that changes stimulation, energy or the belly: only if IsMine.
    public virtual void Tick(float dt) { }

    // Looks only: points shown on top of the bred dick, ball and breast size (may be negative).
    public virtual float DickBonus => 0f;
    public virtual float BallBonus => 0f;
    public virtual float BreastBonus => 0f;

    // Looks only: a colour to show instead of the bred one.
    public virtual bool TryGetShownColor(out byte hue, out byte brightness, out byte saturation) {
        hue = brightness = saturation = 0;
        return false;
    }

    // Cumming: load compared to the ball size, how the load comes out, and where it may go.
    public virtual float LoadMultiplier => 1f;                // on top of the balls (which may have a BallBonus)
    public virtual float StimulationMultiplier => 1f;         // its own stimulation comes this much faster (Hyper)
    // Shown in the gene view after the keyword, e.g. how pent up a Hyper is; null for nothing.
    public virtual string Status => null;
    public virtual int PulseFactor => 1;                  // this many times fewer pulses, each this much bigger (Cannon)
    public virtual bool ForcesCumIn => false;              // overfills (stretches) a kobold belly like the pump

    // When this kobold cums, on every client.
    public virtual void OnOrgasm() { }

    // When another kobold cums (anywhere; check the distance yourself), on every client.
    public virtual void OnOtherOrgasm(Kobold other) { }

    // Cum from a kobold with this keyword reached `receiver`'s belly. Shared instance, on the receiver's owner.
    public virtual bool AffectsCumReceiver => false;
    public virtual void OnCumReceivedBy(Kobold receiver, float volume) { }

    // A kobold whose dick is in this one gets stimulation times this.
    public virtual float PenetratorStimulationMultiplier => 1f;

    // A partner of this kobold can't get past this share of what it needs to cum.
    public virtual float PartnerStimulationCap => 1f;
    // This share of the stimulation such a partner can't take (because of the cap) goes to this kobold instead (Tease).
    public virtual float HeldBackOverflowShare => 0f;

    // Belly (see BellyFlow). Thick: this kobold's cum runs out slower, in drops, and holes hold back more of it.
    public virtual bool ThickCum => false;
    // Share of what is too much for this kobold's full belly that stretches its stomach for good instead (Bottomless).
    public virtual float FullBellyStretchShare => 0f;

    // Eggs (see OvipositionSpot): lays its eggs as a clutch, quickly one after another for one energy (Clutch).
    public virtual bool LaysClutch => false;

    // Digested cum makes no egg mass, only energy, as if it were its own (Succubus; see CumConsumption).
    public virtual bool NoEggsFromCum => false;

    // Fat is burned into energy this many times faster (Furnace; see Kobold.BurnFat).
    public virtual float FatBurnMultiplier => 1f;

    // This kobold is being milked or lactates (milking table, Inflatee/Dairy cumming), on every client.
    public virtual void OnMilked() { }

    // ---------- Helpers for subclasses ----------
    protected List<Kobold> Partners() => KoboldContacts.GetPartners(Self);

    protected float BellyVolumeOf(string reagentName) {
        if (Self.bellyContainer == null || !ReagentDatabase.TryGetAsset(reagentName, out var reagent)) {
            return 0f;
        }
        return Self.bellyContainer.GetVolumeOf(reagent);
    }

    // Containers (bellies, machines) this kobold's dicks are inside right now.
    protected IEnumerable<GenericReagentContainer> ContainersInside() {
        foreach (var set in Self.activeDicks) {
            if (!set.inside || set.dick == null || !set.dick.TryGetPenetrable(out Penetrable hole) || hole == null) {
                continue;
            }
            GenericReagentContainer container = hole.GetComponentInParent<GenericReagentContainer>();
            if (container != null) {
                yield return container;
            }
        }
    }

    protected bool IsCumming() {
        foreach (var set in Self.activeDicks) {
            if (set.cumPulsesLeft > 0) {
                return true;
            }
        }
        return false;
    }
}
