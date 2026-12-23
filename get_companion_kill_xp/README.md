# Get Companion Kill XP

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

A good officer delegates, soldier! But send your squad in alone and the game pays you nothing for their kills. Not one point, unless you dealt a quarter of the enemy's health in damage yourself. That is no way to reward leadership!

This mod promotes you. Your follower lands the kill, you get the XP. All of it, or the share you set. And do your part on an enemy, and the XP is yours whoever finishes it. Give the order and watch them work. Hoo-ah!

![The mod's page in the Mod Configuration Menu: two sliders, "Follower kill XP (%)" at 100 and "Damage needed (%)" at 1](../docs/get_companion_kill_xp/images/mcm.jpg)

## What it does

- **A follower's kill pays you.** Your companion, Dogmeat, anyone the game counts as your teammate when the kill lands. No damage from you required.
- **Any other kill pays you once you have done your part.** The game wants 25% of the enemy's health in damage from you, even when you land the kill yourself. Here it is 1%, or the number you set.
- **Two sliders in the Mod Configuration Menu.** A change counts from the next time the game saves or loads, no restart.
  - **"Follower kill XP"** (0 to 100, ships at 100): the share of a follower's kill XP that you get, in percent.
  - **"Damage needed"** (1 to 100, ships at 1): the damage you must do yourself before a kill by anyone pays in full, in percent of the enemy's health.

## Who gets the XP

Only your own damage counts, as the game tracks it. Damage by followers or by anyone else never does.

| Who lands the kill | You did at least "Damage needed" | You did less, or none |
| --- | --- | --- |
| A follower | full | "Follower kill XP" percent of it |
| You, or anyone else | full | none |

- **"Anyone else"** is a settler, a turret, a dismissed companion, or two enemies fighting each other.
- **"Follower kill XP" counts only for enemies you did less than "Damage needed" to.** Damage one enough and a follower's kill of it pays in full, as anyone's would.
- **Set "Damage needed" to 25** and kills by you or anyone else pay as in the unmodified game. Above 25 they pay less often than without the mod, your own included.
- **The Mysterious Stranger's kills** pay in full whatever damage you did, as in the unmodified game.

## How it differs from other mods

- **No hit required for a follower's kill.** You never have to touch the target, and nothing hidden is cast on NPCs in your name.
- **No XP for kills you had no part in.** A turret, a settler or two enemies fighting each other earn you nothing unless you damaged the target yourself, however close they die.
- **No double pay.** The game pays each kill once, through its own code. This mod never pays anything itself.
- **Nothing in your save.** No plugin file, no scripts.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), for your game version. Without it, or with one that lacks an entry this mod asks for, the game shows an error message and closes.
- Optional: [Mod Configuration Menu](https://www.nexusmods.com/fallout4/mods/21497), for the two sliders. Without it the mod runs with its shipped settings, and you can still change them in a text file (see "Good to know").

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag the zip's `F4SE` and `MCM` folders into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\F4SE\Plugins\GetCompanionKillXP.dll` and `<game>\Data\MCM\Config\GetCompanionKillXP\` with two files in it.
3. Start the game through F4SE. Report for duty.
4. Optional: open the pause menu, Mod Config, Get Companion Kill XP, and set the two sliders. A change counts from the next time the game saves (a quicksave, an auto-save, sleeping in Survival) or loads a save.

**Coming from 1.0.0:** `GetCompanionKillXP.ini` beside the DLL is no longer read. Delete it, and set your share again with the "Follower kill XP" slider. The default is new too: once you did 1% of an enemy's health in damage, a kill by anyone pays in full, a follower's included. Set "Damage needed" to 25 for the game's own rule, which is what 1.0.0 had.

**If you set "Damage needed" to 75** because this page used to call that the game's own rule: the game's number is 25. The menu page of version 1.1.1 has the same mistake ("Game default: 75"), and it also says that your own kills always give full XP. They follow the same rule as everyone else's.

## Good to know

- **Game updates:** built to keep working once F4SE and the Address Library catch up, but no update has tested that yet. If it can't find what it expects, it stands down and kills pay as in the unmodified game. Its checks can't catch every change, and some updates will need a new version.
- **In and out at any time:** no plugin file, nothing kept in your saves. No discharge papers required.
- **At a low "Damage needed", strangers work for you.** Damage an enemy enough and a turret, a settler or another enemy that finishes it pays you the full XP. That is what the setting does; raise it if you do not want that.
- **"Damage needed" replaces the game's own number** (the game setting `fXPDeathRewardHealthThreshold`) for kill XP. Another mod's change to that setting no longer counts for it while this mod runs.
- **Without the Mod Configuration Menu:** make the text file `<game>\Data\MCM\Settings\GetCompanionKillXP.ini` with these three lines and your numbers. It is the file the menu itself writes. The mod reads it when the game starts, and again whenever the game saves, a save is loaded or a new game is started.

  ```
  [Main]
  fFollowerKillXPPercent=100
  fDamageNeededPercent=1
  ```
- **Mod Organizer 2:** untested. The mod looks for the menu's settings file from where its own DLL is; whether that finds the file under Mod Organizer's virtual folders has not been checked. The log's `settings:` lines say where each value came from.
- **Other F4SE plugins that change how a death is handled:** untested. If one has already taken over the place this mod needs, this mod stands down and its log says so.

## For developers

How the mod works, how to check from its log that it runs, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
