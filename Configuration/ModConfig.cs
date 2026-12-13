using BepInEx.Configuration;
using UnityEngine;

namespace CloverMod.Configuration
{
    internal sealed class ModConfig
    {
        public ModConfig(ConfigFile config)
        {
            MenuKey = config.Bind(
                "Hotkeys",
                "MenuKey",
                KeyCode.M,
                "Key that opens and closes CloverMod.");
            
            if (MenuKey.Value == KeyCode.F2)
            {
                MenuKey.Value = KeyCode.M;
            }

            FallbackMenuKey = config.Bind(
                "Hotkeys",
                "FallbackMenuKey",
                KeyCode.Insert,
                "Backup key if the main menu key does not work. Set to None to disable.");

            AutoSlotMode = config.Bind(
                "Slot Machine",
                "AutoSlotMode",
                false,
                "Automatically start the next spin when the slot machine is idle.");

            AutoSkipIntro = config.Bind(
                "Quality of Life",
                "AutoSkipIntro",
                false,
                "Skip the intro scene and go straight to the main game.");

            AutoCompleteCorpse = config.Bind(
                "Quality of Life",
                "AutoCompleteCorpse",
                false,
                "Once per run, place missing skeleton pieces into free drawers.");

            SkipMemoryPackPunch = config.Bind(
                "Quality of Life",
                "SkipMemoryPackPunch",
                false,
                "Skip the punch animation when opening a memory-card pack.");

            AutoFlipMemoryPackCards = config.Bind(
                "Quality of Life",
                "AutoFlipMemoryPackCards",
                false,
                "Automatically flip face-down cards during memory-card deals.");

            FastMemoryPackFlow = config.Bind(
                "Quality of Life",
                "FastMemoryPackFlow",
                false,
                "Speed up memory-card pack waits and continue non-dialogue prompts automatically. Yes/No choices are still yours.");

            DisableTwitchIntegration = config.Bind(
                "Quality of Life",
                "DisableTwitchIntegration",
                true,
                "Stop CloverPit's Twitch login polling and hide Twitch mode. Turn this off to use Twitch features.");

            UsePhaseSpeedProfiles = config.Bind(
                "Quality of Life",
                "UsePhaseSpeedProfiles",
                false,
                "Automatically use the phase speed settings below.");

            NormalPhaseSpeed = BindSpeed(config, "NormalPhaseSpeed", 1,
                "Game speed during normal play.", 1, 4);
            GamblingAnimationSpeed = BindSpeed(config, "GamblingAnimationSpeed", 4,
                "Animation speed during gambling.", 1, 20);
            JackpotAnimationSpeed = BindSpeed(config, "JackpotAnimationSpeed", 10,
                "Animation speed after the first jackpot.", 1, 20);
            CutsceneGameSpeed = BindSpeed(config, "CutsceneGameSpeed", 3,
                "Game speed during cutscenes.", 1, 4);
            CharmDiscardSpeed = BindSpeed(config, "CharmDiscardSpeed", 4,
                "Temporary game and animation speed after discarding a charm.", 1, 4);

            PauseWhileOpen = config.Bind(
                "Menu",
                "PauseWhileOpen",
                true,
                "Pause the game while the CloverMod menu is open.");

            UseLegacyMenu = config.Bind(
                "Menu",
                "UseLegacyMenu",
                false,
                "Always use the built-in IMGUI menu, even while the CloverMod overlay (Laniakea) is connected. Off: the IMGUI menu only opens when no overlay is connected.");

            AutoStartOverlay = config.Bind(
                "Menu",
                "AutoStartOverlay",
                true,
                "Start the CloverMod overlay (CloverMod.Menu.exe) together with the game.");

            OverlayPath = config.Bind(
                "Menu",
                "OverlayPath",
                string.Empty,
                "Full path to CloverMod.Menu.exe. Empty: BepInEx\\CloverMod.Menu\\CloverMod.Menu.exe.");

            UnlimitedMemoryCards = config.Bind(
                "Cheats",
                "UnlimitedMemoryCards",
                false,
                "Prevent memory-card owned counts from decreasing.");

            MultipleMemoryCardsEnabled = config.Bind(
                "Cheats",
                "MultipleMemoryCardsEnabled",
                false,
                "Allow the extra memory cards selected on the Memory Cards tab.");

            AdditionalMemoryCards = config.Bind(
                "Cheats",
                "AdditionalMemoryCards",
                string.Empty,
                "Internal list of selected extra memory cards.");

            CustomPreset = config.Bind(
                "Presets",
                "CustomPreset",
                string.Empty,
                "Internal saved custom preset.");

            RemoveLegacyEntries(config);
        }

