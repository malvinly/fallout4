# Quest Savant

Idiot Savant is a gamble: a small chance, on anything that pays XP, to multiply it. On a kill that is a pleasant surprise. A quest is where it would pay the most at once, and there it is as rare as anywhere else.

This mod takes the gamble out of quests. Complete a quest, and Idiot Savant triggers on its XP, every time.

## What it does

- **Rank 1:** a completed quest pays three times its XP.
- **Rank 2:** a completed quest pays five times its XP.
- **Rank 3:** the same five times, and every completed quest also sets off rank 3's 60-second boost of three times the XP for kills. That is the game's own rule: the perk casts the boost whenever Idiot Savant triggers, and now it triggers on every quest. As in the game, Idiot Savant cannot trigger on anything else while the boost runs, so during it crafting, building, locks and the rest pay their plain XP. A quest completed during a running boost starts its 60 seconds over.
- **Only quests.** Kills, crafting, building, lockpicking, hacking, speech checks and discoveries roll for Idiot Savant as they always did.
- **Nothing without the perk.** A character who has not taken Idiot Savant plays exactly as before.
- **It is the game's own trigger.** The Vault Boy pops up as usual, and the perk's own script runs as on any trigger. It just happens on every quest now.

**One thing differs from the game on purpose.** In the unmodified game Idiot Savant cannot trigger while rank 3's boost is running. With this mod a completed quest still pays its three or five times during the boost.

## Install

1. Install [F4SE](https://f4se.silverlock.org/) and the [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327), both for your game version.
2. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
3. Install it with a mod manager, or open the zip and drag the `F4SE` folder inside it into `<game>\Data\`, so you end up with `<game>\Data\F4SE\Plugins\QuestSavant.dll`.
4. Start the game through F4SE.

`<game>` is where the game is installed. On Steam that's usually `C:\Program Files (x86)\Steam\steamapps\common\Fallout 4`.

There is nothing to set up. To check that it is running, look at `Documents\My Games\Fallout4\F4SE\Quest Savant.log`:

- after the game has reached its main menu it should hold `installed: quest XP always triggers Idiot Savant rank 1 or 2` and a line starting with `ready:`. They say that the mod found its places in the game and the perk;
- after the first quest you complete with the perk it should also hold `first quest XP with Idiot Savant's roll set to 0`. That says the mod acted on a quest. The proof is the XP itself: three or five times what the quest pays.

A line marked as an error says what the mod did not find. It then does nothing.

To update, replace `QuestSavant.dll` with the new one.

## Uninstall

Delete `<game>\Data\F4SE\Plugins\QuestSavant.dll` and the two text files next to it whose names start with `quest_savant-` (the licence and the notices). The mod has no plugin file and keeps nothing in your saves, so it can go in and come out at any time.

## Good to know

- **Built for and tested on game version 1.11.240 (Steam).**
- **After a game update** it is built to keep working once F4SE and the Address Library have been updated, with no new version of this mod: it looks up what it needs through the Address Library and by name, not at fixed addresses. No game update has put that to the test yet, and there are limits. The DLL tells F4SE that it uses the Address Library and relies on the game's data layout as of 1.11.137, and F4SE decides from that whether to load it on a newer game. If an update changes the code around quest XP and perks, or the layout of a perk or of the game's list of forms, the mod needs a new version.
- **If it does not find what it expects,** it changes nothing and writes the reason to its log. Idiot Savant then behaves as in the unmodified game. Should it fail halfway and be unable to undo a change, the log says that too, and what is left in place only passes everything on to the game. What it checks is that each place it looked up really is the function or table it expects; it cannot check the layouts named above.
- **Without an Address Library for your game version the game does not start.** The library this mod is built on shows an error message and closes the game, as it does for every plugin built on it. The same can happen, at start or when the game has loaded its data, with an Address Library that lacks an entry the mod asks for.
- **Quest XP paid by a script is not covered.** The mod covers the XP the game pays when it marks a quest completed. Where a quest's script hands out XP itself, the game does not tell that XP apart from any other, so it keeps the normal roll.
- **You never get both multipliers.** The game itself switches rank 1's ×3 off once you have rank 2.
- **Mods that change the perk** have not been tried with it. It is built to go along with one that keeps Idiot Savant's rank 1 and rank 2 perks and, as the game does, lets an entry pass on a low roll: the mod answers the roll with 0 and changes no number. If either perk is gone, the mod forces nothing.
- **The Mods menu:** changing the load order in the game's Mods menu while the game runs has not been tried with it. Restart the game afterwards.

## How it works

The perk already holds everything needed. Each rank has entries on the game's "modify experience" entry point, and each entry is guarded by a random roll (`GetRandomPercent`) and by a check that rank 3's boost is not active (`HasMagicEffect`). The mod leaves the perk alone and answers those two conditions differently in one situation only:

1. It hooks the call that pays a completed quest's XP, and marks the thread while that call runs.
2. It hooks the function that checks each perk entry. While the mark is set, it notes whether the entry being checked is one of Idiot Savant rank 1's or rank 2's. It knows those entries from the two perk records, which it reads each time the game has loaded its data.
3. For such an entry, `GetRandomPercent` answers 0, so the roll always succeeds.
4. For such an entry, `HasMagicEffect` answers "no" when asked about Idiot Savant's XP boost effect.

Because the perk's own entry passes its own conditions, the multiplier and everything the perk's script does on a trigger (the Vault Boy, rank 3's boost) are the game's own. The source is in [`src`](src); [`test`](test) holds tests of the decisions and of the checks, which run without the game.

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE); the libraries built into the DLL are listed in the [third-party notices](../THIRD-PARTY-NOTICES.md).
