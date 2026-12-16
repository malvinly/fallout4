# Quest Savant

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

Listen up, maggot! Idiot Savant is a lottery ticket, not a battle plan. Anything that pays XP gets a small chance to multiply it. On a kill? A pleasant surprise. On a quest, where it would pay the most at once? The same lousy odds as everywhere else. So you reload a save before every turn-in and fish for the Vault Boy. That is a waste of perfectly good time, and Uncle Sam did not issue you time to waste.

This mod takes the gamble out of quests. Complete a quest and Idiot Savant triggers on its XP. Every time. No reloading. Hoo-ah!

## What it does

- **Rank 1:** quests pay 3x XP.
- **Rank 2:** 5x XP.
- **Rank 3:** 5x XP, and every quest starts rank 3's 60-second boost (3x XP for kills). Game's rule: the perk casts the boost whenever it triggers.
- **While the boost runs,** Idiot Savant can't trigger on anything else, so crafting, building, locks and the rest pay plain XP. Another quest restarts the clock.
- **Quests only.** Kills, crafting, building, lockpicking, hacking, speech checks and discoveries roll the dice as always.
- **No perk, no change.** Without Idiot Savant, you play exactly as before.
- **The game's own trigger.** The Vault Boy pops up and the perk's own script runs, as on any trigger. Only now it's every quest.

**One deviation from regulations:** normally Idiot Savant can't trigger during rank 3's boost. Here, quests still pay 3x or 5x XP. Consider it a field promotion.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version and tested only on it. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), for your game version. Without it, or with one that lacks an entry this mod asks for, the game shows an error message and closes.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag the zip's `F4SE` folder into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\F4SE\Plugins\QuestSavant.dll`.
3. Start the game through F4SE. Nothing to configure. Report for duty.

## Good to know

- **Game updates:** built to keep working once F4SE and the Address Library catch up, but no update has tested that yet. If it can't find what it expects, it stands down and Idiot Savant works as in the unmodified game. Its checks can't catch every change, and some updates will need a new version.
- **In and out at any time:** no plugin file, nothing kept in your saves. No discharge papers required.
- **Quest XP handed out by a script** isn't covered. It keeps the normal roll.
- **No double dipping.** The game switches rank 1's 3x off once you have rank 2.
- **Mods that change the perk:** untested. Built to work with ones that keep Idiot Savant's rank 1 and 2 perks and their low-roll check. If either perk is gone, it forces nothing.
- **Changed the load order in the Mods menu mid-game?** Untested. Restart the game. That's an order.

## For developers

How the mod works, how to check from its log that it runs, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
