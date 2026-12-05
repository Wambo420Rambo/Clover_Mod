# CloverMod

CloverMod is an in-game utility, cheat, and quality-of-life menu for **CloverPit**. Version 2.0 rebuilds the original plugin around validated game actions, persistent settings, focused Harmony patches, and a recoverable menu hotkey.

> CloverMod can directly change active-run data and unlock achievements. Back up important saves before experimenting with extreme values.

## Quick start

1. Install **BepInEx 5.x (Mono)** for CloverPit and launch the game once.
2. Copy `CloverMod.dll` into `CloverPit/BepInEx/plugins/`.
3. Start CloverPit.
4. Press **M** to open CloverMod. **Insert** is the default recovery key.

The BepInEx log should contain `Clover Mod v2.1.0 loaded`. Keep only one copy of `CloverMod.dll` in the plugins folder.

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

All gameplay QoL switches are **off by default**. Twitch integration is **disabled by default**. Options can be changed under `Extras → Quality of life` or in `BepInEx/config/Clovermod.cfg`.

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

## Requirements

- CloverPit
- BepInEx 5.x for the Mono build of the game

**CloverAPI is not required.** CloverMod does not add custom charms or persistent game content.

## Installation

The default Steam installation is:

```text
C:\Program Files (x86)\Steam\steamapps\common\CloverPit
```

Install the DLL here:

```text
CloverPit\BepInEx\plugins\CloverMod.dll
```

After launching the game, configuration is stored here:

```text
CloverPit\BepInEx\config\Clovermod.cfg
```

Version 2.0 automatically removes obsolete Skip Reel, Skip Winning Animation, Turbo, and scientific-notation configuration entries left by older builds.

## Troubleshooting

- **Menu does not open:** try `Insert`, then verify `MenuKey` and `FallbackMenuKey` in the configuration file.
- **Plugin does not load:** check `BepInEx/LogOutput.log` for `Clover Mod v2.1.0 loaded` and confirm that BepInEx is the Mono build.
- **Duplicate behavior or patches:** remove older CloverMod DLLs and keep only `BepInEx/plugins/CloverMod.dll`.
- **Speed behaves unexpectedly:** disable automatic phase speed profiles before using the manual global and animation-speed sliders.

## Building from source

The project targets .NET Framework 4.8 and references assemblies from a local CloverPit installation. Proprietary game DLLs are not committed to this repository.

```powershell
dotnet restore CloverMod.sln
dotnet build CloverMod.sln -c Release
```

For a non-default installation path:

```powershell
dotnet build CloverMod.sln -c Release -p:GameDir="D:\Games\CloverPit"
```

Alternatively, set the `CLOVERPIT_DIR` environment variable. The compiled plugin is written to `bin/Release/CloverMod.dll`.

## Project structure

```text
Configuration/      Persistent BepInEx settings
Core/               Validated game actions and QoL state handling
Patches/            Focused Harmony patches and safety fixes
UI/                 Unity OnGUI/GUILayout menu and hotkey rebinding
Tests/              Standalone console test runner (separate from the plugin build)
Plugin.cs           Plugin lifecycle and update routing
```

The menu uses Unity's built-in `OnGUI`/`GUILayout` API from `UnityEngine.IMGUIModule.dll`. It does **not** use the unrelated third-party ImGui.NET package.

## Testing

The plugin project excludes `Tests/**/*.cs`; the test runner is built separately and resolves the local game assemblies at runtime.

```powershell
dotnet run --project Tests\CloverMod.Tests.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\CloverPit"
```

The runner exits with code `0` only when every test passes. See `Tests/README.md` for coverage and limitations.

## License

MIT. See [LICENSE](LICENSE).
