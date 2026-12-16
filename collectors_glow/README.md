# Collectors Glow

**For Fallout 4 version 1.11.240 (Anniversary Edition). Not tested on OG (1.10.163) or next-gen (1.10.984).**

Eyes front, soldier! A bobblehead is the size of a coffee mug. A perk magazine is thinner than your excuses. Both sit on cluttered shelves in dark rooms, and you have been marching right past them. That is government-issue morale you are leaving behind, and Uncle Sam does not leave morale behind.

This mod lights them up and puts a marker on each when you come near. One key makes the dead bodies around you glow for a few seconds, so the commie who dropped behind the counter gets found too. Scanning... done! Hoo-ah!

![A bobblehead glowing gold in a dark room, with its marker above it](../docs/collectors_glow/images/bobblehead.jpg)

![Before and after pressing the "Show bodies" key: the dead bodies glow red](../docs/collectors_glow/images/bodies-before-after.jpg)

## What it does

- **Bobbleheads and perk magazines glow** when you are near, in a colour you pick.
- **A quest marker on each,** on the compass, on screen and on the map. It goes when you pick the item up or walk away.
- **In the Pip-Boy's Miscellaneous list** they report as "Bobblehead nearby" and "Magazine nearby". Track or untrack each one separately there.
- **A key for bodies.** Press it and dead bodies and ash or goo piles near you glow for a set time, then stand down by themselves.
- **Everything is a setting** in the Mod Configuration Menu (MCM). Your call, soldier:

| Section | Settings |
| --- | --- |
| Bobbleheads | highlight on/off, marker on/off, distance (default 25 m), colour (default Gold) |
| Magazines | highlight on/off, marker on/off, distance (default 25 m), colour (default Cyan) |
| Bodies | the key (none until you set one), distance (default 30 m), colour (default Red), how long the glow lasts (default 15 s), skip empty bodies (default on) |

- **Nine colours:** Gold, Orange, Red, Pink, Purple, Blue, Cyan, Green, White.
- **Recruits from other mods** are found by the game's own tags: a bobblehead needs `FeaturedItem` and `BobbleheadKeyword`, a magazine needs `PerkMagKeyword`.
- **Displayed copies are left alone.** A bobblehead on a bobblehead stand or a magazine on a magazine rack gets no glow and no marker. Already on parade.

## Requirements

- **Fallout 4 version 1.11.240 (Steam).** Built for this version and tested only on it. Other versions, "OG" (1.10.163) and "next-gen" (1.10.984) among them, are not tested and may not work.
- [F4SE](https://f4se.silverlock.org/), for your game version.
- [Mod Configuration Menu](https://www.nexusmods.com/fallout4/mods/21497), for your game version.

## Install

1. Download the zip from [Releases](https://github.com/malvinly/fallout4/releases).
2. Install it with a mod manager, or drag what is inside the zip into `<game>\Data\` (the game's install folder), so you end up with `<game>\Data\CollectorsGlow.esp`.
3. Switch `CollectorsGlow.esp` on. It is a light plugin: it takes no full plugin slot.
4. Start the game through F4SE. In MCM, open Collectors Glow and set a key for "Show bodies". Report for duty.

## Good to know

- **Cheap to run:** one small search per kind every 3 seconds, and none for a kind you switched off. Bodies are looked for only when you press the key. No wasted motion.
- **Orders take effect fast.** A change in MCM shows within 3 seconds.
- **Press the key with no menu open.**
- **Bodies in the loaded area only:** the cells around you. At most 40 bodies per press; the game is asked for the closest.
- **Ash and goo piles always glow,** looted or not. The "skip empty bodies" switch only covers bodies.
- **An item at the edge of the distance** is taken at the distance you set and let go at one and a half times that. No flickering in the ranks.
- **No deserting mid-playthrough.** It has a script and quests, which a save keeps. Don't remove it: switch both highlights and both markers off in MCM instead.
- **The plugin is light and must stay so.** Don't remove its light flag or merge it into another plugin: saves and the MCM page find its records by their IDs. That's an order.

## For developers

How the mod works, how it is built and released, and the files it installs: [development.md](development.md).

## License

Copyright (C) 2026 Malvin Ly. [GPL-3.0-or-later](../LICENSE).
