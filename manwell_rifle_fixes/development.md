# Manwell Rifle Fixes: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about the Creation below was read from `ccSBJFO4002_ManwellRifle.esl` and its archive, as downloaded in December 2026 on game version 1.11.240, or is marked as inferred or not known. The in-game checks are kept outside the repository. Each fix but the NPC ammo list and the drum reload, which show nothing, was seen in game on the same meshes byte for byte and the same records but for the barrels' weight share; on a build of this source the game was seen to load the plugin and the archive, and the Rifle's handling, action point cost and weight were read from the records, not seen. The whole check table was not run on a build of this source, so the mod's pages say "built for".

## The parts

| Part | Where | What |
| --- | --- | --- |
| The plugin | [`src/builder/Program.cs`](src/builder/Program.cs) | `Manwell Rifle Fixes.esp`, written with [Mutagen](https://github.com/Mutagen-Modding/Mutagen): 2 weapons and 12 weapon parts, each the Creation's record with its fix or two. Light, two masters (`Fallout4.esm`, the Creation), no record of its own. |
| The meshes | [`src/builder/Nif.cs`](src/builder/Nif.cs) | Three of the Creation's meshes, each with one fix, packed into `Manwell Rifle Fixes - Main.ba2`. Made at build time from the Creation's archive; none is in this repository. |
| The archive reader | [`src/builder/Ba2.cs`](src/builder/Ba2.cs) | Reads the Creation's archive, and reads back the one the build packs. |
| The stock's values | [`src/builder/Stock.cs`](src/builder/Stock.cs) | What a Rifle barrel takes over from the Marksman's Stock, and what each barrel holds before. |

There is no script. Every fix first checks the value or file it replaces, so the build stops when the Creation is not as it was read.

## The fixes, and what each stands on

| # | Fix | What the Creation's files show |
| --- | --- | --- |
| 1 | Each of the Rifle's 7 barrels takes over 8 handling values of the Marksman's Stock: aim with sights -0.4, recoil -0.25 (both ends), stability +0.09, recoil build-up +1, sighting time +0.1, bash damage +1, AP cost +0.2 | The Rifle has no stock slot. Its stock is a shape in each barrel's mesh, named `ImprovedMarksmanStock1`, and the Rifle's barrels are entry for entry the Carbine's, so no stock value reaches the gun. Every stock of the Carbine gives the -0.4 aim share. |
| 2 | Short Ported Barrel: scope point `P-Scope001` renamed `P-Scope` | The Rifle's other six barrels call it `P-Scope`. |
| 3 | Medium Barrel: the stock shape's height set from -5.366 to the Short Barrel's -5.638 | The other six barrels have -5.638. |
| 4 | Lucky Marksman's Stock: two entries removed (an unnamed property, number 5, at a share of 4; and the damage beyond range set as a whole number) | The plain Marksman's Stock has neither, and with them gone the two stocks differ only by 2 Luck, which is what the description says. That these two entries are what breaks the gun's range is inferred. What property 5 does is not known. |
| 5 | Full Stock: `Stock_1.nif` replaced by the archive's `Stock.nif`, byte for byte | `Stock_1.nif` holds the short stock (its root is `ShortStock`). `Stock.nif` holds the full stock (`StandardStock0`) and no weapon part names it. |
| 6 | Lucky Marksman's Stock: the Hunter Skin's material swap added | The Hunter Skin is a part for a slot only the Carbine has, with no recipe, and the quest's script never attaches it: it names the Lucky stock and two legendary effects, nothing else. The swap names only the Creation's own materials. |
| 7 | Both Standard Receivers: the projectile count of 2 removed | Both guns' own records and the other 24 receivers give 1. Whether the second projectile added damage is not known. |
| 8 | Both guns: the ammo list for NPCs changed from the .44 list to the Hunting Rifle's | Both guns fire .308. The Hunting Rifle's list holds .308. No NPC record of the Creation carries either gun; they are in two lists of its own, which its quest adds to vendor lists. That the list is used only for an NPC who carries the gun is inferred. |
| 9 | Rifle: the keyword `ma_WeaponMaterialSwaps` removed | Paints fit a weapon by that keyword and attach to the paint slot. The Rifle has the keyword and no such slot; the Carbine has neither. |
| 10 | Both Drum Magazines: `AnimsLargeMag` added | The base game's drum magazines for the Combat Shotgun, Assault Rifle, Pipe Gun and Submachine Gun add it. Both Manwell guns use the Combat Shotgun's animations. Which keyword picks a reload animation is in the game's behaviour files, which were not read, and no change was seen in first person. |

**Fix 1 is a judgment, all of it.** That the Rifle should have a stock's handling is read from the meshes. Which stock, and how much of it, is our call:

- *Which stock:* the meshes name a marksman's stock, so the Marksman's values (the Full Stock's recoil and stability are a little lower; the Short Stock has no AP cost).
- *Its costs come with it.* The AP share (+0.2) and the slower sighting time are taken over with the benefits, so the fix is the stock and not a buff. Nothing in the files settles whether the author meant the Rifle to pay them; this makes a V.A.T.S. shot cost more than the gun shipped with.
- *Its weight does not.* The weight share (+0.4) is left out: the Rifle's base weight is 8 against the Carbine's 5, read as already counting the stock (inferred).
- *Not taken over either:* the stock's price, crafting rank and naming keywords.

A barrel that already holds one of the eight properties gets the sum, since shares of one property add up across a weapon's parts (inferred from how the base game's parts are built; the result was not measured). The builder holds each barrel to the values it was read with before adding, so a Creation that gained a stock's values by itself is never given them twice.

**Fix 6 is not the author's route.** The author's part sits in a slot of its own, so the finish would stay on the quest's gun. Here it rides on the stock: it moves with the stock, and a Lucky stock built at a workbench (the Creation has a recipe for it, behind Gun Nut 4) carries it too. Attaching the author's part would mean replacing the quest's compiled script.

**Left alone:** the two shotgun receivers without a recipe, the guns' base damage, the quest and its creature, the positions of the trigger, the reflex sight and the suppressed barrel's sights.

**Community Fixes Merged 4.7.6** was read beside this mod: its archive holds `Stock_1.nif` and `BarrelFlutedShortRifle_1.nif` at the same paths, each the same block for block as ours, and its plugin holds none of the 14 records. Whichever of the two archives loads later supplies those two meshes; the Medium Barrel's is ours alone.

## Build

The build needs an installed Fallout 4 with the Manwell Rifle Set and the Creation Kit's Archive2, the .NET 10 SDK and PowerShell 7:

```powershell
pwsh manwell_rifle_fixes\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path manwell_rifle_fixes\dist -Allow '<author name>'
```

[`src/build.ps1`](src/build.ps1) describes each step. To know:

- **No mesh is committed.** The three meshes are Bethesda's files with a few bytes changed (the full stock: none), so they are made on the machine that has the Creation and exist only in `dist\` and in the download.
- **The names and descriptions are read in English.** The Creation keeps them in string tables; the plugin holds them as text, so the two guns and twelve parts show in English in every game language.
- **Each mesh is read back after it is written, and the packed archive after it is packed:** exactly the three files, at the paths the Creation's records name, byte for byte. The builder also checks that those records name those paths, and that no other part names the full stock's file.
- **The builder reads the written plugin back:** light flag, two masters, 14 records and all the Creation's; each weapon's keywords and each part's entries are the Creation's, entry for entry, with exactly the fix's change; every name and mesh path as the Creation has it. Two builds of the plugin are byte for byte the same (seen: built twice).

[`test`](test) holds the tests of what needs no game, on made-up files: reading and writing a mesh file, the rename, the height, each refusing a file that is not as expected; the archive reader; what a barrel holds and takes over; and that the project still carries the line that keeps the built zip off GitHub. The build runs them first.

## Release

The built zip is uploaded to Nexus Mods only. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) builds it from the tag on a machine with the game, as for any mod without a DLL. Because this mod's `builder.csproj` says `<GitHubZip>false</GitHubZip>`, the draft release on GitHub carries the source zip alone, with the built zip's SHA-256 in its notes, and the built zip is left in `build\release\` (not committed). The script also refuses, whatever the project says, to upload a built zip that holds a mesh, or a source zip that holds a plugin, an archive or a mesh.

## Files

The zip installs, under `<game>\Data\`:

- `Manwell Rifle Fixes.esp`
- `Manwell Rifle Fixes - Main.ba2`
- `Manwell Rifle Fixes-LICENSE.txt` and `Manwell Rifle Fixes-NOTICE.txt`, which says whose the records and meshes are

The archive holds `Stock_1.nif`, `ManwellRifleVersion\BarrelFlutedShortRifle_1.nif` and `ManwellRifleVersion\BarrelMediumRifle_1.nif` under `Meshes\CreationClub\ccSBJFO4002\ManwellRifle\`, the paths the Creation's records name. It is the plugin's archive and the plugin loads after the Creation, so these win over the Creation's own (inferred from the load order; an archive of another plugin that loads later and holds the same paths wins over these).

## What the checks cover

- The tests cover the mesh edits and the archive reader on made-up files, not the Creation's files: for those the builder checks each file before it changes it and reads each result back.
- The builder's read-back covers what the plugin's weapons and parts hold in keywords, entries, names and mesh paths. It does not compare the records' other fields with the Creation's, and it says nothing of what the game makes of them.
- The release script's path that makes a release was not run before the first release; its dry run was.
- What each fix does in the game is covered only by the in-game checks.
