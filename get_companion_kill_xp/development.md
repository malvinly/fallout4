# Get Companion Kill XP: how it works

For readers of the source. The mod's page is [README.md](README.md); how to build is in the [root README](../README.md#build).

## How it works

The game handles every actor's death in one function. For a kill the player landed, it pays the kill's XP. For any other killer it first looks at the damage it has tracked on the victim, which it adds to only when the attacker is the player: with none, no XP; otherwise it calls a small test, "is the tracked damage at least a share of the victim's health?" (the share is the game setting `fXPDeathRewardHealthThreshold`), and pays only if the test says yes. Then one call works out the XP and the game pays it, through the one call of its reward function in the death function.

The mod leaves that test in charge and changes four places, all read from game version 1.11.240:

1. **The death function's entry in the actor class's table of virtual functions** goes through the mod, which notes on the thread, while the game's function runs, whether the killer is a follower. A follower is an actor with the game's teammate flag. Where that flag is kept is not written into the mod: the death function itself tests it on the killer, to decide whom a kill is credited to, and the mod reads the flag's place out of that instruction.
2. **The "no tracked damage: no XP" branch** in front of the test is removed, so the test is reached also when the player did no damage.
3. **The call of the damage test** goes to the mod. It answers as the removed branch and the game's test together did. Only when that answer is no, the killer is a follower and the share is above 0, does it answer yes, and it marks the kill.
4. **The call that works out the kill's XP** goes to the mod, which passes the game's result on, multiplied by the share for a marked kill and unchanged for every other.

So the game pays once, through its own code, and a kill it would have paid anyway is never scaled. The source is in [`src`](src); [`test`](test) holds tests of the decisions, the settings file's reading, and the searches and checks, which run without the game.

Read from the same function and not changed: the game runs its perk entry point for kill XP only when the killer is the player, so a perk that multiplies kill XP through it does not act on a follower's kill, with or without this mod.

The note of who the killer is is taken where the death function is entered through the actor class's table. In 1.11.240 the function has one other way in: the player character's own death function calls it directly. The game pays no kill XP when the victim is the player, and asks neither the damage test nor the XP call there, so that way in needs no note.

## Checking that it runs

Look at `Documents\My Games\Fallout4\F4SE\Get Companion Kill XP.log`:

- after the game has reached its main menu it should hold a line about the settings file (`SharePercent read from the settings file: 100%`, or one that says why the share is 100%) and `installed: a kill by a follower that the game's damage test refuses pays 100% of its XP`, with your share in place of 100. The second says that the mod found its four places and changed them;
- after the first kill a follower lands that the game's test refuses, it should also hold `first kill by a follower that the game's damage test refused: its XP was let through and multiplied by the share`. That says the mod acted on a kill. The proof is the XP itself.

A line marked as an error says what the mod did not find. It then does nothing.

## Files

The zip installs `<game>\Data\F4SE\Plugins\GetCompanionKillXP.dll` and `GetCompanionKillXP.ini` and, next to them, two text files whose names start with `get_companion_kill_xp-` (the licence and the notices). To uninstall by hand, delete those four. The mod has no plugin file and keeps nothing in saves, so it can go in and come out at any time.

The settings file is read once, when the game starts: the first line `SharePercent = <number>`, 0 to 100, with or without a `+` in front and a `%` behind. A value outside that range is brought into it, a value that is not a number counts as 100, as does a file without the line, and the log says which happened, as a warning. A file saved as UTF-8 with a byte-order mark or as UTF-16 is read too.

## Game updates and what the checks cover

- The mod looks up what it needs through the Address Library, not at fixed addresses, and searches the death function for its places instead of counting bytes into it. The DLL tells F4SE that it uses the Address Library and relies on the layout of the game's data, and F4SE decides from that whether to load it on a newer game. If an update changes the code around kill XP, the mod needs a new version.
- If it does not find what it expects, it changes nothing and writes the reason to its log. Should it fail halfway and be unable to undo a change, the log says that too.
- What it checks: that the death function is the one in the actor class's table (the class recognised by its own name), that the damage test is that test (its whole body is compared), that the test is called exactly once in the death function with the branch in front of it and the same "no XP" target behind it, that the branch compares the test's first argument with a register the function sets to zero, that the XP call follows the test's call closely, that the teammate test is there exactly once, and that every write reads back.
- What it cannot check: the arguments of the three functions it stands in for, which are taken from how the game's own code calls them, and that the function which works out the XP is that function; it is recognised only by being called once in the death function, shortly after the damage test.
- If another F4SE plugin has already replaced the death function's entry in the actor's table, the mod does not find its place there and stands down.
- Without an Address Library for the game version, the game does not start: CommonLibF4 shows an error message and closes the game, as it does for every plugin built on it. The same can happen at start with an Address Library that lacks an entry the mod asks for.
