![KoboldKare capsule](capsule_lg.png)

> **KoboldKare Kontinues** is an unofficial, modified fork of KoboldKare.
> It is not the original game and is not affiliated with or endorsed by its author.
> The original repository is [naelstrof/KoboldKare](https://github.com/naelstrof/KoboldKare).

This is the repository for KoboldKare, an adult game found on itch.io and Steam.

# What is different in Kontinues

Kontinues is a personal version with a reworked breeding system. The goal: you steer every trait in the
direction **you** want (bigger is not automatically better), crossing different kobolds is worth more than
cloning, and finished lines can be combined without losing what you bred.

**Compatibility**

- Saves from the original game load fine. New genes (trends, boosts) start at 0.
- Multiplayer only works with other Kontinues players. The gene data sent over the network has changed,
  so it does not mix with the original game.

## Breeding

The bred traits are breast, dick size, dick type, balls, body size and hue. Each of them is inherited from one
parent and has two genes besides its value.

Brightness, saturation, fat and dick shape are **not bred**. Each comes unchanged from one parent, 50/50,
with no dominance, trend or mutation.

### Dominance (0–255, neutral 128)

Decides which parent passes on a trait. The more dominant parent wins that trait in 20–80 % of the
children, never more and never less. Value, trend and dominance of a trait always come from the same
parent, so a finished trait stays intact.

Use it to combine lines: raise breast dominance on one kobold and dick dominance on the other, and after a
few eggs you get a child that has both.

### Trend (-1 to +1)

Each value has its own trend, which pushes it in a direction generation after generation.

- The trend changes over time: it fades a little each generation, follows the direction the value actually
  moved (momentum) and wobbles a bit at random.
- The stronger the trend, the more likely a **big jump** in that direction: 1 % without a trend, up to
  about 40 % at full trend.
- Pick the kobolds whose trend points where you want to go and the trait keeps moving.
- Large values grow in larger steps, so progress doesn't stall at high values.

### Crossing versus cloning

- **Cloning** (one parent) gives half the usual mutation: safe, but slow.
- **Crossing** gives more mutation the more different the parents are: from x0.5 for near-identical
  parents up to x1.5 for very different ones. The gene view shows the difference to you and the
  resulting mutation factor.

### Only bred values are permanent

Fruits, mushrooms and growth serum still work instantly, but their effect is now a **temporary boost** on
top of the bred value:

- Boosts fade at the same pace as the metabolism empties: by default 2 units per minute, so a full metabolism
  of 20 takes 10 minutes. You can change this with `/metabolism`.
- While the metabolism is full, juices don't add more boost.
- Boosts are **not** inherited. Children only get the bred value.

## Breeding tonics

Brew them in any container by mixing the ingredients in **equal parts**. Tonics don't react inside a kobold,
so cum in a belly stays cum. Drinking one changes the drinker's genes permanently, so the change is also
inherited.

| Tonic | Recipe | Effect per 40 units (one fruit) |
|---|---|---|
| Dick / Breast / Ball / Size **Dominance** Tonic | Cum + juice | dominance +26 |
| Dick / Breast / Ball / Size **Recessive** Tonic | Cum + mushroom juice | dominance −26 |
| Dick / Breast / Ball / Size **Growth** Tonic | Scrambled egg + juice | trend +0.2 |
| Dick / Breast / Ball / Size **Shrink** Tonic | Scrambled egg + mushroom juice | trend −0.2 |
| **Calming** Tonic | Cum + Love + Ice | per 60 units: every trend 0.2 closer to 0, every dominance 25 closer to 128 |

Which juice goes with which group:

| Group | Juice | Mushroom juice |
|---|---|---|
| Dick | Eggplant juice | Dick mushroom juice |
| Breast | Melon juice | Boob mushroom juice |
| Balls | Pineapple juice | Ball mushroom juice |
| Size | Growth serum | Mushroom juice |

Notes:

- Tonics have no limits of their own: five fruits' worth takes a neutral kobold all the way to dominance 255
  (or 0) and trend +1 (or −1).
- Tonics occupy their space in the metabolism **permanently**, so a kobold needs a bigger metabolism (yogurt,
  bred over generations) to drink a lot of them. Five fruits' worth takes 200. The gene view shows how much
  of the metabolism is permanent.

## Energy, fat and metabolism

- **Fat is an energy reserve.** While energy is below max, fat is burned at a steady pace: by default
  2 energy per minute, and 1 fat gives 0.8 energy. At full energy no fat is burned. Eating more than you need
  still turns into fat. Change the rates with `/fatburn`.
- Spending energy (orgasm, laying eggs, milking) no longer takes fat directly.
- **Yogurt** raises the metabolism by up to **40** per kobold over its life (original game: 20). Change it
  with `/yogurt`. Children get the average of both parents; clones keep the full value.

## Containers

- Every vessel holds **5x** as much: bucket 100, watering can 150, trough 300, bathtub 400 (the bathtub in
  the house 500).
- Containers from older saves are enlarged when the save loads.
- The bucket still throws 10 units per shot, so you can dose in steps of 10.

## Gene view (F3)

An overlay in the top left, always available, no cheats needed. **F3** shows or hides it (or `/geneview`),
and the choice is remembered. You don't need the scanner any more.

**Looking at a kobold** (or nothing, which shows yourself):

- One row per bred trait with:
  - **Value:** the bred value, with any temporary boost in purple.
  - **Trend:** blue goes up, orange goes down, grey means hardly any trend, bold means strong.
  - **Dominance:** a bar with a tick at neutral. Green means dominant, red means recessive.
- In grey: fat, brightness and saturation (not bred), max energy and grab count.
- Belly contents, metabolism fill and how much of it is permanent.
- When looking at another kobold: the genetic difference to you and the mutation factor their children
  with you would get.

**Looking at a container** (bucket, fruit, trough, ... within 5 m): its fill level and every ingredient
with its amount.

## Other changes

- Idle kobolds no longer turn back to their old facing direction.
- All git-sourced Unity packages are embedded in `Packages/`, so the project opens without fetching them.

## Commands

These are not cheats unless marked. They change the values for you, and the values are remembered between
sessions.

| Command | What it does |
|---|---|
| `/geneview` | Show or hide the gene view (same as F3). |
| `/metabolism [units per minute]` | How fast the metabolism empties and boosts fade (default 2). |
| `/fatburn [energy per minute] [energy per fat]` | How fast fat refills energy (default 2 and 0.8). |
| `/yogurt [amount]` | How much yogurt can raise a kobold's metabolism over its life (default 40). |
| `/sculpt ...` (cheat) | Adds dominance (`breastdominance`, `dickdominance`, `balldominance`, ...), trends (`breasttrend`, `dicktrend`, `balltrend`, `sizetrend`, `huetrend`), `grabs`, and `genes` to list all genes. |

## Building

- Unity **2021.3.45f2**.
- The breeding tonic assets are already in the repository. If they ever need to be recreated, use the
  editor menu *KoboldKare Kontinues → Create Breeding Tonics*.

## Licensing

KoboldKare is made out of many parts, and each part may or may not be licensed to you.
Please read [LICENSE](LICENSE) to ensure you have license to do what you want with desired assets.

## Contributing

You can learn how to contribute to KoboldKare by reading [CONTRIBUTING.md](CONTRIBUTING.md)
