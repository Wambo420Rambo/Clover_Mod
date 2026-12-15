# CloverMod

**[Download the latest release](https://github.com/Wambo420Rambo/Clover_Mod/releases/latest)** · [Installation](#installation) · [Features](#features) · [Troubleshooting](#troubleshooting) · [Laniakea UI on GitHub](https://github.com/Wambo420Rambo/Laniakea_Framework)

Press **M** in [CloverPit](https://store.steampowered.com/app/3314790/CloverPit/) to inspect your run, find a charm or change the odds on the reels. The overlay keeps your coins, tickets and remaining spins in view as you switch tabs.

![CloverMod cycles through the charm browser, symbol chances and run details](docs/images/clovermod.gif)

*Preview with sample values. Select a page below for a full-size still image.*

| [Charms](docs/images/charms.png) | [Symbols](docs/images/symbols.png) | [Run](docs/images/run.png) |
| --- | --- | --- |
| See which charms are equipped or in a drawer. | Lock a symbol’s chance and split the rest among the others. | Check your debt, copy the seed or adjust luck. |

CloverMod uses [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework) to draw the [menu](Menu/Layout/PitLayout.cs) with CloverPit’s own sprites and font. The plugin reads them from your installation on first launch. If the overlay is unavailable, **M** opens the built-in menu.

> [!IMPORTANT]
> Back up your save before changing a run or unlocking achievements. Undo only covers certain numeric changes.

## Installation

### What you need

| | Download |
| --- | --- |
| **CloverPit** (Steam) | [store.steampowered.com](https://store.steampowered.com/app/3314790/CloverPit/) |
| **BepInEx 5** (Mono, `win_x64`) | [BepInEx releases](https://github.com/BepInEx/BepInEx/releases) → `BepInEx_win_x64_5.4.x.zip` |
| **.NET 10 Desktop Runtime** (x64), for the overlay | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0) → ".NET Desktop Runtime" |
| **CloverMod** | [Latest release](https://github.com/Wambo420Rambo/Clover_Mod/releases/latest) → `CloverMod-v3.0.0.zip` |

CloverAPI is **not** required.

### Step by step

1. **Open the game folder.** In Steam: right-click CloverPit → *Manage* → *Browse local files*. By default this is `C:\Program Files (x86)\Steam\steamapps\common\CloverPit`.
2. **Install BepInEx.** Extract the BepInEx zip into that folder, so `winhttp.dll` and the `BepInEx` folder sit next to `CloverPit.exe`.
3. **Start CloverPit once** and close it again at the main menu. BepInEx creates its `plugins` and `config` folders on that first start.
4. **Install CloverMod.** Extract `CloverMod-v3.0.0.zip` into the same game folder and allow Windows to merge the `BepInEx` folder. Afterwards it looks like this:

   ```text
   CloverPit/
   ├── CloverPit.exe
   └── BepInEx/
       ├── plugins/
       │   ├── CloverMod.dll
       │   └── Laniakea.Bridge.dll
       └── CloverMod.Menu/
           └── CloverMod.Menu.exe   (+ its DLLs)
   ```

5. **Switch CloverPit to borderless or windowed mode** in the game's video settings. An overlay cannot draw over exclusive fullscreen.
6. **Start CloverPit** and press **M**. The overlay starts with the game by itself and closes with it. **Insert** is the fallback key, **End** closes the overlay.

Check `BepInEx/LogOutput.log` for `Clover Mod v3.0.0 loaded` if nothing happens. Keep only one copy of `CloverMod.dll` in the plugins folder.

**Updating from 2.x:** delete the old `CloverMod.dll` from `BepInEx/plugins` and do step 4. Your settings in `BepInEx/config/Clovermod.cfg` are kept.

**Without the overlay:** if you skip `CloverMod.Menu` (or the .NET 10 runtime is missing), M opens the built-in IMGUI menu inside the game instead.

## Features

### Currency, rates, and multipliers

- Add exact coin and clover-ticket amounts.
- Add `10^n` BigInteger coin and multiplier values.
- Change pattern and symbol multipliers.
- Configure interest, 666 chance, its maximum, and the red-button multiplier.
- Add charm slots, free store restocks, rounds, and spins.

### Charms

- Search all charms by name.
- Filter to charms owned in the current run.
- See owned, equipped, drawer, unlock, and charge information.
- Unlock, equip, recharge, modify, or discard a selected charm.
- Recharge every charm and equip all corpse pieces.
- Set activation luck, charm luck, and store luck with descriptions in the menu.

### Symbols and patterns

- Edit symbol spawn weights as percentages.
- Lock individual weights while the remaining unlocked fields are redistributed to exactly `100%`.
- Use `0%` for a symbol without breaking automatic redistribution.
- Load and normalize the current in-game weights or equalize all unlocked fields.
- Edit symbol coin values and pattern values.

### Run tools

- Inspect the current seed, coins, debt, deposit, Deadline level, rounds, spins, interest, luck, and multipliers.
- Add a flat slot-luck bonus (`0`–`15`). Each point adds one matching reel cell; `15` fills the 3×5 board.
- Copy the current seed.
- Safely edit active-run values with validation.
- Apply Normal and Lucky presets or save a persistent Custom preset.
- Undo the latest supported reversible numeric change.
- Trigger phone actions and optionally unlock achievements.

### Slot and memory cards

- Optional **Auto mode** starts the next slot spin when the machine is idle.
- Select extra memory cards from the searchable **Memory Cards** tab. Click a card to select or deselect it; the selection is saved.
- Stack the normal card chosen by CloverPit with the standard and Fusion-DLC cards you selected.
- Set owned-copy and win counts for every memory card.
- Optionally prevent owned memory-card counts from decreasing.

Auto mode uses CloverPit's normal spin call. Costs, statistics, charms, results, and slot animations continue through normal game logic.

### Memory-card labels

| Label | Meaning |
| --- | --- |
| **PRIMARY** | The card CloverPit chose for this run. It is locked and cannot be toggled. |
| **ON** | Enabled as an extra card for future runs. |
| **OFF** | Not enabled as an extra card. |

Only non-primary cards can be toggled. The selection is saved between launches.

> Enabling every card can glitch or break a run because some card rules overlap. Enable only the cards you actually need.

Extra cards do not replace or consume the primary card. Turning a card off stops its ongoing effect. One-time bonuses already received in the current run (tickets, slots, starting coins) cannot be safely reversed and remain until the next run. Runs with extra cards are marked as non-verifiable.

## Quality-of-life options

All gameplay QoL switches are **off by default**. Twitch integration is **disabled by default**. Options can be changed under `Extras → Speed & QoL` or in `BepInEx/config/Clovermod.cfg`.

| Option | Default | Behavior |
| --- | ---: | --- |
| Auto-skip intro | Off | Skips the intro and opens the main game. |
| Auto-complete corpse | Off | Once per run, fills free drawers with missing skeleton pieces. |
| Skip memory-pack punch | Off | Removes the punch animation when opening a pack. |
| Auto-flip pack cards | Off | Flips face-down cards during memory-pack deals. |
| Fast memory-pack flow | Off | Shortens pack waits and continues non-dialogue prompts. Yes/No choices remain yours. |
| Phase speed profiles | Off | Applies the speeds below for normal play, gambling, post-jackpot animations, cutscenes, and charm discards. |
| Disable Twitch integration | On | Stops `id.twitch.tv` login polling and hides Twitch mode. |

Fast memory packs preserve the original deal coroutine and leave the Yes/No deal decision to the player.

The default phase-profile values are:

| Phase | Speed |
| --- | ---: |
| Normal game and animations | 1x |
| Gambling animations | 4x |
| Animations after the first recorded jackpot | 10x |
| Cutscenes | 3x |
| Charm-discard burst | 4x |

## Overlay menu

The overlay (`CloverMod.Menu.exe`) is a separate Windows program (.NET 10) that draws the CloverMod menu over the game window. It connects to the plugin through Laniakea.Bridge, shows the live coins, tickets and spins, and sends every change back to the plugin, which applies it with the same validation as the in-game menu.

- **M** (or the fallback key **Insert**) opens and closes the overlay; **End** closes the overlay program (panic key).
- While the overlay is connected, the built-in IMGUI menu stays closed. It opens with M or Insert as before whenever no overlay is connected, or always when `UseLegacyMenu` is on.
- The game pauses while the menu is open when `PauseWhileOpen` is on.
- The overlay uses no shipped graphics: on first start the plugin exports the needed sprites and the PerfectDOSVGA437 font from your CloverPit install into `BepInEx/cache/CloverMod/art`.
- CloverPit must run in **borderless or windowed mode**. In exclusive fullscreen the overlay warns once and stays hidden; set `UseLegacyMenu` to use the IMGUI menu there.

| Setting | Default | Description |
| --- | ---: | --- |
| `UseLegacyMenu` | Off | Always use the IMGUI menu, even when the overlay is connected. |
| `AutoStartOverlay` | On | Start `CloverMod.Menu.exe` together with the game. |
| `OverlayPath` | Empty | Full path to `CloverMod.Menu.exe`. Empty means `BepInEx\CloverMod.Menu\CloverMod.Menu.exe`. |

## Controls and configuration

| Setting | Default | Description |
| --- | ---: | --- |
| `MenuKey` | `M` | Opens and closes CloverMod. Existing F2 defaults migrate to M. |
| `FallbackMenuKey` | `Insert` | Recovery key if the primary binding is unavailable. Set to `None` to disable. |
| `PauseWhileOpen` | On | Pauses gameplay while the CloverMod menu is open. |
| `AutoSlotMode` | Off | Automatically starts the next slot spin. |
| `UnlimitedMemoryCards` | Off | Prevents owned memory-card counts from being spent. |
| `MultipleMemoryCardsEnabled` | Off | Enables the additional cards selected in the Memory Cards tab. |
| `AdditionalMemoryCards` | Empty | Internal comma-separated storage for the selected additional cards. |
| `DisableTwitchIntegration` | On | Stops CloverPit's Twitch OAuth polling and repeated `id.twitch.tv` requests. Disable this setting to use Twitch mode. |

Both menu keys can also be rebound inside CloverMod. If neither binding works, close the game and set either key in `BepInEx/config/Clovermod.cfg` to a valid `UnityEngine.KeyCode`, such as `F4`, `Home`, or `Insert`.

## Safety behavior

- Payout and charm animations temporarily use at most **4x animation speed** to avoid black screens. The selected target is restored after the animation.
- Camera movement is clamped to prevent high-speed transitions from overshooting outside the room.
- Global game speed and payout/transition animation speed are separate controls.
- Activation, charm, and store luck accept `0.5` to `100,000`. The slot-luck bonus accepts `0` to `15`. Values outside those ranges are rejected.
- Deadline and Deposit edits require two clicks within six seconds.
- Charm discard and achievement unlocking also require confirmation because their effects cannot be safely undone.
- Undo stores only the latest supported numeric change. Unlocks, achievements, charm discard, and other irreversible actions are not included.

Extreme values may still cause long base-game payout sequences, UI layout problems, or save data the original game was not designed to handle.

## Files and folders

| What | Where |
| --- | --- |
| Plugin | `CloverPit/BepInEx/plugins/CloverMod.dll` + `Laniakea.Bridge.dll` |
| Overlay | `CloverPit/BepInEx/CloverMod.Menu/CloverMod.Menu.exe` |
| Settings | `CloverPit/BepInEx/config/Clovermod.cfg` |
| Exported overlay art | `CloverPit/BepInEx/cache/CloverMod/art` |

## Troubleshooting

- **Menu does not open:** try `Insert`, then verify `MenuKey` and `FallbackMenuKey` in the configuration file.
- **Plugin does not load:** check `BepInEx/LogOutput.log` for `Clover Mod v3.0.0 loaded` and confirm that BepInEx is the Mono build.
- **Duplicate behavior or patches:** remove older CloverMod DLLs and keep only `BepInEx/plugins/CloverMod.dll`.
- **Overlay does not appear:** switch CloverPit to borderless or windowed mode, check that `BepInEx/CloverMod.Menu/CloverMod.Menu.exe` exists, and look for `CloverMod overlay` lines in `BepInEx/LogOutput.log`. Without a connected overlay, M and Insert open the built-in menu.
- **Speed behaves unexpectedly:** disable automatic phase speed profiles before using the manual global and animation-speed sliders.

## Building from source

The game plugin targets .NET Framework 4.8 and references assemblies from a local CloverPit installation. Proprietary game DLLs are not committed to this repository.

```powershell
dotnet restore CloverMod.sln
dotnet build CloverMod.sln -c Release
```

For a non-default installation path:

```powershell
dotnet build CloverMod.sln -c Release -p:GameDir="D:\Games\CloverPit"
```

Alternatively, set the `CLOVERPIT_DIR` environment variable. The compiled plugin is written to `bin/Release/CloverMod.dll`; copy `Laniakea.Bridge.dll` from the same folder next to it.

The overlay is a separate project that needs the .NET 10 SDK:

```powershell
dotnet build Menu/CloverMod.Menu.csproj -c Release
dotnet build Menu/CloverMod.Menu.csproj -c Release -p:Deploy=true
```

`-p:Deploy=true` installs everything: it builds the plugin, copies `CloverMod.dll` and `Laniakea.Bridge.dll` to `<CloverPit>\BepInEx\plugins` (the first time it keeps the old `CloverMod.dll` as `CloverMod.dll.v2.1.0.bak`) and the overlay to `<CloverPit>\BepInEx\CloverMod.Menu`. Close CloverPit first: a running game locks its plugin files. For working on the look without the game, `CloverMod.Menu.exe --preview --art <folder>` opens the menu with demo values and art from a folder exported earlier.

## Project structure

```text
Configuration/      Persistent BepInEx settings
Core/               Validated game actions and QoL state handling
Patches/            Focused Harmony patches and safety fixes
UI/                 Unity OnGUI/GUILayout menu (fallback) and hotkey rebinding
Bridge/             Laniakea.Bridge link: live values, settings, commands, art export
Menu/               CloverMod.Menu overlay (Laniakea UI 1.3, .NET 10)
Tests/              Standalone console test runner (separate from the plugin build)
Plugin.cs           Plugin lifecycle and update routing
```

The fallback menu uses Unity's built-in `OnGUI` and `GUILayout` APIs. The separate overlay uses [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework). See the [bridge guide](https://wambo420rambo.github.io/Laniakea_Framework/bridge/overview) for how the plugin and overlay exchange settings and live values.

## Testing

The plugin project excludes `Tests/**/*.cs`; the test runner is built separately and resolves the local game assemblies at runtime.

```powershell
dotnet run --project Tests\CloverMod.Tests.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\CloverPit"
```

The runner exits with code `0` only when every test passes. See `Tests/README.md` for coverage and limitations.

## License

MIT. See [LICENSE](LICENSE).
