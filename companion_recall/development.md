# Companion Recall: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about the game below was read from `Fallout4.esm` 1.11.240 and the game's script sources, what is said about the Creation "Daniel - The Remnant" from its plugin, and what is said about Heather Casdin from version 2.7 of her plugin and her script sources, or it is marked as inferred or not known.

## The parts

| Part | Where | What |
| --- | --- | --- |
| The plugin | [`src/builder/Program.cs`](src/builder/Program.cs) | `CompanionRecall.esp`, written with [Mutagen](https://github.com/Mutagen-Modding/Mutagen): one quest that carries the script. Light, one master (`Fallout4.esm`), no record but its own. |
| The script | [`src/scripts/CompanionRecall/MainScript.psc`](src/scripts/CompanionRecall/MainScript.psc) | On the quest. Everything the mod does at run time. |
| The MCM page | [`src/mcm`](src/mcm) | One key. |

## A press

The MCM key calls a global function, which fetches the quest by its form ID and calls `RecallCompanions` on it (an MCM key that calls a function on the quest directly did nothing in the game in an earlier build of this design; a global function did).

1. A press while a recall runs returns at once. The script keeps the real time at which the running recall began (`Utility.GetCurrentRealTime`, seconds since the game was started) and clears it at the recall's end. The limit and the clock are read first; the test and the set that follow have no call between them, not even a read of one of the script's own values. A save keeps the mark: one from another run of the game (later than the clock now) or older than 30 seconds counts as none, so a recall that never reached its end blocks the key for 30 seconds at most. That a recall a save caught halfway goes on after the load is not relied on. The price: a recall that waits more than 30 seconds with a menu open no longer holds a second press back.
2. While a menu is open the script waits.
3. The companion, Dogmeat and Daniel are recalled in turn, then Heather Casdin's transponder is used.

Nothing runs between presses: the script has no timer and registers for no event.

## The game's companions

The script's properties point at two aliases of the game's `Followers` quest: alias 0, `Companion`, and alias 5, `DogmeatCompanion`. `FollowersScript.SetCompanion`, called as its defaults have it (`FillCompanionAlias` true), puts the actor it hires into `Companion` and makes them a teammate; Dogmeat's own function puts him into `DogmeatCompanion` and does the same. A companion from another mod that is hired by a call to `SetCompanion` is therefore in alias 0 like any other.

For each alias, the actor in it is recalled only if there is one and it is alive, enabled and the player's teammate. The teammate test leaves out a companion the quest has dismissed and one that another quest holds off the team. Then:

1. `SetValue(FollowerState, iFollower_Com_Follow)`: what the game's own `FollowersScript.FollowerFollow` sets to end a wait.
2. `MoveTo(player)`: onto the player's own position.
3. `EvaluatePackage(true)`: the actor picks its AI package again. That this ends a "stay" given in command mode is inferred.

That the game then moves the two apart is inferred.

## Daniel

The Creation `otm06_remnantcompanion.esm` keeps Daniel in alias 0 (named `Companion`) of its own quest `OTM06_Follower` (00AA82 in that file), not in the `Followers` quest. On each press the script asks `Game.IsPluginInstalled` for the file, and only then fetches the quest by file name and ID and recalls the actor in its alias 0 by the same steps and the same tests. The plugin does not name the Creation as a master.

## Heather Casdin

Her mod (`llamaCompanionHeatherv2.esp`) hires her with scripts of its own; she is in neither quest above. What calls her is her mod's aid item "Heather's Transponder" (`llamaMoveMePotion`), whose one magic effect runs her script `llama_:llama_MagicEffectMoveMe`. Everything that script does (its checks, the move, her reset, the item it adds back) is in functions of that effect script, which nothing outside can call. So the key uses the item:

1. `Game.IsPluginInstalled` for her file; without it the step ends.
2. Four records are fetched by file name and ID: the item (04F2AE), her hired faction `llamaCompanionHiredFaction` (0357EA), the global `llamaDismissOverride` (B30B67) and her placed actor (00D157). Each is cast to its kind; one that is missing or of another kind ends the step. A record of the right kind that is not hers, as another version of her mod might hold at the same ID, is not caught.
3. The step ends when she is dead or disabled, when she is not in the hired faction, or when the global is 2 (assigned to a settlement, where her script gives the item back, shows its notice and does nothing else). As her hire and dismiss scripts are written, she leaves the faction on every dismissal, so the test of the global is a second lock on the same door.
4. The step ends when the player carries no transponder. Used with none carried, the call below would still start her effect (inferred: the base game's `Hardcore:HC_ManagerScript` starts effects with potions the player does not carry, by the same function), and her script would add an item: a transponder from nothing.
5. `player.EquipItem(item, false, true)`. On an aid item this uses it: the base game's `PA_MedicPumpScript` uses a carried stimpak with the same function (with its defaults; the third argument here only keeps the use silent). One carried transponder is taken and her effect starts as from the Pip-Boy.
6. The script then waits, the key still held: first until the player carries fewer than before, for at most 1 second of 0.1-second steps (whether the game takes the item before `EquipItem` returns is not known; if it does, this wait ends at its first look), then until the player carries as many as before, for at most 5 seconds of steps. Her script adds the item back as the last step of her reset when she is hired. If her script has run to its end before the first look, the first wait runs its full second for nothing.

What her script does on a use, as read from its source: unless the player is in the Institute with her quest `llamaAffinityQuestVengeance` not completed (her notice, and a reset where she stands), she is moved to the player with an offset of 25 units indoors and 250 outdoors, then reset: combat stopped, several of her scenes and quests stopped, `ResetHealthAndLimbs`, her own wait flag cleared, and the item added back.

**Not covered:** the transponder used from the Pip-Boy while the key waits. With two or more carried, nothing in her mod keeps two runs of her script apart; the key only keeps itself from starting a second one. A dismissal that lands between the key's test of her faction and the end of her script's reset is followed by her script's own re-hire (it tests the faction again at its end). And nothing here can tell whether a later version of her mod still gives the item back.

## Build

The build needs an installed Fallout 4 with the Creation Kit's tools, the .NET 10 SDK and PowerShell 7:

```powershell
pwsh companion_recall\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path companion_recall\dist -Allow '<author name>'
```

[`src/build.ps1`](src/build.ps1) describes each step. Four things to know:

- **The script compiler is never started in the game folder.** It targets .NET 2.0, and started there on a machine without .NET Framework 3.5 it only brings up Windows' prompt to install that. The build runs a copy with a config that puts it on .NET Framework 4.
- **A compiled script records the folder it was compiled in, the user and the computer.** The build rewrites that header ([`src/builder/PexHeader.cs`](src/builder/PexHeader.cs)), and `scan-built-files.ps1` then searches everything built.
- **The game's build is not checked;** the records are. The builder stops when `Fallout4.esm` does not hold the `Followers` quest, `FollowerState` and `iFollower_Com_Follow` at the IDs and under the names read on 1.11.240, or when the quest's aliases 0 and 5 are not named `Companion` and `DogmeatCompanion`. Neither the Creation nor Heather Casdin's mod is read by the build: their IDs are written in the script and held by the tests.
- **The builder reads the written plugin back:** light flag, one master, one record, the script's four properties and what each points at.

[`test`](test) holds the tests of what needs no game: the script header, the names and IDs written by hand in more than one file (the script's properties against the plugin's, the key against the script's function, the quest's form ID), the file names and IDs the script looks up, and the script's guards, read as text with the comments cut off: each guard's condition, its `Return`, and that it stands before what it guards. The build runs them first.

## Release

A GitHub runner has no game, so the release workflow cannot build this mod. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) does what the workflow does for a DLL mod, on a machine with the game: it checks the tag out into a folder of its own, builds from that, runs the scan, zips `dist` with the licence, zips the source at the tag, and makes a draft release with both hashes, and each installed file's own, in its notes. The files are built on that machine, not on GitHub.

Pushing the tag also starts the workflow. Its first job sees that the mod has a `build.ps1` and says so in a notice; the build and release jobs are skipped, so nothing is built or released there.

## Files

The zip installs, under `<game>\Data\`:

- `CompanionRecall.esp`
- `CompanionRecall - Main.ba2`
- `MCM\Config\CompanionRecall\config.json` and `keybinds.json`
- `CompanionRecall-LICENSE.txt`

MCM keeps your key under its own `MCM\Settings\` folder. A save made with the mod holds its quest and script; see "No deserting mid-playthrough" on the mod's page.

## What the checks cover

- The tests cover the header rewrite, the hand-written links between the files, and the lines of the script's guards and calls as text: they fail when a guard is removed, commented out, moved, loses its `Return` or has its condition changed, and when a call is added on Heather or the player's inventory. They do not run the script, and a change that keeps those lines is not caught.
- The builder's read-back covers the plugin's shape, not whether the game accepts the record as written.
- Everything the script does is covered only by the in-game checks.
