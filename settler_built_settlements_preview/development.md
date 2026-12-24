# Settler Built Settlements Preview: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about Settler Built Settlements below was read from its plugins and its script, or it is marked as inferred.

## The parts

| Part | Where | What |
| --- | --- | --- |
| The builder | [`src/builder`](src/builder) | Reads the plans and writes the plugin and a model for each plan. Uses [Mutagen](https://github.com/Mutagen-Modding/Mutagen) for the plugins. |
| The shapes | [`src/builder/Shapes.cs`](src/builder/Shapes.cs) | The simple shapes: 88 of them, made of boxes, cylinders and slanted slabs. |
| The table | [`src/builder/models.tsv`](src/builder/models.tsv) | Which shape stands for which of the 424 models the plans use, and which way it faces. |
| The script | [`src/scripts/SettlerBuiltSettlementsPreview/MainScript.psc`](src/scripts/SettlerBuiltSettlementsPreview/MainScript.psc) | On the plugin's quest. Everything the mod does at run time. |
| The MCM page | [`src/mcm`](src/mcm) | One hotkey. |

## What a plan is

Each plan plugin of Settler Built Settlements places every object of the finished settlement in the world, switched off, with one marker as its enable parent. The building supplies' script switches the marker on once you have left, and with it the whole settlement. Objects that hang on the marker the other way round are there until the plan is built, and then go: 466 objects (13 of them containers), and also 7 corpses and a turret, in version 1.2.0. They are not part of the preview; the build counts them.

There are 23 plans for 21 settlements: Sanctuary has three, in one plugin.

## A press

The MCM key calls a global function, which fetches the quest by its form ID and calls `Toggle` on it (an MCM key that calls a function on the quest directly did nothing in the game in an earlier mod of this design; a global function did).

1. A press while another runs, or within 1 second of the last, returns at once.
2. In the Commonwealth, the script takes the nearest plan whose middle is within reach of the player: as far as its outermost piece and 1,500 units (about 21 m) more. That names the settlement.
3. For each plan of that settlement it fetches the marker by file name and ID. A marker that is switched off is a plan not built yet: its model is placed at the plan's middle. The marker is only asked whether it is off.
4. A second press, a loaded save (after a press that was under way when it was made has ended), or a look every 3 seconds that finds the player out of reach deletes what was placed.

## The two downloads

The main file is the mod, drawn with simple shapes. The optional file holds the same 23 models under the same names, drawn with the models themselves, and a notice: no plugin, no script, no page. Installed over the main file it takes the simple models' place, and nothing in the mod knows which of the two it shows. Both have their middle at the same place, which the plugin holds, since both are built from the same plans: the build stops on any others. Nothing of the optional file is kept by a save.

## The models

A preview is one model for the whole plan, with one shape for each piece at the piece's own place and turn. It has no collision, which is why the player walks through it and workshop mode does not pick it. Every shape has a look (`BSEffectShaderProperty`) and a blending block of its own: with one shared by all, the game drew only a piece or two at a time.

A shape takes nothing from the game's model but its size: it is stretched to that box and turned as the table says. The build then compares the two in space, in cells of 35 units, and stops when more than 24 cells and a twentieth of either surface have nothing of the other beside them ([`Likeness.cs`](src/builder/Likeness.cs)). Seven models are let through by name in [`Program.cs`](src/builder/Program.cs): what their shapes leave out is loose boards, blocks, posts and nets. A model the table does not know stops the build and is named, so a plan that uses a new object needs a line in the table first. The build also stops when a plan adds something the preview could not show: an object that is in no file, an actor or a trap, a piece on a marker it does not know or on a marker of another mod. And it stops when the plans are not the ones the pages were written from: their counts and the place of every piece are held to one line in [`Program.cs`](src/builder/Program.cs).

The game's own copy of a model is used where the game has one, whatever other mods are installed. Any other model is taken from the folders of the plans, or, when they lack it, from the game's `Data` folder.

## Build

The build needs an installed Fallout 4 with all six DLC and the Creation Kit's tools, Settler Built Settlements with all its plans, the .NET 10 SDK and PowerShell 7:

```powershell
pwsh settler_built_settlements_preview\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path settler_built_settlements_preview\dist -Allow '<author name>'
```

The plans are looked for in `<game>\Data`. Where a mod manager keeps them in a folder of its own, add `-PlansPath '<folder>;<folder>'`, or set the environment variable `SBS_PATH` to the same. A later folder wins over an earlier one.

**The detailed models.** Add `-Detailed`, and the build fills `settler_built_settlements_preview\dist-detailed` in place of `dist`; scan that folder too. The models in it are copies of the game's and of Settler Built Settlements', made from your own files. They are never committed and never uploaded to GitHub.

[`src/build.ps1`](src/build.ps1) describes each step. Four things to know:

- **The script compiler is never started in the game folder.** It targets .NET 2.0, and started there on a machine without .NET Framework 3.5 it only brings up Windows' prompt to install that. The build runs a copy with a config that puts it on .NET Framework 4.
- **A compiled script records the folder it was compiled in, the user and the computer.** The build rewrites that header ([`src/builder/PexHeader.cs`](src/builder/PexHeader.cs)), and `scan-built-files.ps1` then searches everything built.
- **The script is not compiled in release mode.** The compiler's `-r` takes every call to the game's `Debug` script out, and with it the mod's messages to the player. The build stops when a message is missing.
- **The builder reads back what it wrote:** the plugin's records, lists and flags, how the quest starts, and every piece of every model. A simple shape has to lie within its game model's box to 0.5 units and fill at least 0.6 of it along each side; a detailed one has to have every corner of every triangle where the game's model has it, to 0.5 units, facing the same way. At every piece the key has to show that piece's settlement.

[`test`](test) holds the tests of what needs no game: the script header, the shapes, the model writer and reader, the archive reader, the names and IDs written by hand in more than one file, the order of the plans, and the script's guards, read as text with the comments cut off. The build runs them first.

## Whose the layouts are

The places of the red pieces come from the plans, which are their authors' work. The licence does not cover them. The optional file is made of copies of the models the plans use: the game's and its DLC's, which are Bethesda's, and Settler Built Settlements' own. Each download says so in a notice, and both built zips are kept off GitHub.

## Release

A GitHub runner has no game, so the release workflow cannot build this mod. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) does what the workflow does for a DLL mod, on a machine with the game: it checks the tag out into a folder of its own, builds from that, runs the scan, zips `dist` (with the notice on whose the layouts are) and the licence, zips the source at the tag, and makes a draft release. It passes only the game's folder on, so set `SBS_PATH` first when the plans are not in the game's Data folder.

