# CloverMod Tests

This folder is intentionally separate from the plugin project. `CloverMod.csproj` excludes `Tests/**/*.cs` from the plugin build, and exposes internals only to the `CloverMod.Tests` assembly.

The tests use a small self-contained runner instead of a NuGet test framework so they can run against the local CloverPit installation without restoring extra packages.

## Requirements

- Windows
- .NET Framework 4.8 reference assemblies
- CloverPit installed at the default Steam path, or `CLOVERPIT_DIR` / `-p:GameDir="..."` set
- A Release build of `CloverMod.dll`

## Run

From the repository root:

Command line:

```powershell
dotnet run --project Tests\CloverMod.Tests.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\CloverPit"
```

Or run the wrapper script:

```powershell
.\Tests\run-tests.ps1
```

Or, if `CLOVERPIT_DIR` is set:

```powershell
dotnet run --project Tests\CloverMod.Tests.csproj -c Release
```

Exit code `0` means every test passed. The runner prints one PASS/FAIL line per test and a summary.

## What is covered

| Group | Tests |
| --- | --- |
| Patch discovery | All annotated Harmony targets resolve against the real `Assembly-CSharp.dll`; dynamic `TargetMethod`/`TargetMethods` resolve; required reflection fields and methods exist; `AbilityScript.CanBePicked` targets the zero-argument overload. |
| Luck | Postfix attaches to `ExtraLuck_GetTotal`; bonuses add correctly; duplicate application is idempotent; negative values clamp; reset and unpatch restore vanilla behavior. |
| Game actions | Validation boundaries for coins, multipliers, rates, 666 values, charm slots, stores, symbol chances, symbol values, patterns, run edits, memory cards, rounds, spins, speed, and the slot-luck bonus cap (`15`). Undo integration. |
| Undo manager | Empty undo, recording, replacement, clearing, and failed-undo behavior. |
| Configuration | Defaults, F2 → M migration, and removal of legacy settings. |
| Memory cards | Valid-card boundaries, config parsing, add/remove/clear, Fusion-DLC exclusion when unavailable, and disabled override outside a run. |
| UI helpers | Float/double parsing rejects `NaN` and infinity; integer/BigInteger parsing; symbol chance formatting; display-name helpers. |
| Twitch | Disable setting defaults on and toggles; patch targets exist in the audit. |
| Project consistency | Plugin/csproj/manifest/README versions agree; required project documents exist. |

## What is not covered

These require a running Unity game and are not covered by the console runner:

- OnGUI layout and rendering
- Actual reel animation and payout presentation
- Charm and memory-card effects that mutate live game state
- Quality-of-life patches and phase-speed transitions
- Auto-slot behavior
- Camera and animation safety limits
- Steam achievement calls

The runner deliberately does not apply every Harmony patch in a console process. Several patches target Unity engine-call methods that cannot be detoured outside the game runtime. Instead, the target audit proves that every annotated target and injected member resolves against the shipped game assembly, and the luck patch is applied for a real postfix test.

## Adding a test

1. Add a `Register(TestRunner runner)` method in a new test class.
2. Use `runner.Add("group.name", TestMethod)`.
3. Use `Assert` helpers from `TestHarness.cs`.
4. Register the class from `Program.Main`.
5. Keep game-state mutation inside `try/finally` so a failed test cannot leak state into later tests.
