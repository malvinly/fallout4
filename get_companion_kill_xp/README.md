# Get Companion Kill XP

A good officer delegates, soldier! But send your squad in alone and the game pays you nothing for their kills. Not one point, unless you did most of the damage yourself. That is no way to reward leadership!

This mod promotes you. Your follower lands the kill, you get the XP. All of it, or the share you set. Give the order and watch them work. Hoo-ah!

## What it does

- **A follower's kill pays you.** Your companion, Dogmeat, anyone the game currently counts as your teammate. No damage from you required.
- **The share is yours to set.** `SharePercent` in `GetCompanionKillXP.ini`, 0 to 100. It ships at 100: the full XP.
- **Your own kills: untouched.** Full XP, as always.
- **Kills the game already pays you for: untouched.** If the game's damage test passes, you get the full XP, whatever the share says.
- **Everyone else's kills: untouched.** A kill by someone who is not your teammate still has to pass the game's test.
- **One kill, one payment.** The game pays through its own code, once. This mod never pays anything itself.

## How it differs from other mods

Other mods that pay XP for kills you did not land often come with one of these problems. This one does not:

- **Only your followers count.** A turret, a settler or two enemies fighting each other earn you nothing extra, however close they die.
- **No hit required.** You never have to touch the target, and nothing hidden is cast on NPCs in your name.
- **No double pay.** The game pays each kill once. Your own kills never pay extra.
- **You set the share.** One line in a text file, 0 to 100.
- **Nothing in your save.** No plugin file, no scripts.

## Requirements

- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), for your game version. Without it, or with one that lacks an entry this mod asks for, the game shows an error message and closes.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag the zip's `F4SE` folder into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\F4SE\Plugins\GetCompanionKillXP.dll` and `GetCompanionKillXP.ini` beside it.
3. Optional: open `GetCompanionKillXP.ini` and set `SharePercent`. It is read when the game starts.
4. Start the game through F4SE. Report for duty.

## Good to know

- **Built for game version 1.11.240 (Steam).** Tested in the game on that version.
- **Game updates:** built to keep working once F4SE and the Address Library catch up, but no update has tested that yet. If it can't find what it expects, it stands down and kills pay as in the unmodified game. Its checks can't catch every change, and some updates will need a new version.
- **In and out at any time:** no plugin file, nothing kept in your saves. No discharge papers required.
- **Who is a follower** is the game's call, not this mod's: whoever carries the game's teammate flag when the kill lands. A dismissed companion does not.
- **A share of 0** pays nothing for those kills, as without the mod.
- **Other F4SE plugins that change how a death is handled:** untested. If one has already taken over the place this mod needs, this mod stands down and its log says so.
- **Without the settings file** the share is 100.

## For developers

How the mod works, how to check from its log that it runs, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
