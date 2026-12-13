using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using CloverMod.Bridge;
using CloverMod.Configuration;
using CloverMod.Core;
using CloverMod.Patches;
using CloverMod.UI;
using HarmonyLib;
using UnityEngine;

namespace CloverMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("CloverPit.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "Clovermod";
        public const string PluginName = "Clover Mod";
        public const string PluginVersion = "3.0.0";

        private Harmony harmony;
        private CloverMenu menu;
        private QualityOfLifeController qualityOfLife;
        private GameActions actions;
        private OverlayBridge overlay;

        /// <summary>
        /// While the overlay was started but has not connected yet, the menu key waits for it instead of opening
        /// the built-in menu (realtime seconds; 0 = not waiting).
        /// </summary>
        private float overlayExpectedUntil;

        private const float OverlayConnectSeconds = 20f;

        internal static ModConfig Settings { get; private set; }

        internal static ManualLogSource Log { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Settings = new ModConfig(Config);
            MultipleMemoryCards.Initialize();
            qualityOfLife = new QualityOfLifeController(Settings, Logger);
            actions = new GameActions(Logger);
            menu = new CloverMenu(actions, Settings, Logger);
            StartOverlay();
        }

        /// <summary>
        /// Connects to the CloverMod overlay (Laniakea) unless the built-in menu is chosen. The built-in IMGUI
        /// menu stays the fallback: it opens only while no overlay is connected.
        /// </summary>
        private void StartOverlay()
        {
            if (Settings.UseLegacyMenu.Value)
            {
                Logger.LogInfo("Menu.UseLegacyMenu is on: the built-in menu is used and the overlay is not connected.");
                return;
            }

            try
            {
                overlay = new OverlayBridge(actions, Settings, Logger);
                if (MenuLauncher.Start(Settings, Logger))
                {
                    overlayExpectedUntil = Time.realtimeSinceStartup + OverlayConnectSeconds;
                }
            }
            catch (Exception exception)
            {
                overlay = null;
                Logger.LogError($"The CloverMod overlay bridge could not start; the built-in menu is used: {exception}");
            }
        }

        private bool OverlayActive => overlay != null && overlay.Connected;

        private void OnEnable()
        {
            harmony = new Harmony(PluginGuid);
            ApplyHarmonyPatches();
            try
            {
                LuckModifierPatch.Apply(harmony);
                MethodInfo luckMethod = AccessTools.Method(typeof(GameplayData), nameof(GameplayData.ExtraLuck_GetTotal));
                HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(luckMethod);
                Logger.LogInfo($"Luck modifier patch attached: {patchInfo?.Postfixes.Count ?? 0} postfix(es).");
            }
            catch (Exception exception)
            {
                Logger.LogError($"Luck modifier patch failed: {exception}");
            }

            Logger.LogInfo(
                $"{PluginName} v{PluginVersion} loaded. Menu: {Settings.MenuKey.Value}; fallback: {Settings.FallbackMenuKey.Value}.");
        }

        private void ApplyHarmonyPatches()
        {
            int processed = 0;
            int failed = 0;
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                try
                {
                    if (harmony.CreateClassProcessor(type).Patch() != null)
                    {
                        processed++;
                    }
                }
                catch (Exception exception)
                {
                    failed++;
                    Logger.LogError($"Harmony patch class {type.FullName} failed: {exception}");
                }
            }

            Logger.LogInfo($"Harmony patch pass complete: {processed} class(es) processed, {failed} failure(s).");
        }

        private void Update()
        {
            overlay?.Poll();
            if (menu == null)
            {
                return;
            }

            if (OverlayActive)
            {
                if (overlayExpectedUntil > 0f)
                {
                    overlayExpectedUntil = 0f;
                    Logger.LogInfo("CloverMod overlay connected; M opens the overlay menu.");
                }

                if (menu.IsOpen)
                {
                    menu.Close();
                }

                if (!overlay.Open)
                {
                    qualityOfLife?.Update();
                }

                return;
            }

            if (menu.IsRebinding)
            {
                menu.CapturePressedKey();
                return;
            }

            if (overlayExpectedUntil > 0f)
            {
                if (Time.realtimeSinceStartup < overlayExpectedUntil)
                {
                    // The overlay is starting: its own M key opens it once it is connected.
                    qualityOfLife?.Update();
                    return;
                }

                overlayExpectedUntil = 0f;
                Logger.LogWarning($"CloverMod overlay did not connect within {OverlayConnectSeconds:0} s (exclusive fullscreen, blocked, or crashed); the built-in menu is used.");
            }

            bool primaryPressed = IsPressed(Settings.MenuKey.Value);
            bool fallbackPressed = Settings.FallbackMenuKey.Value != Settings.MenuKey.Value &&
                                   IsPressed(Settings.FallbackMenuKey.Value);

            if (primaryPressed || fallbackPressed)
            {
                menu.Toggle();
                return;
            }

            if (menu.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                menu.Close();
                return;
            }

            if (!menu.IsOpen)
            {
                qualityOfLife?.Update();
            }
        }

        private void LateUpdate()
        {
            overlay?.LateUpdate();
        }

        private void OnGUI()
        {
            menu?.Draw();
        }

        private void OnDisable()
        {
            menu?.Close();
            overlay?.Dispose();
            overlay = null;
            SlotMachineAutoPatch.StopAutoMode();
            qualityOfLife?.Dispose();
            AnimationSpeedSafetyPatch.RestoreRequestedSpeed();
            harmony?.UnpatchSelf();
            harmony = null;
        }

        private void OnDestroy()
        {
            menu?.Dispose();
            menu = null;
            qualityOfLife?.Dispose();
            qualityOfLife = null;
        }

        private static bool IsPressed(KeyCode key)
        {
            return key != KeyCode.None && Input.GetKeyDown(key);
        }
    }
}
