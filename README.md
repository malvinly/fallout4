# Fallout 4 mods

My mods for Fallout 4. Each mod is a folder at the top of this repository, and each is independent of the others. A mod's `src` folder holds its source code and its `test` folder the tests that run without the game. The `docs` folder holds the Nexus descriptions. The files to install are in the zips under [Releases](../../releases), each built from the tagged source; beside each is a zip of that source with CommonLibF4 included. Manwell Rifle Fixes, Tales from the Commonwealth Perk Fixes and Settler Built Settlements Preview are the exceptions: their downloads hold other authors' work (meshes made from the Creation's own; two records of the mod; the layouts of the building plans, and in its optional file copies of models of the game and of the mod), so they are on Nexus Mods only, and only their source is here.

They are built for game version 1.11.240 (Steam). Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work. Settler Built Settlements Preview and Codsworth Stuck Fix are the exceptions: they are built for 1.10.163, the first is not tested on the others, and the second is not needed on 1.10.984 and 1.11.240.

## Quest Savant

Listen up, maggot! Idiot Savant is a lottery ticket, not a battle plan. Anything that pays XP gets a small chance to multiply it. On a kill? A pleasant surprise. On a quest, where it would pay the most at once? The same lousy odds as everywhere else. So you reload a save before every turn-in and fish for the Vault Boy. That is a waste of perfectly good time, and Uncle Sam did not issue you time to waste.

This mod takes the gamble out of quests. Complete a quest and Idiot Savant triggers on its XP. Every time. No reloading. Hoo-ah!

[Read more](quest_savant/README.md) · [Download 1.0.1](https://github.com/malvinly/fallout4/releases/tag/quest_savant-v1.0.1) · [Nexus Mods](https://www.nexusmods.com/fallout4/mods/112637)

## Get Companion Kill XP

A good officer delegates, soldier! But send your squad in alone and the game pays you nothing for their kills. Not one point, unless you dealt a quarter of the enemy's health in damage yourself. That is no way to reward leadership!

This mod promotes you. Your follower lands the kill, you get the XP. All of it, or the share you set. And do your part on an enemy, and the XP is yours whoever finishes it. Give the order and watch them work. Hoo-ah!

A DLL with a Mod Configuration Menu page of two sliders. It needs F4SE and the Address Library; the menu is optional.

[Read more](get_companion_kill_xp/README.md) · [Download 1.1.1](https://github.com/malvinly/fallout4/releases/tag/get_companion_kill_xp-v1.1.1) · [Nexus Mods](https://www.nexusmods.com/fallout4/mods/112669)

## Collectors Glow

Eyes front, soldier! A bobblehead is the size of a coffee mug. A perk magazine is thinner than your excuses. Both sit on cluttered shelves in dark rooms, and you have been marching right past them. That is government-issue morale you are leaving behind, and Uncle Sam does not leave morale behind.

This mod lights them up and puts a marker on each when you come near. One key makes the dead bodies around you glow for a few seconds, so the commie who dropped behind the counter gets found too. Scanning... done! Hoo-ah!

No DLL: a light plugin, a script and nine small textures. It needs F4SE and the Mod Configuration Menu, not the Address Library.

[Read more](collectors_glow/README.md) · [Download 1.0.0](https://github.com/malvinly/fallout4/releases/tag/collectors_glow-v1.0.0) · [Nexus Mods](https://www.nexusmods.com/fallout4/mods/112679)

## Companion Recall

Fall in, soldier! Your companion is stuck behind a door three rooms back. Your dog is guarding a ditch you left an hour ago. An army that cannot keep formation is a parade of stragglers, and Uncle Sam does not wait for stragglers.

This mod gives you one key. Press it and your followers report to your position, on the double. Hoo-ah!

No DLL: a light plugin and a script. It needs F4SE and the Mod Configuration Menu, not the Address Library. It also reaches Daniel from the Creation "Daniel - The Remnant" and, through her own transponder, Heather Casdin, when they are installed.

[Read more](companion_recall/README.md) · [Download 1.0.0](https://github.com/malvinly/fallout4/releases/tag/companion_recall-v1.0.0) · [Nexus Mods](https://www.nexusmods.com/fallout4/mods/112670)

## Manwell Rifle Fixes

Bug fixes for the Creation Club's Manwell Rifle and Manwell Carbine: scopes that did not show, a full stock that showed the short one, a rifle that aimed as if it had no stock, and seven more. Fixes only: no new parts, no recipes, no change to base damage.

Each fix aims to restore what the set's author intended, in our opinion: it uses the set's own parts and values, or the base game's, and invents nothing. The reasoning is further down.

No DLL and no script: a light plugin and three meshes. It needs the Manwell Rifle Set and nothing else.

[Read more](manwell_rifle_fixes/README.md) · [Download on Nexus Mods](https://www.nexusmods.com/fallout4/mods/112680)

## Tales from the Commonwealth Perk Fixes

Fixes two companion perks of Tales from the Commonwealth, Perfect Weapon (R4-04) and Fox Hunting (Audrey). Their texts promise 10% more Action Points in V.A.T.S.; as shipped, every V.A.T.S. attack costs 10% more instead. With the fix a V.A.T.S. attack costs ~9% less AP, which is 10% more attacks per bar. Nothing else changes.

No DLL and no script: a light plugin with the two perks. It needs Tales from the Commonwealth and nothing else.

[Read more](tales_perk_fixes/README.md) · Download on Nexus Mods

## Settler Built Settlements Preview

Inspection time! That yard is full of junk, your settlers are about to build on it, and you have no idea which floor is holding up the future. Guess wrong and the new shack hangs in mid-air. I have seen better planning from a radroach!

This mod shows you the plan first. Press one hotkey and everything that Settler Built Settlements will build there stands in front of you in see-through red. Walk through it, see what it stands on, then start swinging. Hoo-ah!

No DLL: a light plugin, a script and 23 models of simple shapes. An optional second file puts the real models in their place. It needs [Settler Built Settlements](https://www.nexusmods.com/fallout4/mods/84015), F4SE and the Mod Configuration Menu.

[Read more](settler_built_settlements_preview/README.md) · [Download on Nexus Mods](https://www.nexusmods.com/fallout4/mods/113135)

## Codsworth Stuck Fix

For game version 1.10.163 ("OG") with Creation Club content: fixes the freeze of the main quest in which Codsworth gets stuck in Sanctuary, does not give you the holotape and does not search the houses, so that Out of Time does not advance. Versions 1.10.984 (next-gen) and 1.11.240 have Bethesda's newer script already and do not need it.

No DLL and no plugin: one script. It needs nothing else.

[Read more](codsworth_stuck_fix/README.md) · [Download 1.0.1](https://github.com/malvinly/fallout4/releases/tag/codsworth_stuck_fix-v1.0.1) · [Nexus Mods](https://www.nexusmods.com/fallout4/mods/113183)

## Install

You need the [Fallout 4 Script Extender](https://f4se.silverlock.org/) for your game version, except for Manwell Rifle Fixes, Tales from the Commonwealth Perk Fixes and Codsworth Stuck Fix. A mod with a DLL also needs the [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327) for your game version; each mod's page lists what it needs.

1. Download the mod's zip from [Releases](../../releases) or from its Nexus Mods page, linked above (Manwell Rifle Fixes, Tales from the Commonwealth Perk Fixes and Settler Built Settlements Preview: from Nexus Mods).
2. Install the zip with a mod manager, or open it and drag what is inside into `<game>\Data\`. A plugin DLL ends up in `<game>\Data\F4SE\Plugins\`.
3. Start the game through F4SE (the three fix mods: start it as you always do).

`<game>` is the game's install folder. On Steam that is usually `C:\Program Files (x86)\Steam\steamapps\common\Fallout 4`.

To update a mod, replace its files with the new version's.

## Uninstall

Remove the mod in your mod manager, or delete its files from `<game>\Data\`. Each mod's `development.md` lists them.

## Build

The mods without a DLL are built another way, on a machine with the game: see the development.md of [Collectors Glow](collectors_glow/development.md#build), [Companion Recall](companion_recall/development.md#build), [Manwell Rifle Fixes](manwell_rifle_fixes/development.md#build), [Tales from the Commonwealth Perk Fixes](tales_perk_fixes/development.md#build), [Settler Built Settlements Preview](settler_built_settlements_preview/development.md#build) and [Codsworth Stuck Fix](codsworth_stuck_fix/development.md#build).

To build the DLL mods yourself you need [XMake](https://xmake.io) 3.0 or later and a C++23 compiler (Visual Studio 2022 or later with the C++ tools).

```bat
git clone --recurse-submodules https://github.com/malvinly/fallout4
cd fallout4
xmake f -y -m releasedbg
xmake build -y
xmake test
```

The first build downloads the libraries' own dependencies. Each DLL is written to `build\windows\x64\releasedbg\` and copied into its mod's `dist` folder, laid out as in the game's `Data` folder. `dist` is not part of the repository. If CommonLibF4's `XSE_FO4_GAME_PATH` or `XSE_FO4_MODS_PATH` environment variable is set on your machine, the library's build also copies each DLL and its debug file there.

The packages XMake downloads for the build are pinned in `xmake-requires.lock`.

## License

Copyright (C) 2026 Malvin Ly. The mods are licensed under [GPL-3.0-or-later](LICENSE).

The DLLs are built on [CommonLibF4](https://github.com/libxse/commonlibf4), which is licensed under GPL-3.0-or-later with two additional permissions (its `EXCEPTIONS` file), and contain [spdlog](https://github.com/gabime/spdlog) (MIT). See the [third-party notices](THIRD-PARTY-NOTICES.md), which go into every release zip with the licence.

These mods are not affiliated with or endorsed by Bethesda Softworks or ZeniMax Media.