        public ConfigEntry<KeyCode> MenuKey { get; }

        public ConfigEntry<KeyCode> FallbackMenuKey { get; }

        public ConfigEntry<bool> AutoSlotMode { get; }

        public ConfigEntry<bool> AutoSkipIntro { get; }

        public ConfigEntry<bool> AutoCompleteCorpse { get; }

        public ConfigEntry<bool> SkipMemoryPackPunch { get; }

        public ConfigEntry<bool> AutoFlipMemoryPackCards { get; }

        public ConfigEntry<bool> FastMemoryPackFlow { get; }

        public ConfigEntry<bool> DisableTwitchIntegration { get; }

        public ConfigEntry<bool> UsePhaseSpeedProfiles { get; }

        public ConfigEntry<int> NormalPhaseSpeed { get; }

        public ConfigEntry<int> GamblingAnimationSpeed { get; }

        public ConfigEntry<int> JackpotAnimationSpeed { get; }

        public ConfigEntry<int> CutsceneGameSpeed { get; }

        public ConfigEntry<int> CharmDiscardSpeed { get; }

        public ConfigEntry<bool> PauseWhileOpen { get; }

        public ConfigEntry<bool> UseLegacyMenu { get; }

        public ConfigEntry<bool> AutoStartOverlay { get; }

        public ConfigEntry<string> OverlayPath { get; }

        public ConfigEntry<bool> UnlimitedMemoryCards { get; }

        public ConfigEntry<bool> MultipleMemoryCardsEnabled { get; }

        public ConfigEntry<string> AdditionalMemoryCards { get; }

        public ConfigEntry<string> CustomPreset { get; }

        private static ConfigEntry<int> BindSpeed(
            ConfigFile config,
            string key,
            int defaultValue,
            string description,
            int minimum,
            int maximum)
        {
            return config.Bind(
                "Quality of Life",
                key,
                defaultValue,
                new ConfigDescription(description, new AcceptableValueRange<int>(minimum, maximum)));
        }

        private static void RemoveLegacyEntries(ConfigFile config)
        {
            bool saveOnConfigSet = config.SaveOnConfigSet;
            config.SaveOnConfigSet = false;

            RemoveLegacyEntry(config, "Slot Machine", "SkipWinningAnimations", false);
            RemoveLegacyEntry(config, "Slot Machine", "TurboSlotMode", false);
            RemoveLegacyEntry(config, "Slot Machine", "TurboSpinLimit", 0);
            RemoveLegacyEntry(config, "Slot Machine", "TurboDelaySeconds", 0f);
            RemoveLegacyEntry(config, "Slot Machine", "TurboStopOnWin", false);
            RemoveLegacyEntry(config, "Slot Machine", "TurboStopOnSpecial", false);
            RemoveLegacyEntry(config, "Hotkeys", "SkipReelKey", KeyCode.Space);
            RemoveLegacyEntry(config, "Display", "ScientificNotation", false);
            RemoveLegacyEntry(config, "Display", "ScientificNotationDigits", 400);

            config.SaveOnConfigSet = saveOnConfigSet;
            config.Save();
        }

        private static void RemoveLegacyEntry<T>(
            ConfigFile config,
            string section,
            string key,
            T defaultValue)
        {
            ConfigEntry<T> legacyEntry = config.Bind(section, key, defaultValue);
            config.Remove(legacyEntry.Definition);
        }
    }
}
