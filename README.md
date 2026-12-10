# Lookup Anything (GameHub Edition)

Instant live in-game encyclopedia overlay for **Stardew Valley 1.6.15**, built natively on the **GameHub Mod Runtime (`GameHub.ModRuntime`)** with zero SMAPI dependencies.

Inspired by [Pathoschild's Lookup Anything](https://github.com/Pathoschild/StardewMods) (MIT).

## Controls

- **Keyboard**: Hover over anything in the world or in a menu and press `F1` (configurable via `config.json`) to open a scrollable Stardew-styled info card. Scroll with Mouse Wheel, `Up`/`Down`, `W`/`S`, or `PageUp`/`PageDown`. Close with `F1`, `ESC`, clicking outside, or the close button.
- **Gamepad**: Hold `LeftShoulder (LB)` + press `X` (`ControllerX`) to inspect; scroll with `DPad Up`/`Down`; close with `B`.
- **Console**: `lookup_npc <name>` opens a villager's card directly.

## Supported Subjects

- **NPCs**: Name, relationship role, birthday (highlighting today), friendship hearts & points to next heart, daily talk/gift status, live location & schedule hint, and Loved/Liked/Hated gifts parsed from `Game1.NPCGiftTastes`. Works in-world and on the Social menu tab.
- **Crops (`HoeDirt` & Garden Pots)**: Crop name, growth phase & exact days remaining to harvest, regrowth period, growing seasons, watered status, fertilizer, and base sell value.
- **World Objects & Machines**: Name, category, description, sell price, edibility, held item & quality, and remaining processing minutes (or ready-to-collect status).
- **Farm Animals**: Name, type, friendship hearts, happiness, age/maturity, petted/fed today status, mood, ready/possible produce, and sell value.
- **Monsters**: Name, HP / max HP, contact damage, combat XP, and potential item drops.
- **Wild & Fruit Trees**: Growth stage, days until maturity, fruit count, tapped/fertilized/moss flags.
- **Hovered Inventory / Menu Items**: Supports Inventory, Chests (`ItemGrabMenu`), Shops (`ShopMenu`), Crafting/Cooking, and HUD Toolbar — displaying name, category, quality, unit & stack sell value, edibility, description, and villagers who love the item.

## Building

```powershell
dotnet build src/LookupAnything.csproj -c Release -m
```

Output assembly: `LookupAnything.ghmod.dll` (`net6.0`, implementing `GameHub.ModRuntime.IGameHubMod`).

## License

MIT License — see [LICENSE](LICENSE). Credits Pathoschild and GameHub Mod Adaptation Contributors.
