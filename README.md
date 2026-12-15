# CloverMod

[Download CloverMod](https://github.com/Wambo420Rambo/Clover_Mod/releases/latest) · [Installation](#installation) · [Troubleshooting](#troubleshooting) · [Building from source](#building-from-source)

CloverMod is a cheat and quality-of-life menu for [CloverPit](https://store.steampowered.com/app/3314790/CloverPit/). Press **M** during a run to open it. The game pauses by default.

To skip the intro or speed up card packs, go to **Extras → Speed & QoL**. To find a charm you've picked up this run, open **Charms** and tick **Owned only**.

![The charm browser, symbol odds and run details in CloverMod](docs/images/clovermod.gif)

Screenshots with sample values · [Charms](docs/images/charms.png) · [Symbols](docs/images/symbols.png) · [Run](docs/images/run.png)

The overlay runs on [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework). On first launch the plugin reads the sprites and font from your copy of CloverPit.

## Installation

Download the **ZIP** from [Releases](https://github.com/Wambo420Rambo/Clover_Mod/releases/latest). It includes the overlay and bridge DLL. You'll also need [BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases) (Mono, `BepInEx_win_x64_5.4.x.zip`) and the [x64 .NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) for the overlay. You don't need CloverAPI.

1. Right-click **CloverPit** in Steam and choose **Manage → Browse local files**.
2. Extract BepInEx next to `CloverPit.exe`. Start the game once and quit at the main menu. If BepInEx 5 is already working, skip this step.
3. Extract the CloverMod ZIP into the same folder. Let Windows merge the `BepInEx` folders.
4. Start CloverPit in windowed or borderless mode. Press **M** or **Insert** to open the menu. **End** quits the overlay.

Upgrading from 2.x? Replace the old `CloverMod.dll` and keep `BepInEx/config/Clovermod.cfg`. Check that you only have one copy of the plugin.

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

## Features

**Back up your save before experimenting.** **Undo** reverses the last supported change to a number. Unlocks, achievements and discarded charms are permanent.

### Coins, charms and the shop

- **Currency, Multipliers and Rates & 666** let you add coins and clover tickets, change symbol and pattern multipliers, and set interest, the 666 chance and its cap, and the red-button multiplier. For large amounts, **Add power** takes an exponent. Entering `6` adds a million. Large payouts can take a long time to animate.
- **Charms** shows which charms are equipped, in a drawer or still locked, along with their modifiers and charges. Search by name to equip, unlock, modify, recharge or discard one. You can also recharge all charms, add slots, equip all corpse pieces or set free shop restocks. Keep the slot count below 50 to avoid breaking the game's charm screen.
- **Extras → General** has phone actions, extra rounds and spins, and achievement unlocks. Pick **Normal** or **Lucky**, or save your own preset here.

### Symbol odds and payouts

In **Symbols**, click **Load current chances** before editing. Lock any percentages you want to keep. For example, lock Cherry at 20% and click **Share remaining equally** to divide the other 80% among the unlocked symbols. You can also set a symbol to 0%. Check the total, then click **Apply symbol chances**.

The right column sets the coin value of each symbol. Use **Patterns** for pattern payouts.

### Run and luck

**Run** shows the seed, round, debt, deposit and Deadline level. You can copy the seed or edit the deposit and Deadline level. Changing the Deadline level moves you to a different debt step and leaves the round alone. Click **Set**, then **Confirm** within six seconds. Discarding a charm and unlocking achievements also ask for confirmation.

| Setting | Effect |
| --- | --- |
| Activation luck | How often a charm triggers. |
| Charm luck multiplier | How much temporary slot luck a charm gives you. |
| Store luck | How often the shop gives you a lucky reroll. |
| Slot luck bonus | Adds one matching cell per point on the next spin. At 15, all 15 cells match. |

The first three accept values from 0.5 to 100,000, with 1 as the normal value. The slot bonus ranges from 0 to 15 and resets between runs.

### Memory cards

CloverPit picks the **PRIMARY** card. It stays locked for that run. To stack another card with it, open **Memory Cards**, turn on **Enable extra memory cards** and click a card to switch it from **OFF** to **ON**. CloverMod remembers your picks, including Fusion DLC cards.

A card can say **ON** while the master switch is off. Check **active extras this run** at the top of the tab. Turning a card off stops its ongoing effect. You keep any starting coins, tickets or slots it already gave you.

Extra cards make the run non-verifiable. Some combinations can break a run, so add them one at a time. **Set all** changes the owned copies or win count for every card. You can also stop the game from spending owned copies.

## Speed and quality of life

**Extras → General → Auto mode** starts the next spin when the machine is idle. Each spin still costs the usual amount and triggers charms as usual.

Under **Extras → Speed & QoL** you can skip the intro, fill free drawers with missing corpse pieces once per run, skip the pack punch, flip cards automatically and shorten pack delays. You still make the Yes/No choices. All five are off by default. Twitch login polling is disabled by default. To use Twitch mode, clear **Disable Twitch integration**.

Game speed and animation speed have separate sliders. **Use automatic phase speeds** switches between these defaults when enabled.

| Phase | Speed |
| --- | ---: |
| Normal play | 1× |
| Gambling animations | 4× |
| Animations after the first jackpot | 10× |
| Cutscenes | 3× |
| Charm discard | 4× |

Some payout and charm animations temporarily cap at 4× to avoid black screens. CloverMod also limits camera movement during fast transitions. If your manual speeds keep changing, turn off automatic phase speeds.

## Configuration

Close CloverPit before editing `BepInEx/config/Clovermod.cfg`. The overlay uses **M** and **Insert**. You can rebind the built-in Unity menu under **Extras → General → Hotkeys**.

| Setting | Default | What it does |
| --- | --- | --- |
| `MenuKey` / `FallbackMenuKey` | `M` / `Insert` | Set the built-in menu keys. `None` disables the fallback. The old F2 default migrates to M. |
| `PauseWhileOpen` | On | Pause the run while the menu is open. |
| `UseLegacyMenu` | Off | Use the built-in menu even when the overlay is available. |
| `AutoStartOverlay` | On | Launch the overlay with CloverPit. |
| `OverlayPath` | Empty | Override the default path with the full path to `CloverMod.Menu.exe`. |
| `AutoSlotMode` | Off | Spin again when the machine is idle. |
| `UnlimitedMemoryCards` | Off | Keep owned copies when you use a card. |
| `MultipleMemoryCardsEnabled` | Off | Activate the selection stored in `AdditionalMemoryCards`. |
| `DisableTwitchIntegration` | On | Hide Twitch mode and stop login polling. |

## Troubleshooting

**M opens the old menu.** CloverMod falls back to Unity's built-in menu when the overlay can't connect. Check the folder layout above, the .NET 10 Desktop Runtime and `UseLegacyMenu`. Look for `CloverMod overlay` in `BepInEx/LogOutput.log`.

**Nothing opens.** Try **Insert**. Check the log for `Clover Mod v3.0.0 loaded` and make sure you installed BepInEx 5 Mono. If you play in exclusive fullscreen, switch to borderless mode or set `UseLegacyMenu = true`.

**The overlay is missing from a recording.** Check **Extras → General → Streaming → Hide from screen capture (OBS)**. It's on by default.

## Building from source

The plugin targets .NET Framework 4.8 and references your local CloverPit and BepInEx assemblies. The overlay is a separate .NET 10 project. For a custom Steam library, set `CLOVERPIT_DIR` or pass `-p:GameDir="D:\Games\CloverPit"` to the build commands.

```powershell
dotnet build CloverMod.sln -c Release
dotnet build Menu/CloverMod.Menu.csproj -c Release
```

The build writes `CloverMod.dll` and `Laniakea.Bridge.dll` to `bin/Release`. To install both projects, close CloverPit and run the menu build with `-p:Deploy=true`. The first deployment backs up the old plugin as `CloverMod.dll.v2.1.0.bak`.

For UI work, run `CloverMod.Menu.exe --preview --art "<folder>"` with the art folder from `BepInEx/cache/CloverMod/art`. This cycles through the tabs with demo values, so you can leave the game closed.

- [PitLayout.cs](Menu/Layout/PitLayout.cs) draws the overlay. [UI](UI/) contains the Unity fallback.
- [Bridge](Bridge/) passes settings and live values between the two processes. See the [Laniakea bridge guide](https://wambo420rambo.github.io/Laniakea_Framework/bridge/overview).
- [Core](Core/) handles run changes, [Patches](Patches/) contains the Harmony patches and [Configuration](Configuration/) defines the defaults.

### Tests

```powershell
dotnet run --project Tests/CloverMod.Tests.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\CloverPit"
```

The [test runner](Tests/README.md) loads the game assemblies locally and exits with code 0 when all tests pass.

## License

[MIT](LICENSE)
