using System;
using System.IO;
using BepInEx.Configuration;
using CloverMod.Configuration;
using CloverMod.Patches;

namespace CloverMod.Tests
{
    internal static class TwitchPingTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("9.1 Twitch disable setting defaults on and toggles", SettingDefaultAndToggle);
        }

        private static void SettingDefaultAndToggle()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "CloverMod.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                ConfigFile file = new ConfigFile(Path.Combine(directory, "twitch.cfg"), true);
                ModConfig config = new ModConfig(file);

                Assert.True(TwitchPingPatch.IsDisabled(config));
                config.DisableTwitchIntegration.Value = false;
                Assert.False(TwitchPingPatch.IsDisabled(config));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
