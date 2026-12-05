using HarmonyLib;

namespace CloverMod.Patches
{
    /// <summary>
    /// Stops CloverPit's Twitch SDK from starting or maintaining its OAuth
    /// device-code flow. The SDK otherwise polls id.twitch.tv repeatedly while
    /// the player is not logged in.
    /// </summary>
    internal static class TwitchPingPatch
    {
        internal static bool IsDisabled(CloverMod.Configuration.ModConfig config)
        {
            return config?.DisableTwitchIntegration.Value == true;
        }

        internal static bool Disabled => IsDisabled(Plugin.Settings);

        [HarmonyPatch(typeof(TwitchMaster), "Update")]
        private static class UpdatePatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                return !Disabled;
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.UpdateAuthState))]
        private static class UpdateAuthStatePatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                return !Disabled;
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.GetAuthInformation))]
        private static class GetAuthInformationPatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                return !Disabled;
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.IsLoggedInAndEnabled))]
        private static class IsLoggedInAndEnabledPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(ref bool __result)
            {
                if (!Disabled)
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.IsTwitchSupported))]
        private static class IsTwitchSupportedPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ref bool __result)
            {
                if (Disabled)
                {
                    __result = false;
                }
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.LogoutTwitch))]
        private static class LogoutTwitchPatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                return !Disabled;
            }
        }

        [HarmonyPatch(typeof(TwitchMaster), nameof(TwitchMaster.GetTwitchMenuString))]
        private static class GetTwitchMenuStringPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(ref string __result)
            {
                if (!Disabled)
                {
                    return true;
                }

                __result = string.Empty;
                return false;
            }
        }

        [HarmonyPatch(typeof(TwitchUiScript), "CanStartPool")]
        private static class CanStartPoolPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(ref bool __result)
            {
                if (!Disabled)
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(TwitchUiScript), nameof(TwitchUiScript.PollStartTry))]
        private static class PollStartTryPatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                return !Disabled;
            }
        }
    }
}
