![PoV Great Forge](https://cdn.hexium.gg/upload/3521/images/e9606bda61b04c737fdb3e45.png)

# PoV Great Forge

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

A buildable **Great Forge**: one compact building that crafts the recipes of thirteen equipment stations in the normal crafting window (more can be added in the config). Made for Path of Valheiman, but it also runs without it.

## Features

- A filter bar above the crafting window with one button per station (and "All"). Locked stations are dimmed with a lock and their tier. The bar remembers your last choice.
- Seven upgrade tiers, one per biome (Meadows to Ashlands), paid with materials of that biome. At tier X the forge can do what the real stations and their upgrades could do with materials up to biome X. Higher recipes show as locked.
- Default stations: Workbench, Forge, Black Forge, Galdr Table, Artisan Table, and the stations of Therzie's Armory/Warfare and Dreanegade's mods (Hunter Table, Munitions Bench, Warrior Forge, Magic Weaver, Artisan Workshop, Naval Workbench) when those mods are installed.
- **Other mods' stations:** add their prefab names to `[Stations] Included`. Tiers and recipe levels are computed at runtime from the station, its extensions and the biome of the ingredients; overrides exist for stations and materials the table gets wrong. Mods with their own crafting window (not Valheim's recipes and stations) are not covered.
- Recipes themselves are not changed (station, level and ingredients stay). Cooking, brewing, the Stonecutter and PoV's Rune Carver are not included.
- Paid upgrade materials come back when you deconstruct the forge.
- Own model. Works with SeneaL UI's crafting window or Valheim's.

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Great_Forge/`.

**Install on the server and on every player.** Jötunn checks this when you connect. Gameplay settings are admin-only and synced from the server.

## Configuration

`BepInEx/config/senfdeckel.greatforge.cfg` (the descriptions in the file are in German for now):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Stations | Included | station list | Prefab names of the stations whose recipes it offers; order = filter bar |
| Stations | Tier overrides | empty | Tier (1-7) per station level, e.g. `HunterTable_DO=4;4,5,5` |
| Materials | Biome overrides | empty | Biome (1-7) for materials the built-in table does not know |
| Tiers | `Tier 1 (Meadows)` to `Tier 7 (Ashlands)` | per tier | Build cost (tier 1) and upgrade costs as `Prefab:Amount` lists |
| Piece | Build station | piece_workbench | Station needed in range to build it |
| Piece | Require roof | false | Whether it needs a roof like the workbench |
| Model | Normal maps | true | Detail normal maps on the model (visual only) |

## Compatibility

- Requires Jötunn. Path of Valheiman 7 (7.0.2, 7.2.1, 7.3.0 or 7.5.1) and SeneaL UI are optional. PoV 6 is no longer supported.
- In use on our server and in our players' setup with Path of Valheiman 7.5.1 since 2026-12-09 (our Version 3.0.0). Before that, a free test under 7.5.1 with one player (about 17 minutes) loaded 77 plugins on the server and 101 on the client, none failed, and the logs had no error lines from this mod. Read from the IL, the PoV code it uses is the same from 7.3.0 to 7.5.1.
- Tested in game with 1.0.2; 1.0.3 only doubles the upgrade costs (old configs are migrated).
- In use on our server with the stations of the default list; other station mods are not tested yet.
- **Do not remove the mod while Great Forges are built.** They become invisible.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Great_Forge

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
