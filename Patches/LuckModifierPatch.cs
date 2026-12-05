using System;
using System.Reflection;
using HarmonyLib;

namespace CloverMod.Patches
{
    /// <summary>
    /// Adds a session-only flat bonus to the reel luck used by slot spins.
    /// The bonus is applied to ExtraLuck_GetTotal, which LuckGet always
    /// consults, so it stays out of save data and applies to the next spin.
    /// </summary>
    internal static class LuckModifierPatch
    {
        internal const float MaximumBonus = 15f;

        private static float lastLoggedBonus = -1f;

        internal static float Bonus { get; private set; }

        internal static void Apply(Harmony harmony)
        {
            MethodInfo target = AccessTools.Method(typeof(GameplayData), nameof(GameplayData.ExtraLuck_GetTotal));
            MethodInfo postfix = AccessTools.Method(typeof(LuckModifierPatch), nameof(Postfix));
            if (target == null || postfix == null)
            {
                throw new MissingMethodException("GameplayData.ExtraLuck_GetTotal or its postfix was not found.");
            }

            HarmonyLib.Patches existing = Harmony.GetPatchInfo(target);
            if (existing != null)
            {
                foreach (Patch patch in existing.Postfixes)
                {
                    if (patch.PatchMethod.DeclaringType == typeof(LuckModifierPatch) &&
                        patch.PatchMethod.Name == nameof(Postfix))
                    {
                        return;
                    }
                }
            }

            harmony.Patch(target, postfix: new HarmonyMethod(postfix));
        }

        internal static void SetBonus(float value)
        {
            Bonus = float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Math.Min(MaximumBonus, Math.Max(0f, value));
        }

        internal static void Reset()
        {
            Bonus = 0f;
        }

        private static void Postfix(ref float __result)
        {
            if (Bonus <= 0f)
            {
                return;
            }

            float baseLuck = __result;
            __result = Math.Max(0f, __result + Bonus);
            if (Math.Abs(lastLoggedBonus - Bonus) > 0.0001f)
            {
                lastLoggedBonus = Bonus;
                Plugin.Log?.LogInfo(
                    $"Luck modifier postfix active (ExtraLuck): base {baseLuck:0.###} + bonus {Bonus:0.###} = {__result:0.###}.");
            }
        }
    }
}
