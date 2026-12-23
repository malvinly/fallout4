# Get Companion Kill XP: how it works

For readers of the source. The mod's page is [README.md](README.md); how to build is in the [root README](../README.md#build).

## How it works

The game handles every actor's death in one function. When the killer is the Mysterious Stranger, it pays the kill's XP. For any other killer, the player included, it first looks at the damage it has tracked on the victim, which it adds to only when the attacker is the player: with none, no XP; otherwise it calls a small test, "is the tracked damage at least a share of the victim's health?" (the share is the game setting `fXPDeathRewardHealthThreshold`), and pays only if the test says yes. Then one call works out the XP and the game pays it, through the one call of its reward function in the death function.

The mod stands in for that test and changes four places, all read from game version 1.11.240:

1. **The death function's entry in the actor class's table of virtual functions** goes through the mod, which notes on the thread, while the game's function runs, whether the killer is a follower. A follower is an actor with the game's teammate flag. Where that flag is kept is not written into the mod: the death function itself tests it on the killer, to decide whom a kill is credited to, and the mod reads the flag's place out of that instruction.
2. **The "no tracked damage: no XP" branch** in front of the test is removed, so the test is reached also when the player did no damage.
3. **The call of the damage test** goes to the mod. Until all four places are changed it asks the game's own test, so a failed install that could not be undone leaves the game's rule in force. From then on it refuses a kill with no tracked damage, as the removed branch did, and otherwise makes the game's comparison itself, "tracked damage at least a share of the victim's health", with the share from the mod's setting `fDamageNeededPercent` in place of the game setting. The game's own test is then no longer asked, so that game setting has no say in kill XP while the mod is installed. Only when the answer is no, the killer is a follower and the follower share is above 0, does it answer yes, and it marks the kill.
4. **The call that works out the kill's XP** goes to the mod, which passes the game's result on, multiplied by the follower share (`fFollowerKillXPPercent`) for a marked kill and unchanged for every other.

So the game pays once, through its own code, and a kill that passes the damage test is never scaled. At `fDamageNeededPercent=25` the test is the game's own as shipped: `Fallout4.esm` sets the share to 0.25, over the 0.75 built into the program, and 25 / 100 is exactly that. The source is in [`src`](src); [`test`](test) holds tests of the decisions, the settings files' reading, and the searches and checks, which run without the game.

Read from the same function and not changed: the game runs its perk entry point for kill XP only when the killer is the player, so a perk that multiplies kill XP through it does not act on a follower's kill, with or without this mod.

The note of who the killer is is taken where the death function is entered through the actor class's table. In 1.11.240 the function has one other way in: the player character's own death function calls it directly. The game pays no kill XP when the victim is the player, and asks neither the damage test nor the XP call there, so that way in needs no note.

## Checking that it runs

Look at `Documents\My Games\Fallout4\F4SE\Get Companion Kill XP.log`:

- after the game has reached its main menu it should hold two lines that start with `settings:`, one for each setting with its value and where the value came from, and `installed: the four places of the death function are changed`. The last says that the mod found its four places and changed them;
- after a setting was changed and the game then saved or loaded, two more `settings:` lines with the values now in force (nothing is written when the values are as before);
- after the first kill a follower lands that the damage test refuses, it should also hold `first kill by a follower that the damage test refused: its XP was let through and multiplied by the follower share`. That says the mod acted on a kill. The proof is the XP itself.

A line marked as an error says what the mod did not find. It then does nothing.

## Files

The zip installs `<game>\Data\F4SE\Plugins\GetCompanionKillXP.dll`, next to it two text files whose names start with `get_companion_kill_xp-` (the licence and the notices), and `<game>\Data\MCM\Config\GetCompanionKillXP\` with `config.json` (the page for the Mod Configuration Menu) and `settings.ini` (the two defaults). To uninstall by hand, delete those five; `<game>\Data\MCM\Settings\GetCompanionKillXP.ini`, if it is there, holds your own settings and was written by the menu or by you. The mod has no plugin file and keeps nothing in saves, so it can go in and come out at any time.

## Settings

Two numbers, both in section `[Main]` of the Mod Configuration Menu's files for this mod:

- `fFollowerKillXPPercent`, 0 to 100, 100 as shipped;
- `fDamageNeededPercent`, 1 to 100, 1 as shipped.

Each is taken, by itself, from the first of these that has a usable line for it: `Data\MCM\Settings\GetCompanionKillXP.ini` (the menu writes a setting there when it is changed), `Data\MCM\Config\GetCompanionKillXP\settings.ini` (the shipped defaults), the value built into the DLL (the same two). The folders are found from the DLL's own place. A value outside its range is brought into it, a value that is not a number is passed over, and the log says which happened, as a warning. A file saved as UTF-8 with a byte-order mark or as UTF-16 is read too. The menu itself is not needed for any of this: the DLL reads the files, not the menu.

The files are read when the game starts, before any hook is written. After the hooks are in, they are read again each time F4SE sends one of three messages: `kMessage_PostSaveGame`, which F4SE's source sends when the game's function that saves a game has returned; `kMessage_PostLoadGame`, sent when the game's loading of a saved game has returned, whether it worked or not; and `kMessage_NewGame`, sent after a new game is created. So a setting changed in the menu counts from the next save, load or new game, and not before. Which of the game's saves go through that one function was not read: a save F4SE writes its own co-save for does. That reading calls nothing of the game. The hooks read the two numbers it stores and nothing else; each number is stored whole, but the two are not stored together, so a kill handled in the instant of a reading can see the new value of one and the old of the other. If a file cannot be opened at that moment, the settings stay as they were, and the log says so the first time. If F4SE does not accept the mod's message listener, the log says so, and a changed setting counts from the next start of the game. Only the first 64 KiB of a file are read.

Not read since 1.1.0: `GetCompanionKillXP.ini` beside the DLL, which 1.0.0 used for its one setting `SharePercent`. When that file is there, the log says so once, as a warning, at the start.

## Game updates and what the checks cover

- The mod looks up what it needs through the Address Library, not at fixed addresses, and searches the death function for its places instead of counting bytes into it. The DLL tells F4SE that it uses the Address Library and relies on the layout of the game's data, and F4SE decides from that whether to load it on a newer game. If an update changes the code around kill XP, the mod needs a new version.
- If it does not find what it expects, it changes nothing and writes the reason to its log. Should it fail halfway and be unable to undo a change, the log says that too.
- What it checks: that the death function is the one in the actor class's table (the class recognised by its own name), that the game's damage test is that test (its whole body is compared; once installed the mod no longer calls it, but its one call in the death function is the place the mod takes over), that the test is called exactly once in the death function with the branch in front of it and the same "no XP" target behind it, that the branch compares the test's first argument with a register the function sets to zero, that the XP call follows the test's call closely, that the teammate test is there exactly once, and that every write reads back.
- What it cannot check: the arguments of the three functions it stands in for, which are taken from how the game's own code calls them, and that the function which works out the XP is that function; it is recognised only by being called once in the death function, shortly after the damage test.
- If another F4SE plugin has already replaced the death function's entry in the actor's table, the mod does not find its place there and stands down.
- Without an Address Library for the game version, the game does not start: CommonLibF4 shows an error message and closes the game, as it does for every plugin built on it. The same can happen at start with an Address Library that lacks an entry the mod asks for.
