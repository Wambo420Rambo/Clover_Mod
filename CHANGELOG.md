# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [3.0.0] - 2026-12-13

### Added

- Added the CloverMod overlay (`CloverMod.Menu.exe`), a separate menu built on Laniakea UI 1.3. It shows the same nine tabs as the in-game menu (Extras is split into "General" and "Speed & QoL"), a status bar with coins, tickets, spins, the last result and UNDO, and it is drawn only with art and the PerfectDOSVGA437 font exported from your own CloverPit install at startup. No game assets ship with CloverMod.
- The plugin talks to the overlay through Laniakea.Bridge 1.3: live values, settings, and commands. Every change still goes through the same validated game actions as before, including the two-click confirmations.
- Added `Menu.UseLegacyMenu`, `Menu.AutoStartOverlay`, and `Menu.OverlayPath` settings.
- The plugin starts the overlay with the game when it is installed in `BepInEx/CloverMod.Menu/`.

### Changed

- The built-in IMGUI menu stays as the fallback: M and Insert open it whenever no overlay is connected, or always with `Menu.UseLegacyMenu`.
- The overlay sits on top of the game window, so CloverPit must run in **borderless or windowed mode**. In exclusive fullscreen the overlay cannot be shown; turn on `Menu.UseLegacyMenu` there.

## [2.1.0]

### Added

- Added a slot-luck bonus to the Run tab. It is applied as a session-only postfix to CloverPit's reel-luck calculation, affects the next spin, and never writes to save data.
- Capped the slot-luck bonus at `15`, matching the game's 15 reel positions; larger values are rejected.
- Added `DisableTwitchIntegration` (on by default) to stop CloverPit's repeated Twitch OAuth device-code polling and hide Twitch mode.
- Added a standalone test runner under `Tests/` with coverage for configuration, game-action validation, Undo, memory cards, UI helpers, and Harmony targets.

### Changed

- Replaced all-or-nothing Harmony patching with a per-class pass that logs and isolates individual failures.
- Rewrote the in-menu help text and README descriptions for clarity, including the PRIMARY/ON/OFF memory-card legend.
- Reduced repeated per-frame menu work by caching status, run details, charm slots, charm names, and memory-card display text.
- Custom presets now validate all fields before changing game speed, transition speed, Auto mode, or symbol chances.
- Memory-card selection now filters out Fusion-DLC cards when the DLC is unavailable.

### Fixed

- Fixed an ambiguous `AbilityScript.CanBePicked` Harmony target that aborted the entire patch pass and prevented later patches, including the Luck modifier, from loading.
- Hardened custom-preset parsing against `NaN` and `Infinity`, preventing invalid values from reaching `Time.timeScale`.
- Prevented the run-details readout from consuming CatToy lucky spins while merely displaying luck.
- Fixed extra-spins Undo restoring the wrong value; it now restores the `extraSpins` state that the action actually changed.
- Rejected symbol coin values below the game's half-base clamp instead of reporting success for a silently clamped value.
- Prevented phone transformation from mutating phone state before confirming that the phone UI exists.
- Cleared pending discard, achievement, and run-edit confirmations when the menu closes or reopens.
- Refreshed the transition-speed slider after Undo so it reflects the restored game value.
- Prevented rounded symbol-chance remainders from displaying a negative percentage.

## [2.0.0]

### Added

- Added configurable CloverLife-inspired QoL options for intro skipping, corpse completion, faster memory packs, automatic card flipping, and phase-dependent speeds.
- Added a searchable charm browser with owned/equipped/drawer/unlocked status, charges, equip, recharge, modifier selection, and confirmed discard.
- Added charm-slot add/set actions, corpse-piece equipping, free restocks, and dynamic charm/memory-card support.
- Added symbol-chance locks, automatic normalization to 100%, zero-value support, and a symbol coin-value editor.
- Added current-run information, seed copy, clearly described activation/charm/store luck editors, and confirmed Deadline-level/Deposit edits.
- Added Normal, Lucky, and persistent Custom presets with a larger in-menu explanation box.
- Added one-level Undo for the latest supported reversible numeric change.
- Added optional unlimited memory cards, phone actions, rounds/spins, pattern values, achievement confirmation, and strict input validation.
- Added a dedicated searchable Memory Cards tab and support for stacking standard and Fusion-DLC card effects with the primary card.

### Changed

- Rebuilt the original plugin into configuration, core-action, UI, and focused Harmony-patch layers.
- Changed the default menu hotkey from F2 to M, added Insert as a recovery key, and added in-game rebinding.

### Fixed

- Fixed camera-transition overshoot and capped payout/charm animations at a temporary safe `4x` to prevent black screens.
- Fixed custom ticket values, one-unit additions, speed sliders, and the `5x` animation-speed option.

### Removed

- Removed the experimental Skip Winning Animation and Turbo controls; Auto is the only slot mode and defaults to off.
- Removed the large-number/scientific-notation feature and other unused legacy files.
