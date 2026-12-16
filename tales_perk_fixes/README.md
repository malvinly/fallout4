# Tales from the Commonwealth Perk Fixes

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

Fixes two companion perks of **Tales from the Commonwealth** that make V.A.T.S. worse when they are meant to make it better. The proof is further down.

## What it fixes

Two companion perks made V.A.T.S. attacks cost **10% more AP**. With this fix they cost **~9% less AP**.

| Perk | Companion | Before | After |
| --- | --- | --- | --- |
| **Perfect Weapon** | R4-04 | 10% more AP per attack | ~9% less AP per attack |
| **Fox Hunting** | Audrey | 10% more AP per attack | ~9% less AP per attack |

~9% less AP per attack is the same as 10% more attacks from a full bar.

Nothing else changes. Perfect Weapon keeps its critical damage and Fox Hunting its damage with automatic weapons. Audrey's other perk and Birdie's perk have no such problem.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version and tested only on it. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- **Tales from the Commonwealth** (`3DNPC_FO4.esp`).

## Install

1. Download the zip from the Files tab of the mod's page on Nexus Mods.
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\Tales from the Commonwealth Perk Fixes.esp`.
3. Switch `Tales from the Commonwealth Perk Fixes.esp` on, after `3DNPC_FO4.esp`. It is a light plugin: it takes no full plugin slot.

## Good to know

- **Tested in game** with Tales from the Commonwealth 3.02: a bar that paid for 12 V.A.T.S. attacks paid for 14 with either perk and 15 with both.
- **No scripts.** It only changes one number in each of the two perks.
- **Existing saves:** expected to work when you already have a perk, as a perk's numbers are understood to be read from the plugin when the game loads. Not tested.
- **Other patches:** if another mod changes these two perks, the one loaded last wins.
- **The AP bar does not grow.** Each V.A.T.S. attack costs less, which is where the extra attacks come from. The perk texts are left as they are.

## The proof

**1. What the perks say in game**

- **Perfect Weapon:** "Thanks to your relationship with R4-04, your VATS AP and critical hit damage has increased by 10%."
- **Fox Hunting:** "Thanks to your relationship with Audrey, you receive 10% more Action Points in VATS and 10% more damage with automatic weapons."

**2. What the perks hold in the mod's plugin** (`3DNPC_FO4.esp`)

- Both: `Mod VATS Attack Action Points · Multiply Value · 1.1`

**3. Why that is a penalty**

- That entry multiplies what a V.A.T.S. attack costs, so 1.1 is 10% more AP per attack.

## Why 0.909

The texts promise 10% more AP in V.A.T.S. We read that as 1.1 times as many attacks from a full bar:

```
attacks = AP ÷ cost per attack
1.1 × attacks = AP ÷ (cost ÷ 1.1)
1 ÷ 1.1 = 0.909
```

So the fix multiplies the cost by 0.909: each attack costs ~9% less AP (1 − 0.909 = 0.091). A cost of 0.9, a full 10% less, would give 11% more attacks, a little more than the perk promises.

| The arithmetic for 210 AP and a 20 AP attack | Cost per attack | Whole attacks |
| --- | --- | --- |
| Without the perk | 20 | 10 |
| Perk as shipped (× 1.1) | 22 | 9 |
| Perk with this fix (× 0.909) | 18.2 | 11 |

That the perks were meant as a bonus is our reading. It rests on the perks' own texts and on the author's wiki, which lists them as "AP +10%" and "10% more Action Points in VATS".

## For developers

How the bug was read from the game and the mod's files, how the mod is built and released, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE) for everything in this repository. The download also holds two of Tales from the Commonwealth's records, changed as described above. Those are Kris Takahashi's, the licence does not cover them, and they are not in this repository: the build makes them from your own copy of the mod.
