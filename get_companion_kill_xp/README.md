# Get Companion Kill XP

A good officer delegates, soldier! But send your squad in alone and the game pays you nothing for their kills. Not one point, unless you did most of the damage yourself. That is no way to reward leadership!

This mod promotes you. Your follower lands the kill, you get the XP. All of it, or the share you set. And do your part on an enemy, and the XP is yours whoever finishes it. Give the order and watch them work. Hoo-ah!

## What it does

- **A follower's kill pays you.** Your companion, Dogmeat, anyone the game currently counts as your teammate. No damage from you required.
- **The follower share is yours to set.** "Follower kill XP", 0 to 100. It ships at 100: the full XP.
- **A kill by anyone else pays you once you have done your part.** The game wants 75% of the enemy's health in damage from you before someone else's kill pays. "Damage needed" sets that number, 1 to 100. It ships at 1.
- **Your own kills: untouched.** Full XP, as always.
- **One kill, one payment.** The game pays through its own code, once. This mod never pays anything itself.
- **Two sliders in the Mod Configuration Menu.** A change counts from the next time the game saves or loads, no restart.

## Who gets the XP

Two things decide it: how much damage you did yourself, and who lands the kill. Damage by followers and by anyone else never counts for anything.

| Your own damage | Who lands the kill | XP |
| --- | --- | --- |
| any | You | full |
| at least "Damage needed" | A follower | full |
| at least "Damage needed" | Anyone else | full |
| less, or none | A follower | "Follower kill XP" percent of it |
| less, or none | Anyone else | none |

"Anyone else" is a settler, a turret, a dismissed companion, or two enemies fighting each other. So a follower who does nearly all the damage earns you nothing if a settler lands the kill and you never touched the target.

With the sliders as shipped (100 and 1): do 1% of an enemy's health in damage and its kill pays in full whoever lands it, and a follower's kill pays in full without any damage from you. Set "Damage needed" to 75 and kills by anyone else pay as in the unmodified game.

## How it differs from other mods

Other mods that pay XP for kills you did not land often come with one of these problems. This one does not:

- **No hit required for a follower's kill.** You never have to touch the target, and nothing hidden is cast on NPCs in your name.
- **No XP for kills you had no part in.** A turret, a settler or two enemies fighting each other earn you nothing unless you damaged the target yourself, however close they die.
- **No double pay.** The game pays each kill once. Your own kills never pay extra.
- **You set both numbers.** Two sliders, or two lines in a text file.
- **Nothing in your save.** No plugin file, no scripts.

## Requirements

- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), for your game version. Without it, or with one that lacks an entry this mod asks for, the game shows an error message and closes.
- Optional: [Mod Configuration Menu](https://www.nexusmods.com/fallout4/mods/21497), for the two sliders. Without it the mod runs with its shipped settings, and you can still change them in a text file (see "Good to know").

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag the zip's `F4SE` and `MCM` folders into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\F4SE\Plugins\GetCompanionKillXP.dll` and `<game>\Data\MCM\Config\GetCompanionKillXP\` with two files in it.
3. Start the game through F4SE. Report for duty.
4. Optional: open the pause menu, Mod Config, Get Companion Kill XP, and set the two sliders. A change counts from the next time the game saves (a quicksave, an auto-save, sleeping in Survival) or loads a save.

**Coming from 1.0.0:** `GetCompanionKillXP.ini` beside the DLL is no longer read. Delete it, and set your share again with the "Follower kill XP" slider. And note the new default: a kill by anyone pays in full once you did 1% of the enemy's health in damage. That goes for a follower's kill too: it then pays in full, not at the follower share. Set "Damage needed" to 75 for the game's own rule, which is what 1.0.0 had.

## Good to know

- **Built for game version 1.11.240 (Steam).**
- **Game updates:** built to keep working once F4SE and the Address Library catch up, but no update has tested that yet. If it can't find what it expects, it stands down and kills pay as in the unmodified game. Its checks can't catch every change, and some updates will need a new version.
- **In and out at any time:** no plugin file, nothing kept in your saves. No discharge papers required.
- **Who is a follower** is the game's call, not this mod's: whoever carries the game's teammate flag when the kill lands. A dismissed companion does not.
- **"Follower kill XP" at 0** pays nothing for those kills, as without the mod.
- **"Damage needed" replaces the game's own number** (the game setting `fXPDeathRewardHealthThreshold`) for kill XP. Another mod's change to that setting no longer counts for it while this mod runs.
- **At a low "Damage needed", strangers work for you.** Damage an enemy enough and a turret, a settler or another enemy that finishes it pays you the full XP. That is what the setting does; raise it if you do not want that.
- **"Follower kill XP" below 100 counts only for kills under "Damage needed".** A follower's kill of an enemy you damaged enough pays in full, as anyone's kill of it would.
- **Only your own damage counts,** and only as the game tracks it. Damage by your followers is never counted, at any setting.
- **Without the Mod Configuration Menu:** make the text file `<game>\Data\MCM\Settings\GetCompanionKillXP.ini` with a line `[Main]` and under it `fFollowerKillXPPercent=100` and `fDamageNeededPercent=1`, with your numbers. It is the file the menu itself writes. The mod reads it when the game starts, and again whenever the game saves, a save is loaded or a new game is started.
- **Mod Organizer 2:** untested. The mod looks for the menu's settings file from where its own DLL is; whether that finds the file under Mod Organizer's virtual folders has not been checked. The log's `settings:` lines say where each value came from.
- **Other F4SE plugins that change how a death is handled:** untested. If one has already taken over the place this mod needs, this mod stands down and its log says so.

## For developers

How the mod works, how to check from its log that it runs, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
