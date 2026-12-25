# Codsworth Stuck Fix: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about the game below was read in December 2026 from the two versions' own files (`Fallout4 - Misc.ba2` of 1.10.163 and of 1.11.240) and from saves of a game on 1.10.163 with Creation Club content and other mods; or it is marked as inferred or not known. The in-game checks are kept outside the repository.

## The parts

| Part | Where | What |
| --- | --- | --- |
| The script | [`src/scripts/CreationClub/StartAfterCharGenScript.psc`](src/scripts/CreationClub/StartAfterCharGenScript.psc) | Our script. It has the name of the game's own and is installed as a loose file, which the game takes in place of the copy in its archive. |
| The listing | [`src/builder/PexListing.cs`](src/builder/PexListing.cs) | Writes out everything in a compiled script that decides what it does, so that two can be compared. |
| The archive reader | [`src/builder/Ba2.cs`](src/builder/Ba2.cs) | Reads the game's own script out of its archive. |
| The header | [`src/builder/PexHeader.cs`](src/builder/PexHeader.cs) | Takes the build machine's names out of the compiled script. |
| The builder | [`src/builder/Program.cs`](src/builder/Program.cs) | The two commands the build runs. |

There is no plugin and no archive.

## The freeze, as read from a save

| What | Status |
| --- | --- |
| The main quest (`MQ102`) had done stages 10 (the vault exit) and 15, and neither 20 (coming home), 22 (the holotape) nor 30 (the search). | Read from the save |
| Codsworth's quest (`DialogueCodsworthPostWar`) had done its stage 50, "start the search". The first thing that stage does is set `MQ102` to 30. | Read from the save and the script |
| 23 scripts were running or waiting. One was inside `MQ102`: the starter script on the Halloween Workshop's radio quest (`ccFSVFO4007_RadioQuest`), asking whether stage 10 is done. 17 waited for `MQ102`. | Read from the save |
| At the same moment a script of another mod was setting a stage on that same radio quest, and had not come back either. | Read from the save |
| The two block each other. | Inferred |
| Why neither call returns. | Not known: it is inside the game's program |
| That Bethesda rewrote its script because of this freeze. | Not known |

## The two versions of the game's script

| | 1.10.163 (compiled 2019-11-25) | 1.11.240 (compiled 2023-02-28), and ours |
| --- | --- | --- |
| When the quest starts up | Asks `MQ102` whether the watched stage is done. If yes, sets its own stage at once. | Asks the same question. If yes, sets its own stage after 5 seconds. |
| If the stage is not done | Listens to `MQ102` | Listens to `MQ102` |
| Each time `MQ102` sets a stage | Asks `MQ102` the question again | Compares the stage number it is told; asks `MQ102` nothing |
| Before setting its own stage | Checks nothing | Checks that it is not done already |

Neither stops listening. The first question is asked in both.

Version 1.10.984 has the newer script too: its `Fallout4 - Misc.ba2`, as Steam gives it out (depot 377163, manifest 8681102885670959037), is the same file as that of 1.11.240, byte for byte. That this manifest is version 1.10.984 is from community lists of Steam's versions.

## How ours is held to the game's

"The same behaviour" is checked by the build, on the two compiled scripts, not by reading them side by side.

- **Compared:** the script's name and parent; every variable and property with its type, flags and default; every state and function by name, with its types and flags; every instruction in order, with every argument, numbers with a fraction by their bits and texts by letter case.
- **Left out, because it does nothing:** the header, the debug information (line numbers) and the documentation texts.
- **Taken as equal, because nothing outside a function can see it:** the names of parameters and the numbers of the compiler's own temporary variables. Letter case in names too, which Papyrus ignores, and the order in which variables, properties, states and functions stand in the file.
- **Not compared:** what the game makes of the two. That is for the in-game checks.
- An instruction, a value or a layout the listing does not know stops the build.
- A script that is the game's own file, byte for byte, is refused: that file is not ours to give away.

Our script was written from what the game's compiled script does. The game's source of it, which comes with the Creation Kit, was not opened, and the build deletes it from its copy of the script sources before compiling.

## Build

The build needs Fallout 4 1.11.240 with the Creation Kit's tools (it holds the script to compare with), the .NET 10 SDK and PowerShell 7:

```powershell
pwsh codsworth_stuck_fix\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path codsworth_stuck_fix\dist
```

[`src/build.ps1`](src/build.ps1) describes each step. The script runs on 1.10.163 though it is compiled with the newer game's tools: both games' own copies have the same file format (3.9), and it calls only functions the older game has.

## Release

A GitHub runner has no game, so the release workflow cannot build this mod. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) builds it from the tag on a machine with the game, runs the scan, zips `dist` with the licence, and makes a draft release. The project file's `<NoPlugin>true</NoPlugin>` tells it that there is no plugin.

## Files

The zip installs, under `<game>\Data\`:

- `Scripts\CreationClub\StartAfterCharGenScript.pex`
- `Codsworth Stuck Fix-LICENSE.txt`

## What the checks cover

- The tests ([`test`](test)) run the listing on made-up scripts: the kinds of change that do nothing must show no difference, and changes that do something must each show one. They cover the header and the archive reader too. The build runs them first.
- The comparison covers our script against the script of the game it is built with. It says nothing of a later version's.
- Neither covers the freeze itself. It does not happen every time, so runs without it are evidence, not proof.
- In game, in December 2026, on 1.10.163: four runs out of four from one save inside the vault, on a build of this source, two with the persuasion check passed and two with the food refused. In a save of each kind the main quest had done its stage 30.
