using System;
using System.Collections.Generic;
using System.Reflection;
using CloverMod.Patches;
using HarmonyLib;

namespace CloverMod.Tests
{
    internal static class PatchTargetTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("1.1 every annotated Harmony target resolves", AuditAnnotatedTargets);
            runner.Add("1.2 dynamic TargetMethod/TargetMethods resolve", AuditDynamicTargets);
            runner.Add("1.3 required patch fields and methods exist", AuditRequiredMembers);
            runner.Add("1.4 CanBePicked patch selects the zero-argument overload", AuditCanBePickedOverload);
        }

        private static void AuditAnnotatedTargets()
        {
            Assembly assembly = typeof(Plugin).Assembly;
            List<string> failures = new();
            int checkedCount = 0;

            foreach (Type type in assembly.GetTypes())
            {
                HarmonyMethod container = HarmonyMethodExtensions.GetMergedFromType(type);
                foreach (TargetInfo target in EnumerateAnnotatedTargets(type, container))
                {
                    checkedCount++;
                    try
                    {
                        MethodBase resolved = AccessTools.DeclaredMethod(
                            target.DeclaringType,
                            target.MethodName,
                            target.ArgumentTypes,
                            null);
                        if (resolved == null)
                        {
                            failures.Add($"{type.FullName} -> {target.DeclaringType.FullName}.{target.MethodName}");
                        }
                    }
                    catch (Exception exception)
                    {
                        failures.Add(
                            $"{type.FullName} -> {target.DeclaringType.FullName}.{target.MethodName}: {exception.Message}");
                    }
                }
            }

            Assert.True(checkedCount >= 35, $"Only {checkedCount} annotated targets were inspected.");
            Assert.True(
                failures.Count == 0,
                "Unresolved Harmony targets:\n" + string.Join("\n", failures));
        }

        private static IEnumerable<TargetInfo> EnumerateAnnotatedTargets(Type type, HarmonyMethod container)
        {
            var typeAttributes = HarmonyMethodExtensions.GetFromType(type);
            if (typeAttributes != null)
            {
                foreach (HarmonyMethod attribute in typeAttributes)
                {
                    TargetInfo target = TargetInfo.Create(attribute, container);
                    if (target != null)
                    {
                        yield return target;
                    }
                }
            }

            foreach (MethodInfo method in type.GetMethods(
                         BindingFlags.Static | BindingFlags.Instance |
                         BindingFlags.Public | BindingFlags.NonPublic |
                         BindingFlags.DeclaredOnly))
            {
                foreach (object attribute in method.GetCustomAttributes(typeof(HarmonyPatch), false))
                {
                    HarmonyPatch patch = (HarmonyPatch)attribute;
                    TargetInfo target = TargetInfo.Create(patch.info, container);
                    if (target != null)
                    {
                        yield return target;
                    }
                }
            }
        }

        private static void AuditDynamicTargets()
        {
            Assembly assembly = typeof(Plugin).Assembly;
            List<string> failures = new();
            int checkedCount = 0;

            foreach (Type type in assembly.GetTypes())
            {
                MethodInfo targetMethod = type.GetMethod(
                    "TargetMethod",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    binder: null,
                    types: Type.EmptyTypes,
                    modifiers: null);
                if (targetMethod != null && targetMethod.ReturnType == typeof(MethodBase))
                {
                    checkedCount++;
                    try
                    {
                        MethodBase resolved = (MethodBase)targetMethod.Invoke(null, null);
                        if (resolved == null)
                        {
                            failures.Add(type.FullName + ".TargetMethod returned null.");
                        }
                    }
                    catch (Exception exception)
                    {
                        failures.Add(type.FullName + ".TargetMethod threw: " + exception.InnerException?.Message);
                    }
                }

                MethodInfo targetMethods = type.GetMethod(
                    "TargetMethods",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    binder: null,
                    types: Type.EmptyTypes,
                    modifiers: null);
                if (targetMethods != null)
                {
                    checkedCount++;
                    try
                    {
                        var resolved = targetMethods.Invoke(null, null) as IEnumerable<MethodBase>;
                        if (resolved == null)
                        {
                            failures.Add(type.FullName + ".TargetMethods returned null.");
                        }
                    }
                    catch (Exception exception)
                    {
                        failures.Add(type.FullName + ".TargetMethods threw: " + exception.InnerException?.Message);
                    }
                }
            }

            Assert.True(checkedCount >= 4, $"Only {checkedCount} dynamic targets were inspected.");
            Assert.True(
                failures.Count == 0,
                "Dynamic Harmony targets failed:\n" + string.Join("\n", failures));
        }

        private static void AuditRequiredMembers()
        {
            Assert.NotNull(AccessTools.Method(typeof(GameplayData), nameof(GameplayData.LuckGet)));
            Assert.NotNull(AccessTools.Method(typeof(GameplayData), nameof(GameplayData.ExtraLuck_GetTotal)));
            Assert.NotNull(AccessTools.Property(typeof(GameplayData), "Powerup_CatToy_LuckySpins"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "activationLuck"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "powerupLuck"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "storeLuck"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "_666Chance"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "_666ChanceMaxAbsolute"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "_redButtonActivationsMultiplier"));
            Assert.NotNull(AccessTools.Field(typeof(GameplayData), "runModifierPicked"));
            Assert.NotNull(AccessTools.Field(typeof(CameraController), "lerpSpeedMultiplier"));
            Assert.NotNull(AccessTools.Field(typeof(AbilityScript), "identifier"));
            Assert.NotNull(AccessTools.Field(typeof(StoreCapsuleScript), "id"));
            Assert.NotNull(AccessTools.Field(typeof(StoreCapsuleScript), "isRefreshButton"));
            Assert.NotNull(AccessTools.Field(typeof(StoreCapsuleScript), "woodenPlanksHolder"));
            Assert.NotNull(AccessTools.Field(typeof(StoreCapsuleScript), "storePowerups"));
            Assert.NotNull(AccessTools.Method(typeof(PowerupTriggerAnimController), "AddAnimation"));
            Assert.NotNull(AccessTools.Method(typeof(PowerupTriggerAnimController), "HasAnimations"));
            Assert.NotNull(AccessTools.Method(typeof(SlotMachineScript), "SpinWinText_StopIfAny"));
            Assert.NotNull(AccessTools.Field(typeof(SlotMachineScript), "coinsVisualizers"));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), "Update"));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.UpdateAuthState)));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.GetAuthInformation)));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.IsLoggedInAndEnabled)));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.IsTwitchSupported)));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.LogoutTwitch)));
            Assert.NotNull(AccessTools.Method(typeof(TwitchMaster), nameof(TwitchMaster.GetTwitchMenuString)));
        }

        private static void AuditCanBePickedOverload()
        {
            var attributes = HarmonyMethodExtensions.GetFromType(
                typeof(MultipleMemoryCardsStoreAbilityPatch));
            Assert.NotNull(attributes);
            Assert.True(attributes.Count > 0, "The store ability patch has no HarmonyPatch attribute.");

            HarmonyMethod info = attributes[0];
            Assert.Equal("CanBePicked", info.methodName);
            Assert.NotNull(info.argumentTypes);
            Assert.Equal(0, info.argumentTypes.Length);

            MethodInfo zeroArgument = typeof(AbilityScript).GetMethod(
                "CanBePicked",
                BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            Assert.NotNull(zeroArgument, "AbilityScript.CanBePicked() was not found.");
        }

        private sealed class TargetInfo
        {
            private TargetInfo(Type declaringType, string methodName, Type[] argumentTypes)
            {
                DeclaringType = declaringType;
                MethodName = methodName;
                ArgumentTypes = argumentTypes;
            }

            internal Type DeclaringType { get; }

            internal string MethodName { get; }

            internal Type[] ArgumentTypes { get; }

            internal static TargetInfo Create(HarmonyMethod attribute, HarmonyMethod container)
            {
                Type declaringType = attribute.declaringType ?? container?.declaringType;
                string methodName = attribute.methodName ?? container?.methodName;
                Type[] argumentTypes = attribute.argumentTypes ?? container?.argumentTypes;
                if (declaringType == null || string.IsNullOrEmpty(methodName))
                {
                    return null;
                }

                return new TargetInfo(declaringType, methodName, argumentTypes);
            }
        }
    }
}
