using System;
using System.Diagnostics;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using CloverMod.Configuration;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Starts the CloverMod overlay (CloverMod.Menu.exe) together with the game, so starting CloverPit is all it
    /// takes. The menu build is installed to &lt;CloverPit&gt;\BepInEx\CloverMod.Menu; "--with-game" makes it close
    /// with the game.
    /// </summary>
    internal static class MenuLauncher
    {
        private const string ExeName = "CloverMod.Menu";

        /// <returns>True when the overlay is running or was just started, so it is expected to connect.</returns>
        public static bool Start(ModConfig config, ManualLogSource log)
        {
            if (!config.AutoStartOverlay.Value || config.UseLegacyMenu.Value)
            {
                return false;
            }

            string exe = string.IsNullOrWhiteSpace(config.OverlayPath.Value)
                ? Path.Combine(Path.Combine(Paths.BepInExRootPath, ExeName), ExeName + ".exe")
                : config.OverlayPath.Value;

            try
            {
                if (Process.GetProcessesByName(ExeName).Length > 0)
                {
                    log.LogInfo("CloverMod overlay is already running.");
                    return true;
                }
            }
            catch
            {
                // Listing processes can fail without rights; starting it again is harmless (one instance only).
            }

            if (!File.Exists(exe))
            {
                log.LogInfo($"CloverMod overlay not found at {exe}; the built-in menu is used. Install CloverMod.Menu or set Menu.OverlayPath.");
                return false;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "--with-game",
                    WorkingDirectory = Path.GetDirectoryName(exe),
                    UseShellExecute = true,
                });
                log.LogInfo($"CloverMod overlay started: {exe}");
                return true;
            }
            catch (Exception exception)
            {
                log.LogWarning($"Could not start the CloverMod overlay: {exception.Message}; the built-in menu is used.");
                return false;
            }
        }
    }
}
