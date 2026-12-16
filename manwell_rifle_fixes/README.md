# Manwell Rifle Fixes

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

Bug fixes for the Creation Club's **Manwell Rifle** and **Manwell Carbine**. Fixes only: no new parts, no recipes, no change to base damage.

Each fix aims to restore what the set's author intended, in our opinion: it uses the set's own parts and values, or the base game's, and invents nothing. The reasoning is further down.

![Before and after on the Rifle's Short Ported Barrel: the fitted Short Night Vision Scope is missing, then shows](../docs/manwell_rifle_fixes/images/scope-before-after.jpg)

## What it fixes

**Manwell Rifle**

- **Poor aim and recoil.** The stock is built into the barrel, so the game never counted it. Each barrel now has the handling of the set's own Marksman's Stock: steadier aim, less recoil, a harder bash, and that stock's costs (more AP per V.A.T.S. shot, slower to raise the sights).
- **Scopes missing on the Short Ported Barrel.** They now show.
- **Stock out of place on the Medium Barrel.** It now lines up.
- **Other Creations' weapon paints listed for it.** No longer listed; the Rifle has no paint slot.

**Manwell Carbine**

- **Full Stock showed the short stock.** It now shows the full one.
- **Lucky Marksman's Stock broke the gun's range.** Two stray range entries, which no other weapon part has, are removed. In our view they are the cause.
- **Lucky Carbine missing its engraved finish.** The set includes the finish but never applies it. It is now applied.

**Both**

- **Standard Receiver fired two projectiles.** Now one.
- **NPCs were given .44 ammo for these .308 guns.** Now .308.
- **Drum Magazine lacked the reload tag** the base game's drum magazines have. Added; no visible change.

**Not changed:** the guns' base damage, the quest, and the two shotgun receivers that cannot be crafted.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- The Creation Club's **Manwell Rifle Set**.

## Install

1. Download the zip from the Files tab of [the mod's page on Nexus Mods](https://www.nexusmods.com/fallout4/mods/112680).
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\Manwell Rifle Fixes.esp`.
3. Switch `Manwell Rifle Fixes.esp` on. It is a light plugin: it takes no full plugin slot.

## Good to know

- **Built for the set as downloaded in December 2026.** If Bethesda updates the set, these 14 records keep their values until this mod is updated.
- **No scripts.** It only changes 14 of the set's records and three of its meshes.
- **Existing saves:** not yet checked whether a gun you already own picks up a fix before you refit the part.
- **Other Manwell patches:** if another mod changes the same parts, the one loaded last wins for each part.
- **Community Fixes Merged 4.7.6** includes two of the same mesh fixes (full stock, scope) and none of the 14 records. The meshes are identical, so either copy gives the same result.
- **The finish comes with the Lucky Marksman's Stock.** Move the stock to another Manwell Carbine and the finish goes with it. A Lucky stock you build at a workbench carries it too.
- **The ammo fix only matters** when an NPC carries one of these guns.
- **The two guns and twelve changed parts are named and described in English** in every game language.

## Why we think this matches the author's intent

This is our opinion. It rests on four things:

- **Nothing is invented.** The stock handling comes from the set's own Marksman's Stock. The full stock is the set's own mesh, shipped but never used. The finish is the set's own, made for the Carbine but never attached. The ammo and the reload tag are what the base game's Hunting Rifle and drum magazines use.
- **Where the set disagrees with itself, we follow the majority.** 24 of its 26 receivers fire one projectile. Six of the Rifle's seven barrels agree on the scope point and the stock's height.
- **The Lucky stock now matches its description.** Without the two stray entries it is the Marksman's Stock plus 2 Luck, which is all the description claims.
- **One judgment call: the Rifle's stock.** We gave it the whole Marksman's Stock, costs included. A V.A.T.S. shot costs 20% of the base AP cost more than before, the same as that stock costs on the Carbine. We did not add the stock's weight. The Rifle's base weight is 8 against the Carbine's 5, which we take to already include its built-in stock, so adding it would count the stock twice. The set's files do not say this outright; it is our reading of the numbers.

## For developers

How each fix was read from the set's files, how the mod is built and released, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE) for everything in this repository. The download also holds 14 of the set's records and three of its meshes, changed as described above. Those are Bethesda's, the licence does not cover them, and the meshes are not in this repository: the build makes them from your own copy of the set.
