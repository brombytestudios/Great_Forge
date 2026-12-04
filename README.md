# Great Forge

BepInEx and Jötunn mod for Valheim: one compact building where you craft the recipes of twelve equipment stations in the usual crafting window.

## Features

- A filter bar above the crafting window with one button per station (and "All"); locked stations are dimmed with a lock and their tier. The bar remembers your last choice per player.
- Upgrade in seven tiers, one per biome (Meadows to Ashlands), paid with materials of that biome. At tier X the forge can do what the real stations and their upgrades could do with material up to biome X. Higher recipes show as locked.
- Default stations: Workbench, Forge, Black Forge, Galdr Table, Artisan Table and further stations added by other mods. Cooking, brewing, Stonecutter and PoV's Rune Carver are not included; the Essence Cauldron and Doctor Desk can be added in the config.
- Recipes themselves are not changed (station, level and ingredients stay).
- Upgrade costs are kept per building; when you deconstruct it, the upgrade materials come back too.
- Own model; works with SeneaL UI's crafting window or Valheim's.

## Requirements

- Valheim with BepInEx and Jötunn.
- Path of Valheiman and SeneaL UI are optional (soft dependencies).

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime. SeneaL UI and the station mods are separate mods and are not affiliated with this plugin.

## Installation

Put the DLL (with its asset files) into `BepInEx/plugins/Great_Forge/`.

Install on the server and on every player; Jötunn checks this when you connect.

## Configuration

`BepInEx/config/senfdeckel.greatforge.cfg`. Gameplay values are admin-only and synced from the server (descriptions in the file are in German):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Stations | Included | (station list) | Prefab names of the stations whose recipes it offers; order = filter bar |
| Stations | Tier overrides | (empty) | Tier (1-7) per station level instead of the computed one |
| Materials | Biome overrides | (empty) | Biome (1-7) for materials the built-in table does not know |
| Tiers | Tier 1 to 7 | per tier | Build cost (tier 1) and upgrade costs, as `Prefab:Amount` lists |
| Piece | Build station | piece_workbench | Station needed in range to build it |
| Piece | Require roof | false | Whether it needs a roof like the workbench |
| Model | Normal maps | true | Own normal maps on the model (visual only, per player) |

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-GreatForge.ps1`. The script expects a local Valheim dedicated server with BepInEx and PoV next to the Tools folder; adjust the paths to build elsewhere. Tests are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.