Before the source zip it also builds with `-Detailed`, scans that folder and zips it as `settler_built_settlements_preview-<version>-detailed.zip`.

Both zips are published on Nexus Mods only, the simple one as the main file and the detailed one as an optional file: the previews follow the layouts of the plans, which are their authors' work, and the detailed one holds copies of models. The project file's `<GitHubZip>false</GitHubZip>` keeps them off GitHub, the script refuses to release a mod whose build has a `-Detailed` switch without that line, and both are left in `build\release\` (not committed).

Upload both files with every release, also when only one has changed: a model stands around its plan's middle, which only the main file's plugin holds, so files of two versions may not fit each other. The optional file's description on Nexus:

> Optional. Needs the main file; install this on top of it. Draws the previews with the real models. On low-spec PCs, above all without an SSD, the game may stutter when the preview loads, and run slower while it is showing. We recommend the main file alone.

The order of the plans in [`src/builder/Plans.cs`](src/builder/Plans.cs) gives each model its form ID, which a save keeps while a preview is shown. New plans go at the end.

## Files

The main file installs, under `<game>\Data\`:

- `Settler Built Settlements Preview.esp`
- `Meshes\SettlerBuiltSettlementsPreview\`, 23 models
- `Scripts\SettlerBuiltSettlementsPreview\MainScript.pex`
- `MCM\Config\SettlerBuiltSettlementsPreview\config.json` and `keybinds.json`
- `Settler Built Settlements Preview-NOTICE.txt` and `Settler Built Settlements Preview-LICENSE.txt`

The optional file installs 23 models under the same names in `Meshes\SettlerBuiltSettlementsPreview\`, `Settler Built Settlements Preview Detailed-NOTICE.txt`, and the same licence.

MCM keeps your key under its own `MCM\Settings\` folder.

## What the checks cover

- The tests cover the shapes, the files the builder writes and reads, the hand-written links between the files, and the lines of the script's guards as text. They do not run the script, and a change to it that keeps those lines is not caught.
- The look of the shapes (their colour and how see-through they are) is held to the bytes it has now. Whether the game draws it right is seen only in the game.
- The comparison of a shape with its model finds a wall or a roof that is missing or in the wrong place on the larger pieces. It lets differences of up to 35 to 70 units (half a metre to a metre) pass, says nothing of small items, and says nothing of the seven models it lets through.
- The read-back compares with the pieces the builder took from the plans. That these are all of them rests on the stops named under "The models", which no test covers.
- The sizes come from the builder's own reading of the game's models. The tests hold that reader to small models made for it; no other program is asked. The same reader reads the written models back, so what it would miss in a game model it would miss there too.
- Everything the script does is covered only by the in-game checks.
