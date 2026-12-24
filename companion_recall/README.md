# Companion Recall

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

Fall in, soldier! Your companion is stuck behind a door three rooms back. Your dog is guarding a ditch you left an hour ago. An army that cannot keep formation is a parade of stragglers, and Uncle Sam does not wait for stragglers.

This mod gives you one key. Press it and your followers report to your position, on the double. Hoo-ah!

![The mod's page in the Mod Configuration Menu: "Recall companions" set to the Home key](../docs/companion_recall/images/mcm.jpg)

## What it does

- **One key brings your followers to you.** Your companion and Dogmeat are put on your spot, the one place sure to be on your side of every wall, and told to follow.
- **Waiting or not.** The key ends a "wait here". It is built to end a "stay" given in command mode too.
- **Only followers who are with you.** A companion who is dismissed, dead, or held by a quest that took them off your team is left where they are.
- **Companions from other mods** come too when their mod hires them through the game's own follower system, which puts them in the same slot as the game's own companions (`FollowersScript.SetCompanion`, called as its defaults have it).
- **Daniel,** from the Creation "Daniel - The Remnant", is kept by a follower system of his own. The key reaches him there.
- **Heather Casdin,** from the mod of that name, is called through her own transponder. See "Heather Casdin" below.
- **Neither is required.** Without the Creation or her mod, nothing is looked for.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Mod Configuration Menu](https://www.nexusmods.com/fallout4/mods/21497), for your game version.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\CompanionRecall.esp`.
3. Switch `CompanionRecall.esp` on. It is a light plugin: it takes no full plugin slot.
4. Start the game through F4SE. In MCM, open Companion Recall and set a key for "Recall companions". Report for duty.

## Good to know

- **Costs nothing between presses.** No timer and no event: the script runs when you press the key and at no other time.
- **The key works with no menu open.** Pressed with a menu open, the recall happens when the menu closes, where you stand then.
- **Quick presses make one recall.** A second press while a recall runs is dropped. A recall that never reached its end stops blocking the key after 30 seconds.
- **No deserting mid-playthrough.** It has a script and a quest, which a save keeps. Don't remove it: clear the key in MCM instead.
- **The plugin is light and must stay so.** Don't remove its light flag or merge it into another plugin: saves and the script find its quest by its ID. That's an order.

## Heather Casdin

Heather is hired by her own mod and called by its transponder item. The key does not move her itself: it uses a transponder you carry, so her mod's own script runs as on a use from the Pip-Boy, with everything that script does, and gives the item back.

- **You must carry a transponder.** With none in your inventory the key does nothing for her.
- **Only while she is hired and not assigned to a settlement.** Used from the Pip-Boy after an ordinary dismissal, her transponder hires Heather again; the key does not use it then, so a dismissed Heather stays dismissed.
- **Her mod's rules apply.** As her script is written, a use heals her in full and stops her combat, she lands a few steps from you and not on your spot, and in the Institute she may be refused with her mod's notice.
- **One use at a time.** After using the transponder the key does nothing more until it has seen the item leave your inventory and come back. Each wait has a limit: about 1 second for the first, about 5 for the second.
- **A favourites slot may clear.** With one transponder carried, your count passes through zero on each press. Whether a favourites slot survives that is not known.
- **Read from version 2.7 of her mod.** Another version may keep her records elsewhere; where one is missing, the key leaves her alone.

## For developers

How the mod works, how it is built and released, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE).
