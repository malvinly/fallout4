# Tales from the Commonwealth Perk Fixes: how it works

For readers of the source. The mod's page is [README.md](README.md).

What is said about the game below was read from `Fallout4.exe` 1.11.240 (Steam) and `Fallout4.esm`; what is said about the mod, from `3DNPC_FO4.esp` of Tales from the Commonwealth 3.02 and from the pages named, in December 2026; or it is marked as inferred or not known. The in-game checks are kept outside the repository. On the files of release 1.0.0's zip, in December 2026, a bar that paid for 12 V.A.T.S. attacks with neither perk paid for 14 with Perfect Weapon, 14 with Fox Hunting and 15 with both; the perks were added by console. Two rows of the table were not run, and the pages name the one a player can meet: a save that already had a perk before the fix was installed. The other is the count with the plugin switched off.

## The parts

| Part | Where | What |
| --- | --- | --- |
| The fix | [`src/builder/Fix.cs`](src/builder/Fix.cs) | The value both perks ship with, the value written, and how the one entry to change is recognised. |
| The byte reader | [`src/builder/Raw.cs`](src/builder/Raw.cs) | Reads one perk record from a plugin file as bytes, and holds a written record to the mod's own with exactly the fix. |
| The plugin | [`src/builder/Program.cs`](src/builder/Program.cs) | `Tales from the Commonwealth Perk Fixes.esp`, written with [Mutagen](https://github.com/Mutagen-Modding/Mutagen): the mod's two perk records, each with one number changed. Light, two masters (`Fallout4.esm`, `3DNPC_FO4.esp`), no record of its own. |

There is no script and no archive.

## The bug, and what it stands on

| What | Where it was read |
| --- | --- |
| Perfect Weapon (`f3DNPC_ComR404Perk`, record `0138F6`) is two entries: "Mod My Critical Hit Damage Mult" × 1.1 and "Mod VATS Attack Action Points" × 1.1. Fox Hunting (`f3DNPC_ComAudreyPerkV`, record `002F65`) is two: "Mod Weapon Attack Damage" × 1.1 for weapons with the keyword `WeaponTypeAutomatic`, and "Mod VATS Attack Action Points" × 1.1. Neither has an ability, a script or a condition on its owner. | The two records. The entry point names are the game's own, from the table in the exe. |
| The value that entry point changes is what a V.A.T.S. attack costs. | The exe: where a V.A.T.S. attack is queued, the attack's AP cost is handed to entry point 79 and the result is what is charged. |
| A factor above 1 on it is a penalty. | `Fallout4.esm`: the legendary effect Stalker's multiplies the same entry point by 2 and its text says "costs more AP"; VATS Enhanced lowers it by 10% and says "10% reduction in Action Point costs in VATS". |
| The perks' texts promise a bonus: "your VATS AP and critical hit damage has increased by 10%" and "you receive 10% more Action Points in VATS and 10% more damage with automatic weapons". | The two records' descriptions. |
| The author's wiki lists the perks as "AP +10%, Critical Damage +10%" and "10% more Action Points in VATS and 10% more damage with automatic weapons". | The R4-04 and Audrey pages of the wiki on 3dnpc.com. |
| A player counted 6 V.A.T.S. shots with Fox Hunting and 7 without. | A comment of January 2026 on the mod's Nexus page. Not repeated here. |

**That the penalty is a mistake is our reading,** from the texts and the wiki. No statement of the author on it was found. The mod's page on Nexus has no changelog and no bug tab.

**The value is a judgment.** The texts speak of more Action Points, not of a cheaper attack, and the perks use the cost. The fix keeps the entry point and writes 1 ÷ 1.1, which pays for 1.1 times as many attacks from the same bar. It leaves the size of the bar alone: the bar on screen does not grow.

**The example on the mod's page is arithmetic,** 210 AP divided by the cost of an attack, rounded down to whole attacks. Whether the game rounds the cost of an attack after the perk's factor was not read, so the counts in the game can differ by one. The counts seen in game (12, 14, 14 and 15) are what the arithmetic gives for a bar of between 12.73 and 13 attacks: 14 is the whole part of that bar times 1.1, and 15 of that bar times 1.21.

**With both perks** the two factors are expected to multiply, to 1.21 times the attacks. That was not traced in the exe. In game both perks counted: 15 attacks with both against 14 with one. That count fits a product of the two; a single count cannot tell a product from another way of combining them.

**A save that already has a perk** is expected to get the fixed value on its next load, on the understanding that the game takes a perk's entries from the plugin and not from the save. That was not read from the exe and was not tested: the in-game counts were made with perks added after the fix was installed.

**Left alone:** each perk's other entry, the texts, how the perks are given, and the mod's other two companion perks (Social Climber, Bird Spotter), which hold no entry on a cost.

## Permission

The plugin holds changed copies of two of Kris Takahashi's records. The page of Tales from the Commonwealth on Nexus Mods, read in December 2026, states no permission for or against patches that carry the mod's records: its permissions section holds one instruction, about the radio skits, and credits. The author was not asked. The mod is published on Nexus Mods on that footing, as a patch that needs the mod, with a notice in the download that says whose the records are. The built plugin is kept off GitHub.

## Build

The build needs an installed Fallout 4 with Tales from the Commonwealth, the .NET 10 SDK and PowerShell 7:

```powershell
pwsh tales_perk_fixes\src\build.ps1 -GamePath '<game>'
pwsh tools\scan-built-files.ps1 -Path tales_perk_fixes\dist -Allow '<author name>'
```

[`src/build.ps1`](src/build.ps1) describes each step. To know:

- **No record of the mod is committed.** The plugin is made on the machine that has the mod and exists only in `dist\` and in the download.
- **The fix checks what it replaces.** Each perk must be the record with its editor ID and name, hold exactly two entries, both value-changing, and have exactly one on the V.A.T.S. attack cost that multiplies by 1.1, bit for bit. Otherwise the build stops.
- **The builder reads the written plugin back:** light flag, two masters, two records and both the mod's; each perk is the mod's record with exactly the one value changed, compared field for field as Mutagen compares records, the conditions' contents among them. That comparison is also shown to fail on three changed copies: the unfixed perk, the other entry changed, and for Fox Hunting a condition's value changed.
- **Then it reads both files as bytes, without the library:** each written perk has the mod's record flags and the mod's subrecords, in order and byte for byte, but for the four bytes of the one value; and the entry that value belongs to says, in its own bytes, entry point 79 and function 3.

[`test`](test) holds the tests of what needs no game, on made-up entries and made-up plugin files: the entry is found; a perk that is not as read is refused; the byte reader finds a perk and refuses a record that is not the shipped one with exactly the fix; the arithmetic of the mod's pages; and that the project still carries the line that keeps the built zip off GitHub. The build runs them first.

## Release

The built zip is uploaded to Nexus Mods only, since it holds two records of another author's mod. [`tools/release-data-mod.ps1`](../tools/release-data-mod.ps1) builds it from the tag on a machine with the game and the mod. Because this mod's `builder.csproj` says `<GitHubZip>false</GitHubZip>`, the draft release on GitHub carries the source zip alone, with the built zip's SHA-256 in its notes, and the built zip is left in `build\release\` (not committed). Apart from that line, the script refuses to upload a built zip whose plugin names a master other than `Fallout4.esm` and the DLC, as this one does.

## Files

The zip installs, under `<game>\Data\`:

- `Tales from the Commonwealth Perk Fixes.esp`
- `Tales from the Commonwealth Perk Fixes-LICENSE.txt` and `Tales from the Commonwealth Perk Fixes-NOTICE.txt`, which says whose the records are

## What the checks cover

- The tests cover how the entry is recognised, the byte reader and the arithmetic, on made-up entries and files, not on the mod's records: for those the builder checks each perk before it changes it and reads the result back.
- The arithmetic tests check the numbers on the mod's pages. They say nothing of how the game charges an attack or combines two perks.
- The builder's read-back covers the two records whole, through the library and byte for byte. It does not read a compressed record or one with an oversized subrecord, and stops on either. It says nothing of what the game makes of the records.
- What the fix does in the game is covered only by the in-game checks: four counts on one bar, one gun and one target. A save that already had a perk was not among them.
