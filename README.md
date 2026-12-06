# Cheat Box V2

A stripped-down, modernized cheat menu and live Satsuma tuning HUD for **My Summer Car** (MSCLoader 1.4.2 / .NET 3.5).

## Disclaimer

About 80% of the code in this mod was written with AI. This is my own version built from the ground up with help from the source code of BetterCheatBox by [ELS122](https://www.nexusmods.com/profile/ELS122). Full credit to ELS122 for the original mod and ideas.

## What it does

- **Cheat Menu (`K`)** in a Crimson Red & Black layout
- **Teleports**: Home (outside front door), Store, Repair shop, Drag strip, and **Loppe house**
- **Needs & Godmode**: Freeze needs, set full fatigue, or toggle **Godmode** (blocks death and freezes needs)
- **Money**: Quick-set `20000mk`, `500000mk`, or any custom amount
- **Police & System**: Toggle highway police / cops at home, save & exit to menu, noclip/fly (UI toggle + WASD), and upscaled screenshots
- **World Tools**:
  - **Timescaler & Skips**: Clock speed presets (`1 hour = 1 sec`, `Default`, `1 hour = 1 hour`), **Skip to time (Locked)** (`08:00`, `12:00`, `20:00` — fast skip while locking player position/needs to prevent CTDs), skip Uncle, skip post order, skip repair work, skip Kilju wait, weekday selector, weather randomizer, store restock, physics speed
  - **Keys (Mod-Friendly)**: Standalone `KeysManager` for vanilla keys, automatic mod key discovery (e.g. Loppe House), and public `RegisterGlobalFsmKey` / `RegisterCustomKey` APIs for external mods
- **Live Tuning Monitor (`F9`)**: Read-only Satsuma HUD scanning all engine/chassis FSMs for speed, gear, RPM, final drive ratio, estimated 4th-gear top speed, coolant temp, oil pressure, battery Voltage/`DEAD` status, cam alignment, distributor timing, carburetor AFR, alternator belt tension, individual intake/exhaust valve readouts, suspension readouts, switchable **Lindell Inspection** / **Race & NOS** distributor guides (with & without NOS + mod disclaimer), plus a dedicated **Rally Strut & Suspension Guide** window

## How it differs from the original BetterCheatBox (by ELS122)

- **Removed clutter**: Cut the entire "Teleport to me:" item list, removed all extra "Teleport me to:" destinations (kept Home, Store, Repair shop, Drag strip + Loppe house), and removed Spawn objects, Pause, Car debug, and House floor.
- **Added Loppe house teleport**: Added a direct teleport for the Loppe House mod.
- **Added Godmode & bumped money**: Replaced `3000mk` with `20000mk` and added a Godmode toggle right inside the Needs section.
- **Added the F9 Tuning Monitor & Strut Guide**: Built-in read-only Satsuma tuning window with color-coded targets for Lindell Inspection and Race/NOS setups, plus a dedicated Rally Strut click & feel guide.
- **New look & code rewrite**: Switched to a Crimson Red & Black IMGUI theme, split the single `.cs` file into a proper multi-file C# project, updated lifecycle/settings calls to MSCLoader 1.4.2 (`ModSetup` / `SetupFunction`), fixed `float.Parse` input crashes, and cached scene/part lookups instead of scanning all objects repeatedly.

## Requirements

- My Summer Car
- MSCLoader 1.4.2
- Target runtime: .NET Framework 3.5

## Installation

Copy `CheatBoxV2.dll` into your `My Summer Car\Mods` folder.

## For Mod Authors: Adding Custom Keys

Cheat Box V2 supports adding your own mod keys (such as custom houses or vehicles) to the **Keys** menu in three ways — without requiring a hard dependency on `CheatBoxV2.dll`:

### Option 1: Automatic (No Code Needed)
If your mod stores its key as a PlayMaker Global variable (`FsmInt` or `FsmBool`) prefixed with `PlayerKey` (e.g. `PlayerKeyLoppeHouse` or `PlayerKeyMyCar`), `KeysManager` detects and adds it automatically.

### Option 2: Soft Integration in `OnLoad` (Recommended)
Call Cheat Box V2 via MSCLoader + reflection inside your mod's `OnLoad()` so your mod still works if Cheat Box V2 is not installed:

```csharp
Mod cheatBox = ModLoader.GetMod("CheatBoxV2");
if (cheatBox != null)
{
    // 1) Custom C# bool / save property (getter + setter):
    cheatBox.GetType().GetMethod("RegisterCustomKey")?.Invoke(cheatBox, new object[]
    {
        "Loppe House key",
        (Func<bool>)(() => hasLoppeKey),
        (Action<bool>)(owned => hasLoppeKey = owned)
    });

    // 2) Or a PlayMaker Global FsmInt (0/1) or FsmBool (false/true):
    // cheatBox.GetType().GetMethod("RegisterGlobalFsmKey")?.Invoke(cheatBox, new object[] { "My key", "MyGlobalIntName" });
    // cheatBox.GetType().GetMethod("RegisterGlobalFsmBoolKey")?.Invoke(cheatBox, new object[] { "My key", "MyGlobalBoolName" });
}
```

Load order does not matter — registrations made before or after Cheat Box V2 loads are preserved.

### Option 3: Source Edit
If compiling your own fork, add entries inside `KeysManager.Initialize()` in `Features/KeysManager.cs`.

## Changelog (AI-Generated Notes)

> Note: The changelog below is written and maintained by the AI assistant as each update is made.

### V1.1.7
- Restored the `1 hour = 1 sec` timescale preset alongside a dedicated **Skip to time (Locked)** section featuring **08:00**, **12:00**, and **20:00** quick skips.

### V1.1.6
- Made `KeysManager` load-order independent (external mod keys survive `Initialize()`), added `RegisterGlobalFsmBoolKey` + Global `FsmBool` auto-discovery, and added a Mod Authors guide to `README.md`.

### V1.1.5
- Added missing telemetry fields (`BatteryMaxCharge`, `FrontTravel`, `FrontCamber`, `RearTravel`, `RearCamber`) to `LiveTuningReadout` in `Models/TuningModels.cs` to fix `CS1061` build errors.

### V1.1.4
- Fixed Satsuma telemetry detection in `VehicleTuningManager` (with `FsmHelper` & `ReflectionHelper`) so Distributor (`SparkAngle`), Alternator Belt (`AlternatorRotation`), Rocker Valves (`Cyl1In..Cyl4Ex`), Carburetor AFR, Axles/WheelCollider Suspension, Battery Volts/`DEAD`, and Final Drive Ratio detect properly.

### V1.1.3
- Restored the single `Home` teleport button spawning just outside the front door of the house (like the original BetterCheatBox `Home` button, without adding a duplicate entry).

### V1.1.2
- Removed the extra `Home` teleport button from `Teleport me to:` (keeping Store, Repair shop, Drag strip, and Loppe house).

### V1.1.1
- Remapped open menu keybind to `K`; removed Pause feature/keybind, Noclip keybind (kept UI toggle), and Spawn objects completely.
- Added safe **Home** teleport (lawn spot clear of the Satsuma).
- Replaced `1 hour = 1 sec` with **Skip to 12:00** (fast time-skip while locking player position/needs to prevent CTDs).
- Split **Keys** into `Features/KeysManager.cs` with auto-discovery and public mod support APIs (`RegisterGlobalFsmKey`, `RegisterCustomKey`).
- Fixed Satsuma telemetry scanning (`VehicleTuningManager`) so Battery, AFR, Distributor timing, and Valves detect properly across nested FSMs; simplified Battery readout to Volts or `DEAD`.
- Refined Race/NOS distributor targets (N/A vs NOS + mod disclaimer) and added `StrutGuideWindow` with concrete click presets and handling diagnostics.

### V1.0.10
- Fixed remaining `CS1061` / `CS0246` compiler errors in `MainCheatWindow.cs` (`System.Reflection` import and `FormatKeybind` call).

### V1.0.9
- Added this changelog section to `README.md`.

### V1.0.8
- Fixed a main-menu startup crash (`TypeInitializationException`) in `SilentUpdateChecker` caused by `RegexOptions.Compiled` in Unity 5's Mono runtime.

### V1.0.7
- Fixed MSCLoader 1.4.2 keybind compatibility in `MainCheatWindow` by reading `SettingsKeybind` via its getter methods instead of `.Modifier` / `.Key`.

### V1.0.6
- Converted `CheatBoxV2.csproj` to SDK-style (`net35`) with `Microsoft.NETFramework.ReferenceAssemblies` so `dotnet build` works cleanly and copies the DLL straight to `Mods\`.

### V1.0.5
- Fixed `CA2022` inexact stream read warning when loading embedded icon bytes in `CheatBoxV2Mod`.

### V1.0.4
- Removed `Properties/AssemblyInfo.cs` so `CheatBoxV2Mod.cs` is the single place holding the mod version.

### V1.0.3
- Pointed the silent main-menu update checker directly to the `arnboe2020/Cheat-Box-V2` GitHub repo.

### V1.0.2
- Removed `version.txt` and moved `CheatBoxV2Mod.cs` next to `CheatBoxV2.csproj` so the update checker reads `Version` straight from the main `.cs` file.

### V1.0.1
- Added the optional, silent main-menu update checker plus `README.md` and `README_DEV.md`.

### V1.0.0
- Initial release of Cheat Box V2: Crimson Red & Black UI, trimmed teleports + Loppe house, `20000mk`, Godmode, F9 Live Tuning Monitor, and MSCLoader 1.4.2 rewrite.

