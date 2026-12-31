![KoboldKare capsule](capsule_lg.png)

> **KoboldKare Kontinues** is an unofficial, modified fork of KoboldKare.
> It is not the original game and is not affiliated with or endorsed by its author.
> The original repository is [naelstrof/KoboldKare](https://github.com/naelstrof/KoboldKare).

This is the repository for KoboldKare, an adult game found on itch.io and Steam.

# What is different in Kontinues

Kontinues is a personal version with a reworked breeding system. The goal: keep a line you like stable,
change single traits on purpose, and get genuinely new traits from wild crosses.

**Compatibility**

- Saves from the original game load fine. Older Kontinues saves lose their dominance, trends and old tonics.
- Multiplayer only works with other Kontinues players. The gene data sent over the network has changed,
  so it does not mix with the original game.

## Breeding

### A child is a copy of one parent

Every child is a **whole copy of one parent** (50/50), with small variations (about ±3 %). Nothing is
blended, so nothing waters down: stomach, metabolism, energy and everything else stay what they were.

- **Same line (A + A):** you get A again.
- **Cross (A + B):** you get A or B, and sometimes a **mutant**.
- **Stomach:** every newly spawned kobold (your own too) starts with a stomach of 40. Bred children inherit it.
- **Dick or not:** a child copied from a parent with a dick is born without one in 20 % of cases; a child
  copied from a parent without one gets the partner's dick in 20 % of cases. If neither parent has one, neither
  does the child.
  Mutants skip this roll.

### Mutants

The more different the parents are, the more likely a mutant: 0.5 × the difference shown in the gene view,
at most **30 %**. Identical parents: 0 %, 20 % different: 10 %, 40 % different: 20 %, from 60 % different:
30 %. A mutant gets, a third of the time each, **only a normal mutation** (below), **only a keyword** (see
Keywords) or **both**. The difference counts breast, dick size, balls, size, colour, dick type and species; stomach,
metabolism and energy are left out of mutations entirely (they never mutate either). A mutant is a copy like
any other child; a normal mutation means:

- in **half of the mutants** the **dick type** (about 70 %) and/or **species** (about 50 %, only with other
  species installed) changes, at least one of the two; such a mutant always has a dick (one copied from a
  parent without one gets one). The other half keeps dick type and species and only mutates the rest below,
- its **colour** changes in about 30 % of mutants (new hue, brightness and saturation),
- at least one body trait (breast, dick size, balls, size) moves a lot: up in 65 %, down in 35 % of cases,
  sometimes a second one too. A trait with a **boost or shrink juice** is **3x as likely** to be the one, and
  leans the juice's way: a shrink juiced trait mutates down in 65 %, up in 35 %:

| Strength | Chance | Change |
|---|---|---|
| noticeable | 60 % | 25–50 % |
| strong | 30 % | 50–100 % |
| extreme | 10 % | up to 4x, or down to a quarter |

The gene view marks what mutated, coloured by how strong it was: **★ mutated** (gold, noticeable),
**★★ strong** (orange) or **★★★ extreme** (magenta), with ▲ if it grew and ▼ if it shrank. Kobolds that
mutated before this existed show ★ mutated or no arrow. Use breeding juices to take a mutant's new trait into
your line.

### Keywords

Keywords are rare traits a kobold can **only get by mutation**: **two thirds of mutants** get one (half of
those also get a normal mutation, the other half only the keyword), all keywords equally likely. The keyword
brings its own changes (see the table). A kobold has at most one keyword; a new one replaces the old.

- A keyword is passed on **only between close relatives**: the child must copy the parent with the keyword, and
  both parents must differ by **less than 25 %** (the gene difference without dick type, so a clone that only got
  a dick still counts). Otherwise the child has no keyword. So you can still breed keyword lines with others, but
  only with partners chosen on purpose. Children of clones still roll the normal dick change,
  so an Inflatee line can get Inflatees with a dick.
- Minimums apply only at the mutation itself; juices can move the value anywhere later.
- The gene view shows the keyword below fat and grabs, with ★ if it came from this kobold's own mutation.
  What a keyword adds to breasts, dick or balls right now (Swell, Inflatee, Mirror, Throb) is part of the purple
  bonus next to the value, together with what fruits add.

| Keyword | At the mutation | In play |
|---|---|---|
| **Inflator** | gets a dick, balls extreme up, at least 30 | cumming into a kobold overfills its belly like the inflator pump: the partner's stomach grows for good |
| **Inflatee** | loses its dick, stomach extreme up, at least 40 | breasts +1 point per 2 units of cum and eggs in the belly (a temporary bonus), and it lactates when it cums, like on the milking table |
| **Cannon** | gets a dick, dick size extreme up, at least 30 | cums in one long gush: an eighth as many pulses, each eight times as much and about three times as long, and each pulse's stream lasts the whole pulse so they join; 1.5x the load |
| **Swell** | gets a dick | dick grows with the cum bar, just before cumming by half the ball size in points, and shrinks back with it spurt by spurt while cumming (looks only) |
| **Chameleon** | new colour | takes on the last partner's colour over 5 minutes (looks only, the gene stays) |
| **Sensitive** | breasts noticeably up | +0.5 stimulation per second while held: carried, held with the precision grab (shift) or pinned |
| **Echo** | – | when it cums, its partners cum too (if they have energy and aren't recovering) |
| **Hot** | – | kobolds within 5 m get +0.2 stimulation per second, and their arousal feeds it back: per stimulation point of everyone nearby ("heat" in the gene view) it gets +0.002 energy per second and +0.5 on breasts, dick and balls (a temporary bonus that follows the heat over a few seconds), and its heat store fills by 0.02 per second. Every kobold that cums within 5 m adds a burst: a quarter of a wave, plus 1 % of a wave per point of its balls (small balls: many small bursts, big balls: a big one). Once the store holds what Hot would need to cum, it goes out as a heat wave for Hot alone: 5 to 10 % of its cum bar and a long leak of precum (a normal spurt or drop from the dick and the vagina that keeps running three times as long; a dick inside a hole gives it into that hole). More than a full store makes a stronger wave (more arousal, longer running), at most twice as strong; the rest stays for the next wave. The others only get the slow arousal, so it can't run away ("wave 40 %" in the gene view) |
| **Aphrodisiac** | gets a dick, balls noticeably up | cum in a kobold's belly gives it 0.5 stimulation per unit |
| **Nourishing** | gets a dick, balls noticeably up | cum in a kobold's belly gives it 0.1 energy per unit |
| **Hyper** | gets a dick, balls strongly up | pent up: the balls grow +10 % per minute since it last came, up to 3x after 20 minutes (a temporary bonus), and its own stimulation comes faster by the same factor; bigger balls give a bigger load. After cumming the balls shrink back within seconds. The gene view shows "pent up x2.4" |
| **Leaker** | gets a dick | while inside, leaks 2 % of its ball size in cum per second into the partner |
| **Tight** | – | whoever is inside it gets twice the stimulation from thrusting |
| **Tease** | – | its partners can't get past 95 % of what they need to cum until it has come (then they're free while it recovers). Being held back builds up: +5 % per second up to 3x ("held back x2.1" in the gene view); with a dick the balls grow by that much (a temporary bonus, so the load is bigger), without one the kobold makes that much more love when it cums. Cumming empties it, let go without cumming it fades slowly. The stimulation a held-back partner can't take goes to the Tease, so it cums sooner the more it holds them back |
| **Succubus** | energy strongly up | feeds on cum: digests 1 extra unit of cum per second, makes no eggs from cum (all of it counts as its own), gets food energy plus 0.3 energy per unit, and every 20 units it digests make love (10 love into a heart nearby, or a new heart; "love 12/20" in the gene view) |
| **Throb** | gets a dick, balls noticeably up | while cumming, the dick swells up to 30 % bigger with every pulse (looks only) |
| **Mirror** | – | during sex it slowly takes on its partner's dick, ball and breast size as they look right now, bonuses included (about 8 seconds), and slowly goes back afterwards; the mirrored balls also give the load. Another Mirror is mirrored without its bonus |
| **Thick** | gets a dick, balls noticeably up | its cum is so thick it hardly runs out: every hole holds back twice as much of it, and it runs out three times slower (out of a hole that held it back as well as out of a male), in a thick drop every 1.5 seconds instead of a stream |
| **Bottomless** | stomach noticeably up | when its belly is full, a quarter of what is too much stretches its stomach for good (and goes in); the rest runs out as usual |
| **Dairy** | breasts noticeably up | the breasts fill up over time, +10 % per minute up to 3x after 20 minutes (a temporary bonus; the gene view shows "full x2.4"); lactates when it cums, and by itself after 2 minutes at full. Milking or lactating empties them over about 10 seconds; fuller breasts give more milk |
| **Gusher** | – | when it cums, love gushes out of its vagina in 16 spurts over about 8 seconds and fills what it hits (females and futas) |
| **Clutch** | stomach noticeably up | keeps all its eggs inside until it cums, then lays the whole clutch at once, wherever it is: the egg mass is split into small eggs like a breeder's (Clutch replaces breeder, they don't add up), one every second. With a dick in the hole they wait until it is out. It doesn't use nests. The gene view shows how many eggs are waiting ("4 eggs") |
| **Furnace** | – | burns its fat into energy four times as fast (same loss, only while energy isn't full) |

Partners are kobolds connected dick-in-hole, either way round.

For modders: each keyword is one file in `Assets/KoboldKare/Scripts/Keywords` (a `KeywordBase` subclass with
its mutation part, numbers and effects); `KoboldKeywords.cs` lists them and explains how to add one.

### Breeders

Half of all kobolds are **breeders**. It is not inherited: every child is a breeder by a 50/50 coin flip,
whatever its parents are.

- **Breeders** lay many small eggs of up to 10 units, **wherever they are**: one about every 6 seconds as long as there
  is egg mass (they can still use a nest). With a dick in the hole the egg waits. Each egg is its own child, so more
  children per mating (and more chances for a mutant).
- **Everyone else** (except *Clutch*, see Keywords) needs a nest and lays as in the original game: an egg takes all the egg mass there is at that moment.
- Laying is free; making the egg mass costs the energy (see *Bananas make eggs*). Egg size doesn't change the child.
- A kobold laying an egg gets only 10 % stimulation: eggs often get stuck and slide back and forth, which made
  kobolds keep cumming (and losing energy) while laying.
- The gene view marks breeders with *Breeder*. Kobolds from older saves get it once by chance.

### Female, male and futa

Every kobold is **female** (no dick), **male** or **futa** (both with a dick). The gene view shows which.

| | Dick | Usable vagina | Lays eggs | Cum in the belly |
|---|---|---|---|---|
| **Female** | no | yes | yes | slowly runs out; with potassium it becomes egg mass |
| **Futa** | yes | yes (the original game closed it with a dick) | yes | slowly runs out; with potassium it becomes egg mass |
| **Male** | yes | no | no | runs back out once no dick is inside: a lot at first, then slower (half of it every 20 seconds), out of the holes it came in through; the last bit is digested like the kobold's own cum (energy, no eggs) |

- A child without a dick is female. Whether one with a dick is male or futa is **not inherited**: a 50/50
  coin flip for every child, like breeder.
- Random new kobolds: about 40 % female, 30 % male, 30 % futa.
- Kobolds with a dick from before this existed are futas, so they keep laying eggs as before.
- `/sculpt {self,target} sex {female,male,futa}` (cheat): female removes the dick, male/futa give the first
  dick type if there was none.

### Too much cum

When a kobold cums into another one, what fits into the belly goes in as always. What is too much for a
full belly no longer just vanishes: the hole it came in through holds it back until about half a second
after the dick is out. Then about half gushes out at once, three smaller bursts follow in time with the throbbing (the
kobold throbs for it even if it isn't aroused), and the rest trickles out in drops over about 20 seconds. Only what the
hole can't hold either runs out right away:

| Dick is in the … | Holds back up to … | More than that … |
|---|---|---|
| **mouth** | half the stomach size | runs out of the anus |
| **anus** | half the stomach size | runs out of the mouth |
| **vagina** | the stomach size | runs out beside the dick |

While cum is held back, the belly looks bigger, the HUD stomach bar grows past its end (lighter block) and the gene
view shows it next to the belly, per hole.

If the other end is plugged by a dick too, it runs out beside the dick. An **Inflator** stretches the belly
instead, so nothing is ever too much. Only kobold dicks count, not toys or machines; cum from buckets, food
and the like works as before.

### Cum stays cum

Cum in the belly no longer turns into eggs by itself and isn't digested. While no dick is inside the kobold it slowly runs
back out in drops: half of it every 5 minutes (Thick three times slower), but at least half a unit per minute. Males empty
much faster, and a Succubus digests it, as before.

### Bananas make eggs

**Potassium** (bananas) turns partners' cum in the belly into egg mass while it is digested: 1 potassium + 1 cum = 4 egg
mass. A banana has 20 potassium, so it makes up to 80 egg mass: 8 small breeder eggs.

- It costs 1 energy per 5 cum, 4 for a whole banana. It never takes the last energy: at 1 energy it only goes on slowly.
- Egg mass takes more room than the cum it came from. In a full belly it pushes cum out, the same way as too much cum.
- Potassium digested without cum in the belly is lost. Cum a hole is still holding back doesn't turn into eggs.
- Potassium and water no longer explode inside a kobold (in buckets and bombs they still do).

### Every egg knows its father

The original game only remembered whoever came in last: all cum and egg mass in the belly counted as theirs.
Now the belly keeps track of every partner:

- Each partner's cum turns into egg mass of their own.
- Eggs are laid oldest egg mass first. A breeder's small eggs follow the order the partners came in;
  a big egg's father is the partner who gave most of its egg mass.
- This is saved with the kobold. Egg mass of unknown origin (older saves, `/sculpt ... impregnate`) uses
  the last partner, as before.

**Own cum makes no eggs.** A kobold's own cum in its own belly (for example from cumming while laying eggs)
only runs out again. It doesn't make egg mass and doesn't make the kobold the father.

### Only bred values are permanent

Fruits, mushrooms and growth serum still work instantly, but their effect is now a **temporary boost** on
top of the bred value:

- Boosts fade at the same pace as the metabolism empties: by default 2 units per minute, so a full metabolism
  of 20 takes 10 minutes. You can change this with `/metabolism`.
- While the metabolism is full, juices don't add more boost.
- Boosts are **not** inherited. Children only get the bred value.

## Breeding juices

A juice sets one trait of the drinker for **all of its children**, whichever parent the rest of the child is
copied from. Brew juices in any container by mixing the ingredients in **equal parts**. They don't react
inside a kobold, so cum in a belly stays cum.

| Juice | Recipe | Effect on the trait at full strength |
|---|---|---|
| **Inherit** juice | Cum + ingredient | always comes from the drinker |
| **Boost** juice | Scrambled egg + ingredient | drinker's value + 25 % of the partner's value |
| **Shrink** juice | Boost juice + Mushroom | drinker's value − up to 50 %: the smaller the partner's value, the more |

So the partner decides how big the step is: boost with a well-endowed partner for a big step, with a small
one for a small step.

| Trait | Ingredient | Juices |
|---|---|---|
| Breast | Melon juice | inherit, boost, shrink |
| Dick size | Eggplant juice | inherit, boost, shrink |
| Balls | Pineapple juice | inherit, boost, shrink |
| Size | Growth serum | inherit, boost, shrink |
| Colour | Love | inherit only (cum + love) |
| Dick type (and shape) | Dick-shrink | inherit only (see below for changing the shape) |
| Species | Ice | inherit only (cum + ice) |

Only traits you can see have juices: there are none for stomach, metabolism and energy.

Notes:

- **Strength** grows with the amount: 40 units (one portion of each ingredient) is full strength, 20 units is
  half (half the boost or shrink step, a 50 % chance for inherit). A kobold takes up at most 40 of each juice;
  the rest stays in its belly.
- Juices stay in the metabolism **for good**, so a kobold needs a bigger metabolism (yogurt) to carry several.
  A juiced kobold is a breeding tool for life. Its children start without juices.
- If both parents carry a juice for the same trait, chance decides whose counts.
- A trait set by an **inherit** juice doesn't mutate. Boost and shrink juiced traits do, and mutations prefer
  them (see Mutants).

### Dick shape juices

These two change the **drinker itself, for good**, and so its children too: the bred dick shape (the value
shown as "Dick shape" in the gene view, 0 to 20) moves **1 point per 10 units**. Small values are short and
thick, big values long and thin. The juice is used up and doesn't stay in the metabolism.

| Juice | Recipe | Effect on the drinker |
|---|---|---|
| **Dick Stretch Juice** | Scrambled egg + Dick-shrink | +1 per 10 units: longer and thinner |
| **Dick Squash Juice** | Dick Stretch Juice + Mushroom | −1 per 10 units: shorter and thicker |

## Energy, fat and metabolism

- **Fat is an energy reserve.** While energy is below max, fat is burned at a steady pace: by default
  2 energy per minute, and 1 fat gives 0.8 energy. At full energy no fat is burned. Eating more than you need
  still turns into fat. Change the rates with `/fatburn`.
- Food and drinks give **2x** the energy of the original game. Change it with `/foodenergy`.
- **Digestion** no longer trickles on forever: the belly digests a fixed amount per minute plus a weaker
  half-life (the original half-life stretched 2x). For an ingredient with a 60 s half-life: 5 units take about 30 s,
  20 units about 1.5 min, 100 units about 4.5 min. Faster ingredients stay faster. Change it with `/digestion`.
- Spending energy (orgasm, making eggs, milking) no longer takes fat directly.
- **Exhaustion:** a kobold with less than 1 energy left after cumming collapses and stays down until it has more
  than 1 energy or has recovered from cumming (about 4 minutes). Resting alone only brings back
  about 1 energy; more takes food in the belly or fat to burn, so a kobold with neither stays down longer.
  Your own kobold gets up as soon as it is back at 1 energy. A collapsed kobold keeps throbbing until it is back at
  1 energy, weaker and weaker, and as long as it lies there it looks worn out but very happy: a big smile, heavy
  eyelids, panting that calms down. Little hearts rise around its head, several at first, then one every few seconds (looks
  only, nothing to collect).
- **Sex face for both:** the kobold taking a dick shows the sex face too, not only the one whose dick is inside. In a nest or machine it falls once it is out, carried once it is put down.
- **Yogurt** raises the metabolism by up to **40** per kobold over its life (original game: 20). Change it
  with `/yogurt`. Children get the value of the parent they are copied from.
- **Cum bar** in the HUD, below the metabolism bar (the erection icon). The frame is as long as one orgasm gives,
  which is the ball size (per dick, 3 pixels per unit), so it grows with the balls. It fills with arousal and empties pulse by pulse
  while the kobold cums; after cumming it stays empty until arousal builds up again. Without a dick it has a fixed length (20 units) and
  just shows how close the kobold is to cumming.
- **Bigger balls take longer to cum:** a kobold (females too, by their ball gene) needs 10 × (balls ÷ 10)^0.785 stimulation points
  (original game: always 10). Balls 10: 10, balls 30: 24, balls 100: 61, balls 250: 125, balls 3: 3.9, so big
  balls take longer, but less than in step with their size, and tiny balls cum almost at once. The pause
  after cumming is unchanged. A kobold without a dick makes as much love as the arousal it took (balls 10: 10 love,
  balls 30: 24).
- **The balls as they are right now count:** load, cum bar and what it takes to cum use the ball size including
  everything temporary (fruits and keyword bonuses such as Hyper and Mirror), i.e. the value plus the purple
  bonus in the gene view.
- **Arousal makes the dick harder:** whenever the cum bar rises, the erection gets a push (as much as the bar
  rose: filling the whole bar adds a full erection).
- **A very aroused dick stays hard:** from 85 % of the cum bar on it is fully hard. As the bar falls from 85 % to
  50 % (after pulling out, say) it may get softer, but only to half: the erection never drops below a line from
  100 % (bar at 85 %) to 50 % (bar at 50 %). The line only counts on the way down, after the bar was at 85 %;
  rising from below, nothing happens at 50 %. Below 50 % (or after cumming) it goes soft on its own as before. It
  is only a floor: rubbing and thrusting still make it harder. A dick below it (soft when the bar reaches 85 %)
  swells up over a few seconds (soft to fully hard in 10) instead of jumping. Softening by hand always works (when
  you let go, it gets hard again up to the line within a second or two). Throbbing comes on top.
- **Throbbing:** from half the cum bar on, the dick throbs: it slowly goes a bit softer, then quickly gets fully
  hard again (with a small bulge running along the shaft, the dick's cum shapes, faintly) and holds a moment. Up to
  three quarters of the bar the throbs get deep and powerful (12 % up to 30 % softer, a cycle of about 3 seconds
  getting to 2); from there to cumming they get short and urgent (faster, up to about 1.2 a second, but shallower
  again, down to 10 %). Not while cumming.
  The bar is added to the player prefab by `KoboldKare Kontinues > Create Cum Bar`.
- **Holes throb too:** from half the cum bar on, the vagina and the anus (of every kobold, males too) contract in the
  same build-up as the dick, and open up in between (the vagina twice as much as the anus). Every contraction
  stimulates a dick inside; while cumming there are five strong ones. The lower belly of females and futas tenses
  along with it, but not while anything (dick, toy, egg) is inside the kobold.
- **Moving on their own during sex:** kobolds move their hips by themselves, just as you do with the hip key and
  the mouse, so the stimulation, throbbing and cumming follow from it.
  - *Thrusting* (its dick is inside a hole): the rhythm follows the cum bar like the throbbing: up to three
    quarters of the bar slow, deep strokes getting faster and deeper (0.7 up to 1.3 a second), from there to
    cumming fast, shorter ones (up to 2.3 a second). Each stroke is a quick push in and a slower pull back.
  - *Receiving* (another kobold's dick is in its vagina or anus; with one in the mouth the hips stay still): while the other one thrusts (on its own or moved by a
    player), it meets every stroke, a bit less deep and slightly behind. While the other one keeps still, it moves
    on its own instead (riding, pushing back), in the same rhythm, a bit less deep. Either way it pushes towards
    the other kobold, in front or behind. A kobold that is in someone and has someone in itself thrusts.
  - Every kobold has its own pace and every stroke is a bit different. It pauses after cumming (until the cum bar
    is back at zero), without energy and while exhausted.
  - Kobolds nobody controls: switched one by one by **looking at one and pressing F6**; new kobolds have it on.
    Saved with the kobold. Your own kobold only if you turn it on (**F5** or `/autothrust`); it stops while you
    steer the hips by hand. The gene view shows the setting in its top line.
- **Crouching:** kobolds nobody controls can crouch like the player. **Look at one and press F7**: it crouches and stays
  down until you press F7 again (saved with the kobold). Breeders and *Clutch* kobolds also crouch on their own to lay
  eggs without a nest and stand up afterwards; your own kobold doesn't, you decide that yourself. They go down and up
  softly, in a bit over a second.
- **Precum:** from 85 % of the cum bar on (not while recovering after cumming), a dick that has been out of every
  hole for 5 seconds gives a small spurt of clear precum every 3 to 6 seconds and dribbles a little more for half
  a second to a second. How much depends on the dick size (as it looks right now), not the balls: about 0.6 per
  spurt at the average size of 10, plus 40 % of that as dribble. A vagina with nothing inside for 5 seconds drips
  (0.3 every 2 to 4 seconds). Precum fills what it lands on, like a bucket. **Drunk**, it goes into the
  metabolism and makes the cum bar rise faster: 5 % per unit, without a cap (only the size of the metabolism
  limits how much fits: twice as fast at 20 units, the default metabolism), fading as the metabolism empties (the gene view shows it in purple). Leaking costs nothing.
  The reagent is created by `KoboldKare Kontinues > Create Precum`.

## Containers

- Every vessel holds much more: bucket 100, watering can 600, trough 1200, bathtub 400 (the bathtub in
  the house 500).
- Containers from older saves are enlarged when the save loads.
- The bucket still throws 10 units per shot, so you can dose in steps of 10.
- **Feeding by hand:** aim the crosshair at another kobold up close (within 4.5 m; the held bucket itself is ignored)
  and use the bucket or trough: instead of throwing,
  it pours 10 units straight into its mouth. Nothing is lost or shared with things nearby,
  so 4 clicks give a full 40-unit breeding juice.
- **Streams speed up the longer they run:** the watering can (and every other stream, e.g. grinder, blender,
  milking table, shower) starts at 4 units per second as before and reaches 20 per second after 5 seconds.
  A short click still pours a fine trickle.
- Food shown in a bucket or trough (e.g. a cake) has a fixed size that depends on the container, not on how
  full it is: in the bucket it is as small as the smallest cake of the original game, in the trough a bit bigger.

## Gene view (F3)

An overlay in the top left, always available, no cheats needed. **F3** (or `/geneview`) switches it from the
default view to the details, then off, then back to the default view; the choice is remembered. You don't need
the scanner any more.

**Looking at a kobold** (or nothing, which shows yourself), default view:

- Boobs, dick, balls and size (each name in its own colour: light green, eggplant, pineapple, dark
  green): the value with any temporary boost in purple, the breeding juice as a coloured sign (green ● inherit,
  blue ▲ boost, orange ▼ shrink) and a mutation as coloured stars with its direction (gold ★ noticeable,
  orange ★★ strong, magenta ★★★ extreme; ▲ grew, ▼ shrank). Then fat (yellow).
- Sex (coloured), *Breeder* (pink) and grabs.
- Arousal (*Arousal 7.2/10*, *Arousal recovering* after cumming).
- The keyword with what it shows about itself right now (e.g. *heat 23 · wave 40 %*), without its description.
- What is in the belly.

Details:

- The same names, colours and order, with every trait (boobs, dick, balls, size, fat, then metabolism, stomach,
  energy, colour, dick type, species): value, the juice written out with its strength in percent (absorbed
  amount / 40), and the mutation written out.
- Brightness, saturation and dick shape; sex, breeder (many small eggs) and grabs; auto thrust on or off.
- Arousal: stimulation against what it needs to cum (*Arousal 7.2/10*, *recovering* after cumming; exact only for
  your own kobolds in multiplayer), with being held back by a Tease and the precum bonus in purple.
- The keyword with its status and its description.
- Belly contents, metabolism fill and how much of it is taken by juices.
- When looking at another kobold: the genetic difference to you and the chance of a mutant child with you.

Long lines wrap inside the box.

**Looking at a container** (bucket, fruit, trough, ... within 5 m): its fill level and every ingredient
with its amount.

**HUD bars:** energy, belly, metabolism and the cum bar show their numbers at the start of the bar, e.g.
*3.2/5*. The cum bar shows the load against the ball size (without a dick: arousal against what it takes to cum).

## Shop

- The random equipment slots of the shop (on any map; on MainMap++ the main shop) can now sell filled containers, each
  at its own price, with name and amount above the price:
  - **Food in bulk:** cake, banana split and pineapple popsicle, as a bucket of 100 or a trough of 600 units.
    Price: twice what the food sells for (cake 1000 / 6000, banana split 800 / 4800, popsicle 400 / 2400).
  - **Every breeding juice:** a bucket of 40 units (one full dose; for the dick shape juices 4 points) for 400.
  - Prices are well above what the contents sell for, so buying to resell doesn't pay.
- Every shop item shows its name above the price, made readable from its prefab name (e.g. "LV Nipple Patches").
- Each random slot shows something no other slot shows, as long as there are enough allowed items to go around;
  with too few, the doubles spread evenly.
- **Shop menu (F4):** lists everything the random shop slots can sell, grouped by mod, with a checkbox per mod
  and per item. Unchecked items no longer show up; a slot showing one picks something else right away. The
  choice is remembered for every save. If everything of a kind is unchecked, slots pick from everything again
  rather than stay empty. The mouse is free while the menu is open; F4 or Esc closes it.
- The **Reroll shop** button at the top of the F4 menu makes every random slot that has something on offer pick
  again, for free (sold-out slots keep waiting for their restock). In multiplayer only the host can reroll.
- The shop items are created with `ShopBucketSetup` (menu *KoboldKare Kontinues > Create Shop Buckets*, or
  batchmode `-executeMethod ShopBucketSetup.CreateAll`).

## Other changes

- **The shift hand can rub kobolds:** move the hand over the same spot (move the mouse while holding shift).
  Dicks have no hitbox, so the hand goes onto a dick's surface when the mouse is just over it.
  Rubbing a dick gives stimulation (1.5 per metre rubbed) and makes it harder, like thrusting. Rubbing the
  breasts gives a little stimulation and squeezes out a spurt of milk every 0.4 metres (a twelfth of a milking,
  filling what it hits); like the milking table, a milking's worth of spurts costs one energy.
- **Hitting the right hole:** a dick goes for the hole it points at (the one closest to the line straight out of
  it), no longer the one nearest to where its tip would be, which made long dicks land at random or swing between
  holes without going in. It only looks within its own length, and only switches when another hole is clearly
  better. The dicks of the kobold you control go for the hole nearest to the spot you look at (within 35 cm); a
  hole that opens away from you counts as a bit further off, so from the front you get the vagina, from behind
  the anus. Look elsewhere and they pick the hole they point at. The dick still bends to the hole smoothly.
- Idle kobolds no longer turn back to their old facing direction.
- Opened star doors stay open after loading a save (the original game brought them back on every reload).
- Plants load correctly: a plant that had just grown a kobold broke loading and then saving, and plants no
  longer spawn their fruit or kobold a second time when a save loads.
- All git-sourced Unity packages are embedded in `Packages/`, so the project opens without fetching them.

## Commands

These are not cheats unless marked. They change the values for you, and the values are remembered between
sessions.

| Command | What it does |
|---|---|
| `/geneview` | Switch the gene view: default, details, off (same as F3). |
| `/autothrust` | Switches moving on its own during sex for your kobold (same as F5). Other kobolds: look at one and press F6. |
| `/metabolism [units per minute]` | How fast the metabolism empties and boosts fade (default 2). |
| `/fatburn [energy per minute] [energy per fat]` | How fast fat refills energy (default 2 and 0.8). |
| `/yogurt [amount]` | How much yogurt can raise a kobold's metabolism over its life (default 40). |
| `/foodenergy [multiplier]` | How much energy food and drinks give compared to the original game (default 2). |
| `/digestion [fixed per minute] [half-life factor]` | How fast the belly digests (default 10 and 2), with example times. |
| `/sculpt ...` (cheat) | Adds `grabs`, `breeder` (`set 1`/`set 0`, or toggle), `keyword <name>` (or `none`; only sets the keyword, without its mutation), `sex {female,male,futa}`, and `genes` to list all genes. |
| `/breedtest [count]` (cheat) | Simulates children of you (laying the egg) and the kobold you look at, with your current juices, and shows averages, ranges, mutants and keywords (incl. whether you count as clones). Changes nothing. |
| `/testmode [on\|off]` (cheat) | Unlocks all contracts and star doors and makes plants grow in seconds, for testing. While it is on, a performance log is written once a second (frame times, kobolds, streams, time of the mod's own systems) to `perf/` in the game's save folder (`%USERPROFILE%\AppData\LocalLow\Naelstrof\KoboldKare\perf`). |

## Building

- Unity **2021.3.45f2**.
- The breeding juice assets are created by the editor menu *KoboldKare Kontinues → Create Breeding Juices*
  (or batchmode `-executeMethod BreedingJuiceSetup.CreateAll`). It also removes leftovers like the old
  tonics.

## Licensing

KoboldKare is made out of many parts, and each part may or may not be licensed to you.
Please read [LICENSE](LICENSE) to ensure you have license to do what you want with desired assets.

## Contributing

You can learn how to contribute to KoboldKare by reading [CONTRIBUTING.md](CONTRIBUTING.md)
