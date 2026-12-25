# Codsworth Stuck Fix

**For Fallout 4 version 1.10.163 ("OG", "old-gen"). Versions 1.10.984 (next-gen) and 1.11.240 (Anniversary Edition) do not need it. See "Which versions need it".**

Fixes a freeze of the main quest at the start of the game: Codsworth gets stuck in Sanctuary, does not give you the holotape and does not search the houses. It can happen on game version 1.10.163 with Creation Club content installed.

## The problem

You leave Vault 111, walk home to Sanctuary and talk to Codsworth. Then:

- Codsworth stands still after the talk. He does not start to search the houses in Sanctuary with you.
- He does not give you the holotape ("Hi, Honey!"), even when you pass the persuasion check.
- The quest **Out of Time** does not advance, so he never sends you on to Concord.
- Waiting does not help, and neither does another answer in the talk.
- It does not happen every time. Loading a save from before you left the vault and walking out again can end differently.

## Which versions need it

| Game version | Needs this mod? |
| --- | --- |
| **1.10.163** (OG, old-gen) | **Yes**, if Codsworth gets stuck as described above. |
| **1.11.240** (Anniversary Edition) | **No.** It already has Bethesda's newer version of the script that causes this. |
| **1.10.984** (next-gen) | **No.** It already has Bethesda's newer version of the script that causes this. |

Other versions are not checked.

## The cause

The main quest is already frozen when you reach Codsworth. He is only where it shows.

- Creation Club quests wait for you to leave the vault. They share one script of the game for that, `CreationClub:StartAfterCharGenScript`. Quests of other mods can use it too.
- In game version 1.10.163, every quest with that script asks the main quest a question each time the main quest moves on a stage.
- In a save made while Codsworth was stuck, one of those questions had never come back. The main quest was held by it, and 17 other scripts were waiting in line, Codsworth's search among them.
- In that game another mod was setting a stage on the same Creation Club quest at that moment. Whether the freeze needs that is not known.

Bethesda has since rewritten that script. The newer one no longer asks: it goes by the stage number the game tells it. This mod brings the same behaviour to 1.10.163.

## Requirements

- **Fallout 4 version 1.10.163.**
- Nothing else. No F4SE, no plugin, no load order.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\Scripts\CreationClub\StartAfterCharGenScript.pex`.
3. Load a save from **before you left Vault 111**, or start a new game.

If you install by hand, the game must be set up to use loose files, as for any mod with loose files.

## Good to know

- **Tested in game** on 1.10.163, with Creation Club content and many other mods: four runs out of four from one save inside the vault, two with the persuasion check passed and two with the food refused. Codsworth searched the houses each time, and gave the holotape after the persuasion. The same setup had got stuck several times before. The freeze does not happen every time, so this is strong evidence, not proof.
- **Already stuck?** Go back to a save from inside the vault. A save made while the main quest is frozen has the freeze in it, and this mod is not expected to free it.
- **What it changes:** one script, the one named above. The Creation Club quests still start when you leave the vault. A quest that is added to a game where you have left it already starts 5 seconds later, not at once, as in the newer game.
- **It is not a delay mod.** The quests are neither spread out nor held back.
- **Another mod with the same file:** if another mod replaces `Scripts\CreationClub\StartAfterCharGenScript.pex`, only one of the two can win. Let this one win, or choose the other.
- **It fixes this one cause.** Codsworth can get stuck for other reasons, and a mod can have a script of its own that asks the main quest in the same way. The new script still asks the main quest one question, when a quest that uses it starts up; Bethesda's does the same.

## How it was made

The script is written by us and does what Bethesda's newer script does. The build compares the two, instruction by instruction, and stops at any difference in what they do. No file of the game is in the download.

## For developers

How the freeze was read, how the comparison works, how the mod is built and released, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE).
