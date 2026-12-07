# Quest Savant: how it works

For readers of the source. The mod's page is [README.md](README.md); how to build is in the [root README](../README.md#build).

## How it works

The perk already holds everything needed. Each rank has entries on the game's "modify experience" entry point, and each entry is guarded by a random roll (`GetRandomPercent`) and by a check that rank 3's boost is not active (`HasMagicEffect`). The mod leaves the perk alone and answers those two conditions differently in one situation only:

1. It hooks the call that pays a completed quest's XP, and marks the thread while that call runs.
2. It hooks the function that checks each perk entry. While the mark is set, it notes whether the entry being checked is one of Idiot Savant rank 1's or rank 2's. It knows those entries from the two perk records, which it reads each time the game has loaded its data.
3. For such an entry, `GetRandomPercent` answers 0, so the roll always succeeds.
4. For such an entry, `HasMagicEffect` answers "no" when asked about Idiot Savant's XP boost effect.

Because the perk's own entry passes its own conditions, the multiplier and everything the perk's script does on a trigger (the Vault Boy, rank 3's boost) are the game's own. The source is in [`src`](src); [`test`](test) holds tests of the decisions and of the checks, which run without the game.

## Checking that it runs

Look at `Documents\My Games\Fallout4\F4SE\Quest Savant.log`:

- after the game has reached its main menu it should hold `installed: quest XP always triggers Idiot Savant rank 1 or 2` and a line starting with `ready:`. They say that the mod found its places in the game and the perk;
- after the first quest you complete with the perk it should also hold `first quest XP with Idiot Savant's roll set to 0`. That says the mod acted on a quest. The proof is the XP itself: 3x or 5x what the quest pays.

A line marked as an error says what the mod did not find. It then does nothing.

## Files

The zip installs `<game>\Data\F4SE\Plugins\QuestSavant.dll` and, next to it, two text files whose names start with `quest_savant-` (the licence and the notices). To uninstall by hand, delete those three. The mod has no plugin file and keeps nothing in saves, so it can go in and come out at any time.

## Game updates and what the checks cover

- The mod looks up what it needs through the Address Library and by name, not at fixed addresses. The DLL tells F4SE that it uses the Address Library and relies on the game's data layout as of 1.11.137, and F4SE decides from that whether to load it on a newer game. If an update changes the code around quest XP and perks, or the layout of a perk or of the game's list of forms, the mod needs a new version.
- If it does not find what it expects, it changes nothing and writes the reason to its log. Should it fail halfway and be unable to undo a change, the log says that too, and what is left in place only passes everything on to the game. What it checks is that each place it looked up really is the function or table it expects; it cannot check the layouts named above.
- Without an Address Library for the game version, the game does not start: CommonLibF4 shows an error message and closes the game, as it does for every plugin built on it. The same can happen, at start or when the game has loaded its data, with an Address Library that lacks an entry the mod asks for.
