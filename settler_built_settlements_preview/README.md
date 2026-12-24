# Settler Built Settlements Preview

**Built for Fallout 4 version 1.10.163 (OG), the version [Life in the Ruins](https://www.nexusmods.com/fallout4/mods/62971) runs on. Not tested on 1.10.984 (next-gen) or 1.11.240 (Anniversary Edition).**

Inspection time! That yard is full of junk, your settlers are about to build on it, and you have no idea which floor is holding up the future. Guess wrong and the new shack hangs in mid-air. I have seen better planning from a radroach!

This mod shows you the plan first. Press one hotkey and everything that Settler Built Settlements will build there stands in front of you in see-through red. Walk through it, see what it stands on, then start swinging. Hoo-ah!

![A settlement with the preview on: the plan stands there in see-through red simple shapes](../docs/settler_built_settlements_preview/images/preview.jpg)

## What it does

- **One hotkey shows the plan** of the settlement you are in, every piece at its own place. Press it again and it is gone.
- **You cannot bump into it.** The red pieces have no collision: you walk through them, workshop mode does not pick them, and you can scrap the real thing behind one.
- **Simple shapes, plain orders.** A couch is a couch, a bed is a bed, a wall is a wall, each at the size of the real one. The fine detail is left out: a hole in a broken roof is not drawn, and a junk wall is boards with beams as deep as its junk.
- **It cleans up after itself.** The preview goes when you load a save and when you leave the settlement.
- **It knows what is built.** Once a plan is built it is not shown any more. At Sanctuary the key shows every stage you have not built yet.
- **It changes nothing.** The plans, the settlements and your own buildings are left as they are.

It covers the 21 settlements that Settler Built Settlements has plans for: Abernathy Farm, The Castle, Coastal Cottage, County Crossing, Croup Manor, Egret Tours Marina, Finch Farm, Graygarden, Hangman's Alley, Jamaica Plain, Kingsport Lighthouse, Nordhagen Beach, Oberland Station, Outpost Zimonja, Sanctuary, Somerville Place, Starlight Drive In, Sunshine Tidings, Taffington Boathouse, Tenpines Bluff and The Slog.

## Requirements

- [Settler Built Settlements](https://www.nexusmods.com/fallout4/mods/84015), with the plans of the settlements you want to see. This mod only shows its plans: without it, there is nothing to show. The previews are made from its version 1.2.0.
- What Settler Built Settlements itself requires; its page has the list.
- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Mod Configuration Menu](https://www.nexusmods.com/fallout4/mods/21497), for your game version.

**Why 1.10.163?** We built it while playing [Life in the Ruins](https://www.nexusmods.com/fallout4/mods/62971), a Wabbajack mod list that runs on that version. You do not need the list to use this mod. It may well work on a newer game, with the F4SE and Mod Configuration Menu made for that version, but we have not tried it. If you do, report back, soldier!

## Install

1. Download the main file from the Files tab of [the mod's page on Nexus Mods](https://www.nexusmods.com/fallout4/mods/113135). It is the simple version, the one we recommend; the optional file, which goes on top of it, is [the detailed version](#the-detailed-version-optional).
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\Settler Built Settlements Preview.esp`.
3. Switch `Settler Built Settlements Preview.esp` on. It is a light plugin: it takes no full plugin slot. Its place in the load order does not matter.
4. Start the game through F4SE. In MCM, open Settler Built Settlements Preview and set a key for "Show or hide the preview". Report for duty.

## The detailed version (optional)

The main file is the simple version, and the one we recommend: small, light to draw, and it shows what goes where. If you want a closer look at what gets built, soldier, the same page has an optional file with the detailed models.

**Warning: it is much heavier, which is why we recommend the simple version.** We have not measured the effect, but on a low-spec PC the game may stutter when you press the key, while it loads the larger model, most of all from a non-SSD drive. Your frame rate may also be lower while the preview is showing. If that happens, go back to the simple version: it shows you the same plan.

- **It draws the models themselves,** in the same red, in place of the simple shapes. The key and everything else stay the same.
- **It goes on top of the main file.** Install the main file first, then the optional one, and let it overwrite. If Mod Organizer 2 asks, choose Rename, not Merge or Replace, and put it below the main file in the left pane. Do it with the game closed.
- **Keep both files on the same version.** When you update one, update the other, or the preview may stand in the wrong place.
- **To go back,** turn the optional file off in your mod manager. If you installed by hand, install the main file again and let it overwrite.

From left to right: the simple version, the detailed version, and what gets built.

![The same view three times: a pile of crates and barrels as a simple red shape, as detailed red models, and as the real thing](../docs/settler_built_settlements_preview/images/simple-and-detailed.jpg)

## Good to know

- **If you want to scrap before you build, look first.** What a red piece stands on or leans against should stay. When in doubt, leave it standing.
- **Building first is still the safer order,** and the one Settler Built Settlements recommends: a piece whose ground you scrapped hangs in the air. This preview lowers that risk; it does not remove it.
- **What a plan takes away is not shown.** In 19 of the 21 settlements a plan also removes things when it is built: 466 objects (13 of them containers), and also seven corpses and a turret. Empty the containers before you build. All but County Crossing and The Castle are affected.
- **Nothing runs while no preview is shown.** While one is, the script looks every 3 seconds whether you are still there.
- **One press a second.** Quicker presses are dropped.
- **Another version of the plans** may differ from what you see here. If a plan changes, this mod has to be built anew.
- **Hide the preview before you remove this mod,** and save. It has a script and a quest, which a save keeps, so in the middle of a playthrough it is better to leave it in and clear the key.
- **The plugin is light and must stay so.** Don't remove its light flag or merge it into another plugin: saves and the script find its quest by its ID. That's an order.

## Credits

[Settler Built Settlements](https://www.nexusmods.com/fallout4/mods/84015) is the mod this one is built around. All the building is done by that mod. Give it your endorsement, soldier.

The simple shapes are drawn by this mod: no model of the game, of Settler Built Settlements or of the plans is in the simple version. The optional file is made of copies of those models.

## For developers

How the mod works, how it is built and released, how to build the detailed models, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE) for everything in this repository. The downloads also hold the layouts of the building plans, as the places of their red pieces, and the optional file holds copies of models of the game, its DLC and Settler Built Settlements. The layouts and the models are their authors' and Bethesda's, the licence does not cover them, and they are not in this repository: the build reads them from your own copies.
