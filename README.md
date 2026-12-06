# Cheat Box V2

A stripped-down, modernized cheat menu and live Satsuma tuning HUD for **My Summer Car** (MSCLoader 1.4.2 / .NET 3.5).

## Disclaimer

About 80% of the code in this mod was written with AI. This is my own version built from the ground up with help from the source code of BetterCheatBox by [ELS122](https://www.nexusmods.com/profile/ELS122). Full credit to ELS122 for the original mod and ideas.

## What it does

- **Cheat Menu (`Ctrl + C`)** in a Crimson Red & Black layout
- **Teleports**: Store, Repair shop, Drag strip, and **Loppe house** (works with the Loppe House mod or drops you at the Loppe mansion site)
- **Needs & Godmode**: Freeze needs, set full fatigue, or toggle **Godmode** (blocks death and freezes needs)
- **Money**: Quick-set `20000mk`, `500000mk`, or any custom amount
- **Police & System**: Toggle highway police / cops at home, save & exit to menu, pause/unpause, noclip/fly, and upscaled screenshots
- **World Tools**:
  - **Timescaler & Skips**: Clock speed presets, skip Uncle, skip post order, skip repair work, skip Kilju wait, weekday selector, weather randomizer, store restock, physics speed
  - **Keys**: Toggle ownership of vehicle & home keys
  - **Spawn objects**: Spawn firewood and game prefabs in front of you
- **Live Tuning Monitor (`F9`)**: Read-only Satsuma HUD with speed, gear, RPM, final drive ratio, estimated 4th-gear top speed, coolant temp, oil pressure, battery state, cam alignment, distributor timing, carburetor AFR, alternator belt tension, individual intake/exhaust valve readouts, suspension readouts, and switchable **Lindell Inspection** / **Race & NOS** target guides
- **Optional Main-Menu Update Checker**: Silently checks `version.txt` in the main menu and only pops up if a newer version exists online (updates are never forced)

## How it differs from the original BetterCheatBox (by ELS122)

- **Removed clutter**: Cut the entire "Teleport to me:" item list, removed all extra "Teleport me to:" destinations (kept only Store, Repair shop, and Drag strip), and removed Car debug and House floor.
- **Added Loppe house teleport**: Added a direct teleport for the Loppe House mod.
- **Added Godmode & bumped money**: Replaced `3000mk` with `20000mk` and added a Godmode toggle right inside the Needs section.
- **Added the F9 Tuning Monitor**: Built-in read-only Satsuma tuning window with color-coded targets for both Lindell Inspection and Race/NOS setups.
- **New look & code rewrite**: Switched to a Crimson Red & Black IMGUI theme, split the single `.cs` file into a proper multi-file C# project, updated lifecycle/settings calls to MSCLoader 1.4.2 (`ModSetup` / `SetupFunction`), fixed `float.Parse` input crashes, and cached scene/part lookups instead of scanning all objects repeatedly.

## Requirements

- My Summer Car
- MSCLoader 1.4.2
- Target runtime: .NET Framework 3.5

## Installation

Copy `CheatBoxV2.dll` into your `My Summer Car\Mods` folder.
