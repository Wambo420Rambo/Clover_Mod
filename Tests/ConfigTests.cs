using System;
using System.IO;
using BepInEx.Configuration;
using CloverMod.Configuration;
using UnityEngine;

namespace CloverMod.Tests
{
    internal static class ConfigTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("5.1 default configuration values", Defaults);
            runner.Add("5.2 F2 menu key migrates to M", MenuKeyMigration);
            runner.Add("5.3 legacy entries are removed", LegacyEntriesRemoved);
        }

        private static string CreateTempDirectory()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "CloverMod.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void Defaults()
        {
            var directory = CreateTempDirectory();
            try
            {
                var file = new ConfigFile(Path.Combine(directory, "defaults.cfg"), true);
                var config = new ModConfig(file);

                Assert.Equal(KeyCode.M, config.MenuKey.Value);
                Assert.Equal(KeyCode.Insert, config.FallbackMenuKey.Value);
                Assert.False(config.AutoSlotMode.Value);
                Assert.False(config.AutoSkipIntro.Value);
                Assert.False(config.AutoCompleteCorpse.Value);
                Assert.False(config.SkipMemoryPackPunch.Value);
                Assert.False(config.AutoFlipMemoryPackCards.Value);
                Assert.False(config.FastMemoryPackFlow.Value);
                Assert.True(config.DisableTwitchIntegration.Value);
                Assert.False(config.UsePhaseSpeedProfiles.Value);
                Assert.Equal(1, config.NormalPhaseSpeed.Value);
                Assert.Equal(4, config.GamblingAnimationSpeed.Value);
                Assert.Equal(10, config.JackpotAnimationSpeed.Value);
                Assert.Equal(3, config.CutsceneGameSpeed.Value);
                Assert.Equal(4, config.CharmDiscardSpeed.Value);
                Assert.True(config.PauseWhileOpen.Value);
                Assert.False(config.UnlimitedMemoryCards.Value);
                Assert.False(config.MultipleMemoryCardsEnabled.Value);
                Assert.Equal(string.Empty, config.AdditionalMemoryCards.Value);
                Assert.Equal(string.Empty, config.CustomPreset.Value);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static void MenuKeyMigration()
        {
            string directory = CreateTempDirectory();
            try
            {
                var path = Path.Combine(directory, "migration.cfg");
                var oldFile = new ConfigFile(path, true);
                oldFile.Bind("Hotkeys", "MenuKey", KeyCode.F2).Value = KeyCode.F2;
                oldFile.Save();

                var newFile = new ConfigFile(path, true);
                ModConfig config = new ModConfig(newFile);
                Assert.Equal(KeyCode.M, config.MenuKey.Value);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static void LegacyEntriesRemoved()
        {
            string directory = CreateTempDirectory();
            try
            {
                string path = Path.Combine(directory, "legacy.cfg");
                ConfigFile oldFile = new ConfigFile(path, true);
                oldFile.Bind("Slot Machine", "SkipWinningAnimations", false).Value = true;
                oldFile.Bind("Slot Machine", "TurboSlotMode", false).Value = true;
                oldFile.Bind("Hotkeys", "SkipReelKey", KeyCode.Space).Value = KeyCode.Space;
                oldFile.Save();

                ConfigFile newFile = new ConfigFile(path, true);
                new ModConfig(newFile);

                Assert.False(newFile.ContainsKey(new ConfigDefinition("Slot Machine", "SkipWinningAnimations")));
                Assert.False(newFile.ContainsKey(new ConfigDefinition("Slot Machine", "TurboSlotMode")));
                Assert.False(newFile.ContainsKey(new ConfigDefinition("Hotkeys", "SkipReelKey")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
