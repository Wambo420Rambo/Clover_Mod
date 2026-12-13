using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using BepInEx.Logging;
using CloverMod.Configuration;
using CloverMod.Core;
using CloverMod.Patches;
using Laniakea.Bridge;
using UnityEngine;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Keeps the menu's switches and sliders and the plugin's settings the same.
    /// <para>The BepInEx config stays the authority: when the menu connects, every config-backed value is sent to
    /// it with <c>link.Set</c>. Afterwards a change in the menu is written to the config and answered with the same
    /// message the IMGUI menu shows. Values the plugin sets itself (after Undo, a preset or "Load current") are
    /// sent with <see cref="Push"/>, and their echo from the menu is not applied a second time.</para>
    /// </summary>
    internal sealed class SettingsSync
    {
        private readonly LaniakeaLink link;
        private readonly ModConfig config;
        private readonly GameActions actions;
        private readonly OverlayState state;
        private readonly LivePublisher publisher;
        private readonly ManualLogSource log;
        private readonly Dictionary<string, string> expected = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, (ConfigEntry<bool> Entry, string Label)> toggles;
        private readonly Dictionary<string, (ConfigEntry<int> Entry, int Maximum)> phaseSpeeds;

        public SettingsSync(
            LaniakeaLink link,
            ModConfig config,
            GameActions actions,
            OverlayState state,
            LivePublisher publisher,
            ManualLogSource log)
        {
            this.link = link;
            this.config = config;
            this.actions = actions;
            this.state = state;
            this.publisher = publisher;
            this.log = log;

            toggles = new Dictionary<string, (ConfigEntry<bool>, string)>(StringComparer.Ordinal)
            {
                [BridgeContract.Setting.ExtrasSkipIntro] = (config.AutoSkipIntro, "Auto-skip the intro"),
                [BridgeContract.Setting.ExtrasAutoCorpse] = (config.AutoCompleteCorpse, "Auto-fill missing corpse pieces"),
                [BridgeContract.Setting.ExtrasSkipPackPunch] = (config.SkipMemoryPackPunch, "Skip the memory-pack punch"),
                [BridgeContract.Setting.ExtrasAutoFlipCards] = (config.AutoFlipMemoryPackCards, "Auto-flip memory-pack cards"),
                [BridgeContract.Setting.ExtrasFastPacks] = (config.FastMemoryPackFlow, "Fast memory-pack flow"),
                [BridgeContract.Setting.ExtrasDisableTwitch] = (config.DisableTwitchIntegration, "Disable Twitch integration"),
                [BridgeContract.Setting.ExtrasPhaseSpeeds] = (config.UsePhaseSpeedProfiles, "Use automatic phase speeds"),
            };

            phaseSpeeds = new Dictionary<string, (ConfigEntry<int>, int)>(StringComparer.Ordinal)
            {
                [BridgeContract.Setting.ExtrasNormalSpeed] = (config.NormalPhaseSpeed, 4),
                [BridgeContract.Setting.ExtrasGamblingSpeed] = (config.GamblingAnimationSpeed, 20),
                [BridgeContract.Setting.ExtrasJackpotSpeed] = (config.JackpotAnimationSpeed, 20),
                [BridgeContract.Setting.ExtrasCutsceneSpeed] = (config.CutsceneGameSpeed, 4),
                [BridgeContract.Setting.ExtrasDiscardSpeed] = (config.CharmDiscardSpeed, 4),
            };
        }

        /// <summary>The names this class answers in <see cref="Changed"/> (for the contract tests).</summary>
        internal IEnumerable<string> HandledSettings
        {
            get
            {
                yield return BridgeContract.Setting.CardsEnabled;
                yield return BridgeContract.Setting.CardsUnlimited;
                yield return BridgeContract.Setting.ExtrasAutoMode;
                yield return BridgeContract.Setting.ExtrasPauseWhileOpen;
                yield return BridgeContract.Setting.ExtrasMenuKey;
                yield return BridgeContract.Setting.ExtrasFallbackKey;
                yield return BridgeContract.Setting.ExtrasTransitionSpeed;
                yield return BridgeContract.Setting.ExtrasGameSpeed;
                foreach (string name in toggles.Keys)
                {
                    yield return name;
                }

                foreach (string name in phaseSpeeds.Keys)
                {
                    yield return name;
                }
            }
        }

        /// <summary>Sends a value to the menu; its echo is not applied again.</summary>
        public void Push(string name, object value)
        {
            if (!link.Connected)
            {
                return;
            }

            expected[name] = Text(value);
            link.Set(name, value);
        }

        /// <summary>The menu connected: send it the config and the game's current speeds.</summary>
        public void Connected()
        {
            expected.Clear();
            Push(BridgeContract.Setting.CardsEnabled, config.MultipleMemoryCardsEnabled.Value);
            Push(BridgeContract.Setting.CardsUnlimited, config.UnlimitedMemoryCards.Value);
            Push(BridgeContract.Setting.ExtrasAutoMode, config.AutoSlotMode.Value);
            Push(BridgeContract.Setting.ExtrasPauseWhileOpen, config.PauseWhileOpen.Value);
            Push(BridgeContract.Setting.ExtrasMenuKey, config.MenuKey.Value.ToString());
            Push(BridgeContract.Setting.ExtrasFallbackKey, config.FallbackMenuKey.Value.ToString());
            foreach (KeyValuePair<string, (ConfigEntry<bool> Entry, string Label)> toggle in toggles)
            {
                Push(toggle.Key, toggle.Value.Entry.Value);
            }

            foreach (KeyValuePair<string, (ConfigEntry<int> Entry, int Maximum)> speed in phaseSpeeds)
            {
                Push(speed.Key, Mathf.Clamp(speed.Value.Entry.Value, 1, speed.Value.Maximum));
            }

            PushSpeeds();
        }

        /// <summary>Sends the animation speed and the global game speed as the game has them now.</summary>
        public void PushSpeeds()
        {
            if (Panik.Data.SettingsData.inst != null)
            {
                Push(BridgeContract.Setting.ExtrasTransitionSpeed, Mathf.Clamp(AnimationSpeedSafetyPatch.GetRequestedSpeed(), 1, 20));
            }

            Push(BridgeContract.Setting.ExtrasGameSpeed, state.TargetGameSpeed);
        }

        /// <summary>A setting changed in the menu.</summary>
        public void Changed(string name, string value)
        {
            if (expected.TryGetValue(name, out string wanted))
            {
                expected.Remove(name);
                if (Same(wanted, value))
                {
                    return;
                }
            }

            if (toggles.TryGetValue(name, out (ConfigEntry<bool> Entry, string Label) toggle))
            {
                if (TryBool(value, out bool on) && on != toggle.Entry.Value)
                {
                    toggle.Entry.Value = on;
                    Report(name, ActionResult.Success($"{toggle.Label}: {(on ? "enabled" : "disabled")}."));
                }

                return;
            }

            if (phaseSpeeds.TryGetValue(name, out (ConfigEntry<int> Entry, int Maximum) speed))
            {
                if (TryNumber(value, out double number))
                {
                    speed.Entry.Value = Mathf.Clamp((int)Math.Round(number), 1, speed.Maximum);
                }

                return;
            }

            switch (name)
            {
                case BridgeContract.Setting.CardsEnabled:
                    if (TryBool(value, out bool cards) && cards != config.MultipleMemoryCardsEnabled.Value)
                    {
                        config.MultipleMemoryCardsEnabled.Value = cards;
                        MultipleMemoryCards.EnabledChanged();
                        publisher.InvalidateCatalogs();
                        Report(name, ActionResult.Success(cards ? "Extra memory cards enabled." : "Extra memory cards disabled."));
                    }

                    break;

                case BridgeContract.Setting.CardsUnlimited:
                    if (TryBool(value, out bool unlimited) && unlimited != config.UnlimitedMemoryCards.Value)
                    {
                        config.UnlimitedMemoryCards.Value = unlimited;
                        Report(name, ActionResult.Success(unlimited ? "Unlimited memory cards enabled." : "Unlimited memory cards disabled."));
                    }

                    break;

                case BridgeContract.Setting.ExtrasAutoMode:
                    if (TryBool(value, out bool auto))
                    {
                        SetAutoMode(auto);
                        log.LogInfo(auto ? "Auto slot mode enabled." : "Auto slot mode disabled.");
                        Report(name, ActionResult.Success(auto ? "Auto mode enabled." : "Auto mode disabled."));
                    }

                    break;

                case BridgeContract.Setting.ExtrasPauseWhileOpen:
                    if (TryBool(value, out bool pause) && pause != config.PauseWhileOpen.Value)
                    {
                        config.PauseWhileOpen.Value = pause;
                        state.PauseChanged();
                    }

                    break;

                case BridgeContract.Setting.ExtrasMenuKey:
                    SetKey(name, config.MenuKey, value);
                    break;

                case BridgeContract.Setting.ExtrasFallbackKey:
                    SetKey(name, config.FallbackMenuKey, value);
                    break;

                case BridgeContract.Setting.ExtrasTransitionSpeed:
                    if (TryNumber(value, out double transition))
                    {
                        Report(name, actions.SetTransitionSpeed(Mathf.Clamp((int)Math.Round(transition), 1, 20)));
                    }

                    break;

                case BridgeContract.Setting.ExtrasGameSpeed:
                    if (TryNumber(value, out double game))
                    {
                        Report(name, state.SetGameSpeed((float)game));
                    }

                    break;
            }
        }

        /// <summary>Turns auto mode on or off the way the IMGUI toggle does, and shows it in the menu.</summary>
        public void SetAutoMode(bool on)
        {
            config.AutoSlotMode.Value = on;
            SlotMachineAutoPatch.Suspended = false;
            if (!on)
            {
                SlotMachineAutoPatch.StopAutoMode();
            }
        }

        private void SetKey(string name, ConfigEntry<KeyCode> entry, string value)
        {
            KeyCode key;
            try
            {
                key = (KeyCode)Enum.Parse(typeof(KeyCode), value ?? string.Empty, true);
            }
            catch
            {
                key = KeyCode.None;
            }

            if (key == KeyCode.None || key == KeyCode.Escape)
            {
                Report(name, ActionResult.Failure("Key rebinding cancelled."));
                Push(name, entry.Value.ToString());
                return;
            }

            entry.Value = key;
            Report(name, ActionResult.Success($"Hotkey changed to {key}."));
        }

        private void Report(string name, ActionResult result) => publisher.Report(name, result);

        private static string Text(object value)
        {
            switch (value)
            {
                case null:
                    return string.Empty;
                case bool flag:
                    return flag ? "true" : "false";
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                default:
                    return value.ToString();
            }
        }

        private static bool Same(string wanted, string actual)
        {
            if (string.Equals(wanted, actual, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return TryNumber(wanted, out double a) && TryNumber(actual, out double b) && Math.Abs(a - b) < 0.0001;
        }

        private static bool TryBool(string value, out bool result)
        {
            if (bool.TryParse(value, out result))
            {
                return true;
            }

            if (value == "1" || value == "0")
            {
                result = value == "1";
                return true;
            }

            return false;
        }

        private static bool TryNumber(string value, out double result)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result) &&
                   !double.IsNaN(result) && !double.IsInfinity(result);
        }
    }
}
