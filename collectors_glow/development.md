# Collectors Glow: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about the game below was read from `Fallout4.esm` 1.11.240 and the game's script sources, or is marked as inferred or not known. The mod's in-game checks, which are kept outside the repository, were run on version 1.0.0 with game version 1.11.240 and passed. Version 1.0.1 changed which keyword the search for bobbleheads asks for, and they have not been run on it. What they did not settle is marked as not known where it comes up.

## The parts

| Part | Where | What |
| --- | --- | --- |
| The plugin | [`src/builder/Program.cs`](src/builder/Program.cs) | `CollectorsGlow.esp`, written with [Mutagen](https://github.com/Mutagen-Modding/Mutagen): 3 quests, 9 effect shaders, 1 list of them, 13 globals. Light, one master (`Fallout4.esm`), only records of its own. |
| The script | [`src/scripts/CollectorsGlow/MainScript.psc`](src/scripts/CollectorsGlow/MainScript.psc) | On the main quest. Everything the mod does at run time. |
| The palettes | [`src/builder/Gradient.cs`](src/builder/Gradient.cs) | One 32 × 32 texture per colour, computed. |
| The MCM page | [`src/mcm`](src/mcm) | Switches, sliders and colour lists that write the plugin's globals; one key. |

## Bobbleheads and perk magazines

Every 3 seconds the script's one timer runs one look per kind:

1. `FindAllReferencesWithKeyword` around the player: `FeaturedItem` for bobbleheads, `PerkMagKeyword` for magazines, each out to 1.5 times its distance. One search per keyword, never a list of keywords. The search for bobbleheads does not ask for `BobbleheadKeyword`: another mod can put that one on everyday items such as bottles and toys, and every one of them nearby would be tested on every look.
2. Items it holds that are no longer returned, are switched off or sit in a container (picked up) lose their shader and leave the quest's reference collection for that kind.
3. Items returned that it does not hold yet are taken when they carry the kind's second keyword (`BobbleheadKeyword` for a bobblehead; a magazine needs none), do not carry `BlockWorkshopInteractionKeyword` (the copies on stands and racks), are drawn and are within the distance. A taken item gets the shader and joins the collection.
4. Each kind has a quest of its own with one objective, which points at that kind's collection, so showing it marks every item in it. Two quests because the Pip-Boy tracks and untracks per quest: with both objectives on one quest, clicking either toggled both (seen in game). The magazine quest carries no script; the main quest's script drives both. It is shown again whenever an item joins, so the new item gets its marker.

**Cost.** A kind with highlight and marker both off, and nothing held, returns before any search. A look with nothing near and nothing held returns after the search. The loops run over the items near and held, a handful at most: in the game and its six DLC no placed item with `FeaturedItem` has more than 9 of them, itself included, within the 37.5 m searched at the default distance (counted from the plugins' placed references; what lists and scripts place while playing is not in the count). There is no per-item script and no second timer.

**On load** the next look stops and plays the shader again on every held item: whether a loaded game still shows a shader played before the save is not known, and stop-then-play is right either way. A look that a save caught halfway goes on after the load; the timer started on load waits for it instead of starting a second look beside it.

**Not handled:** an item picked up and dropped again within one 3-second look keeps its marker and may lose its glow until it leaves the distance and comes back (inferred: the shader was on the 3D it had before).

## Bodies

The MCM key calls a global function, which fetches the main quest by its form ID and calls `ShowCorpses` on it (an MCM key that calls a function on the quest directly did nothing in the game in an earlier build of this design; a global function did).

1. The script writes the distance, in game units, into a global and starts the corpse quest.
2. Starting the quest lets the game fill its one alias, a reference collection: actors only, in the loaded area, dead ones allowed, the closest first, at most 40, with two conditions: `GetDead` is 1 and `GetDistance` to the player is at most the global. The fill is shaped as the base game's `AO_Dogmeat_FindHostile` fills its collection (loaded area, actors only, a distance against a global).
3. The script plays the shader on each body for the set time (`EffectShader.Play` takes a duration), stops the quest and waits, two seconds at most, until it has stopped, so the next press finds it ready. With "skip empty bodies" on, a body whose `GetItemCount()` is 0 is left out; the game's script source says that call with no item "counts every item in the inventory". Whether a looted body still holds items the player cannot see is not known.
4. Ash and goo piles are activators, not actors (11 in `Fallout4.esm` carry `IsAshpile`), so one keyword search finds them, and each gets the shader for the same time. What a pile holds is not on the pile, so piles are never tested for being empty.

Nothing runs for bodies between presses.

## The glow

Each colour is a copy of `Fallout4.esm`'s `DetectLifePATargetFXS` (light is added; a scan-line texture scrolls across the fill; a palette texture colours it) with:

- the edge colour and the palette path of the preset;
- no edge pulse (the game's amplitude is 0.25);
- fill strength 0.5 at first and lasting (the game's: 0.12 and 0.018) and edge strength 1 lasting (the game's: 0.75).

The strengths are choices, judged by eye in the game. The record's flags are as the game has them, `0x3888E` as Mutagen reads them.

A palette is 32 × 32, uncompressed B8G8R8A8 with six mip levels: the layout of the game's own palette for that shader, which was read for its layout only. Ours is computed: transparent along the top row, opaque along the bottom, dimmer at the left than at the right. How the game samples a palette is inferred from that layout.

F4SE has no script function that changes a shader's colour at run time, so there is one shader record per colour, held in a form list in the order of the MCM page's colour list. MCM stores a colour as its place in that list: new colours go at the end.

## Build

The build needs an installed Fallout 4 with the Creation Kit's tools, the .NET 10 SDK and PowerShell 7:

```powershell
pwsh collectors_glow\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path collectors_glow\dist -Allow '<author name>'
```

[`src/build.ps1`](src/build.ps1) describes each step. Three things to know:

- **The script compiler is never started in the game folder.** It targets .NET 2.0, and started there on a machine without .NET Framework 3.5 it only brings up Windows' prompt to install that. The build runs a copy with a config that puts it on .NET Framework 4.
- **A compiled script records the folder it was compiled in, the user and the computer.** The build rewrites that header ([`src/builder/PexHeader.cs`](src/builder/PexHeader.cs)), and `scan-built-files.ps1` then searches everything built.
- **The game's build is not checked;** the record is. The builder stops when `DetectLifePATargetFXS` differs in any field from what was read on 1.11.240 (nine fields by name, then a fingerprint of all of them), so the plugin holds no value that this repository does not state. Two builds of the plugin are byte for byte the same (seen: built twice, same SHA-256). The script archive is not: the compiler writes the compile time into the script, and the build leaves it there, since whether the game reads it is not known.
- **The builder reads the written plugin back:** light flag, one master, 26 records, all its own, the shader list in preset order.

[`test`](test) holds the tests of what needs no game: the palette textures, the script header, and the names and IDs written by hand in more than one file (the script's properties against the plugin's, each MCM control against its global, the colour lists against the presets, the key against the script's function, the quest's form ID). The build runs them first.

## Release

A GitHub runner has no game, so the release workflow cannot build this mod. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) does what the workflow does for a DLL mod, on a machine with the game: it checks the tag out into a folder of its own, builds from that, runs the scan, zips `dist` with the licence, zips the source at the tag, and makes a draft release with both hashes, and each installed file's own, in its notes. The files are built on that machine, not on GitHub. Anyone with the game can build the tag and compare: the plugin, the textures archive and the MCM files come out the same; the script archive differs by its compile time.

Pushing the tag also starts the workflow. Its first job sees that the mod has a `build.ps1` and says so in a notice; the build and release jobs are skipped, so nothing is built or released there.

## Files

The zip installs, under `<game>\Data\`:

- `CollectorsGlow.esp`
- `CollectorsGlow - Main.ba2`
- `CollectorsGlow - Textures.ba2`
- `MCM\Config\CollectorsGlow\config.json` and `keybinds.json`
- `CollectorsGlow-LICENSE.txt`

MCM keeps your key under its own `MCM\Settings\` folder. A save made with the mod holds its quest and script; see "Don't remove it mid-playthrough" on the mod's page.

## What the checks cover

- The tests cover the palette file's layout and pixels, the header rewrite and the hand-written links between the files, not what the plugin's records do and not what the script does.
- The builder's read-back covers the plugin's shape, not whether the game accepts every record as written.
- Everything the script does is covered only by the in-game checks.
