using System;
using System.Reflection;
using CloverMod.Patches;
using HarmonyLib;

namespace CloverMod.Tests
{
    internal static class LuckModifierTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("2.1 luck postfix attaches to ExtraLuck_GetTotal", AttachAndAdd);
            runner.Add("2.2 duplicate Apply does not double the bonus", ApplyTwice);
            runner.Add("2.3 invalid and zero bonuses are handled", InvalidAndZero);
            runner.Add("2.4 unpatch restores vanilla luck", UnpatchRestores);
        }

        private static void AttachAndAdd()
        {
            Harmony harmony = new Harmony("clovermod.tests.luck.attach");
            try
            {
                LuckModifierPatch.Reset();
                LuckModifierPatch.Apply(harmony);
                HarmonyLib.Patches info = Harmony.GetPatchInfo(
                    AccessTools.Method(typeof(GameplayData), nameof(GameplayData.ExtraLuck_GetTotal)));
                Assert.NotNull(info);
                Assert.True(info.Postfixes.Count >= 1, "No postfix was attached.");

                Assert.NearlyEqual(0f, GameplayData.ExtraLuck_GetTotal());
                LuckModifierPatch.SetBonus(7.5f);
                Assert.NearlyEqual(7.5f, GameplayData.ExtraLuck_GetTotal());
                LuckModifierPatch.SetBonus(20f);
                Assert.NearlyEqual(LuckModifierPatch.MaximumBonus, GameplayData.ExtraLuck_GetTotal());
            }
            finally
            {
                LuckModifierPatch.Reset();
                harmony.UnpatchSelf();
            }
        }

        private static void ApplyTwice()
        {
            Harmony harmony = new Harmony("clovermod.tests.luck.twice");
            try
            {
                LuckModifierPatch.Reset();
                LuckModifierPatch.Apply(harmony);
                LuckModifierPatch.Apply(harmony);
                LuckModifierPatch.SetBonus(5f);
                Assert.NearlyEqual(5f, GameplayData.ExtraLuck_GetTotal());
            }
            finally
            {
                LuckModifierPatch.Reset();
                harmony.UnpatchSelf();
            }
        }

        private static void InvalidAndZero()
        {
            Harmony harmony = new Harmony("clovermod.tests.luck.invalid");
            try
            {
                LuckModifierPatch.Reset();
                LuckModifierPatch.Apply(harmony);

                LuckModifierPatch.SetBonus(-5f);
                Assert.NearlyEqual(0f, GameplayData.ExtraLuck_GetTotal());

                LuckModifierPatch.SetBonus(float.NaN);
                Assert.NearlyEqual(0f, GameplayData.ExtraLuck_GetTotal());

                LuckModifierPatch.SetBonus(0f);
                Assert.NearlyEqual(0f, GameplayData.ExtraLuck_GetTotal());
            }
            finally
            {
                LuckModifierPatch.Reset();
                harmony.UnpatchSelf();
            }
        }

        private static void UnpatchRestores()
        {
            Harmony harmony = new Harmony("clovermod.tests.luck.unpatch");
            LuckModifierPatch.Reset();
            LuckModifierPatch.Apply(harmony);
            LuckModifierPatch.SetBonus(9f);
            Assert.NearlyEqual(9f, GameplayData.ExtraLuck_GetTotal());

            harmony.UnpatchSelf();
            Assert.NearlyEqual(0f, GameplayData.ExtraLuck_GetTotal());

            LuckModifierPatch.Reset();
        }
    }
}
