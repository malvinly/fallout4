# Quest Savant

*Analyzing perk... Idiot Savant detected. Reliability: unacceptable.*

Listen up, soldier. Idiot Savant is a gamble: a small chance, on anything that pays XP, to multiply it. On a kill, that's a pleasant surprise. A quest is where it would pay the most at once, and there it's as rare as anywhere else. So you reload a save before every turn-in and fish for the Vault Boy. That is a waste of perfectly good time, and Uncle Sam did not issue you time to waste.

This mod takes the gamble out of quests. Complete a quest and Idiot Savant triggers on its XP. Every time. No reloading. Hoo-ah!

## What it does

- **Rank 1:** a completed quest pays three times its XP.
- **Rank 2:** five times.
- **Rank 3:** five times, and every completed quest also sets off rank 3's 60-second boost: three times the XP for kills. That's the game's own rule: the perk casts the boost whenever Idiot Savant triggers, and now it triggers on every quest. While the boost runs, Idiot Savant can't trigger on anything else, so crafting, building, locks and the rest pay their plain XP. A quest completed during the boost starts its 60 seconds over.
- **Quests only.** Kills, crafting, building, lockpicking, hacking, speech checks and discoveries roll for Idiot Savant as they always did.
- **No perk, no change.** A character without Idiot Savant plays exactly as before.
- **The game's own trigger.** The Vault Boy pops up as usual and the perk's own script runs, as on any trigger. It just happens on every quest now.

**One deviation from regulations, on purpose:** in the unmodified game, Idiot Savant can't trigger while rank 3's boost runs. With this mod, a completed quest still pays its three or five times during the boost.

## Requirements

- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), for your game version. Not optional: without it, or with one that lacks an entry this mod asks for, the game shows an error message and closes.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or open the zip and drag the `F4SE` folder inside it into `<game>\Data\`, so you end up with `<game>\Data\F4SE\Plugins\QuestSavant.dll`.
3. Start the game through F4SE.

`<game>` is where the game is installed. On Steam that's usually `C:\Program Files (x86)\Steam\steamapps\common\Fallout 4`.

There's nothing to set up. To confirm deployment, check `Documents\My Games\Fallout4\F4SE\Quest Savant.log`:

- At the main menu it should hold `installed: quest XP always triggers Idiot Savant rank 1 or 2` and a line starting with `ready:`. The mod found its places in the game and the perk.
- After your first quest with the perk it should also hold `first quest XP with Idiot Savant's roll set to 0`. The mod acted on a quest. The real proof is the XP: three or five times what the quest pays.
- A line marked as an error says what the mod didn't find. It then does nothing.

To update, replace `QuestSavant.dll` with the new one.

## Uninstall

Delete `<game>\Data\F4SE\Plugins\QuestSavant.dll` and the two text files next to it whose names start with `quest_savant-` (the licence and the notices). No plugin file, nothing kept in your saves: it can go in and come out at any time. No discharge papers required.

## Good to know

- **Built for and tested on game version 1.11.240 (Steam).**
- **Game updates:** it's built to keep working once F4SE and the Address Library have been updated, with no new version of this mod, because it finds what it needs by lookup and by name, not at fixed addresses. No game update has put that to the test yet. An update that changes the code or data it relies on will need a new version.
- **If it can't find what it expects,** it writes the reason to its log and stands down, and Idiot Savant behaves as in the unmodified game. It checks that each place it finds is the one it expects. It can't check everything about the game's data, so that's no guarantee after an update.
- **Quest XP paid by a script isn't covered.** The mod covers the XP the game pays when it marks a quest completed. Where a quest's script hands out XP itself, the game doesn't tell that XP apart from any other, so it keeps the normal roll.
- **No double dipping.** The game itself switches rank 1's three times off once you have rank 2.
- **Mods that change the perk** haven't been tried with it. It's built to go along with one that keeps Idiot Savant's rank 1 and rank 2 perks and, as the game does, lets an entry pass on a low roll: the mod answers the roll with 0 and changes no number. If either perk is gone, the mod forces nothing.
- **The Mods menu:** changing the load order in the game's Mods menu while the game runs hasn't been tried with it. Restart the game afterwards. That's an order.

## For developers

How the mod works and what it checks: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
