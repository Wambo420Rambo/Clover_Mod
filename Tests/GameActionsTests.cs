using System;
using System.Collections.Generic;
using System.Numerics;
using BepInEx.Logging;
using CloverMod.Core;
using CloverMod.Patches;

namespace CloverMod.Tests
{
    internal static class GameActionsTests
    {
        private static readonly SymbolScript.Kind[] SymbolKinds =
        {
            SymbolScript.Kind.lemon,
            SymbolScript.Kind.cherry,
            SymbolScript.Kind.clover,
            SymbolScript.Kind.bell,
            SymbolScript.Kind.diamond,
            SymbolScript.Kind.coins,
            SymbolScript.Kind.seven,
        };

        internal static void Register(TestRunner runner)
        {
            runner.Add("3.1 coin and multiplier validation", CoinAndMultiplierValidation);
            runner.Add("3.2 rate and run-value validation", RateValidation);
            runner.Add("3.3 charm and store validation", CharmValidation);
            runner.Add("3.4 symbol chance validation", SymbolChanceValidation);
            runner.Add("3.5 symbol coin value validation", SymbolCoinValidation);
            runner.Add("3.6 pattern value validation", PatternValidation);
            runner.Add("3.7 run editor validation", RunEditorValidation);
            runner.Add("3.8 memory card and spin validation", MemoryAndSpinValidation);
            runner.Add("3.9 slot luck bonus and undo", SlotLuckBonusUndo);
            runner.Add("3.10 status readers do not throw outside a run", StatusReaders);
            runner.Add("3.11 slot luck bonus cap is 15", SlotLuckCap);
        }

        private static GameActions CreateActions()
        {
            return new GameActions(new ManualLogSource("CloverMod.Tests"));
        }

        private static void ExpectFailure(string name, Func<ActionResult> action)
        {
            ActionResult result = action();
            Assert.False(result.Succeeded, name + " unexpectedly succeeded: " + result.Message);
        }

        private static void ExpectSuccess(string name, Func<ActionResult> action)
        {
            ActionResult result = action();
            Assert.True(result.Succeeded, name + " failed: " + result.Message);
        }

        private static void CoinAndMultiplierValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("zero coins", () => actions.AddCoins(BigInteger.Zero));
            ExpectFailure("negative coin exponent", () => actions.AddCoinPower(-1));
            ExpectFailure("too large coin exponent", () => actions.AddCoinPower(1001));
            ExpectFailure("zero tickets", () => actions.AddCloverTickets(0));
            ExpectFailure("zero pattern multiplier", () => actions.AddPatternMultiplier(BigInteger.Zero));
            ExpectFailure("zero symbol multiplier", () => actions.AddSymbolMultiplier(BigInteger.Zero));
            ExpectFailure("negative pattern exponent", () => actions.AddPatternMultiplierPower(-1));
            ExpectFailure("too large pattern exponent", () => actions.AddPatternMultiplierPower(1001));
            ExpectFailure("negative symbol exponent", () => actions.AddSymbolMultiplierPower(-1));
            ExpectFailure("too large symbol exponent", () => actions.AddSymbolMultiplierPower(1001));
        }

        private static void RateValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("negative interest", () => actions.SetInterestRate(-0.1f));
            ExpectFailure("interest above 100", () => actions.SetInterestRate(100.1f));
            ExpectFailure("negative 666 maximum", () => actions.SetSixMaxPercent(-1f));
            ExpectFailure("666 maximum above 100", () => actions.SetSixMaxPercent(101f));
            ExpectFailure("negative 666 chance", () => actions.SetSixChancePercent(-1f));
            ExpectFailure("666 chance above 100", () => actions.SetSixChancePercent(101f));
            ExpectFailure("negative red-button multiplier", () => actions.SetRedButtonMultiplier(-1));
            ExpectFailure("negative ascension counter", () => actions.SetAscensionCounter(-1));
            ExpectFailure("transition speed below 1", () => actions.SetTransitionSpeed(0));
            ExpectFailure("transition speed above 20", () => actions.SetTransitionSpeed(21));
        }

        private static void CharmValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("zero charm slots", () => actions.AddCharmSlots(0));
            ExpectFailure("too many added slots", () => actions.AddCharmSlots(201));
            ExpectFailure("zero total slots", () => actions.SetCharmSlots(0));
            ExpectFailure("too many total slots", () => actions.SetCharmSlots(201));
            ExpectFailure("negative free restocks", () => actions.SetFreeRestocks(-1));
            ExpectFailure("invalid charm", () => actions.UnlockCharm(PowerupScript.Identifier.count));
            ExpectFailure("invalid charm modifier", () =>
                actions.SetCharmModifier(PowerupScript.Identifier.Skeleton_Head, PowerupScript.Modifier.count));
        }

        private static Dictionary<SymbolScript.Kind, float> Chances(float total)
        {
            Dictionary<SymbolScript.Kind, float> values = new();
            float each = total / SymbolKinds.Length;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                values[kind] = each;
            }
            return values;
        }

        private static void SymbolChanceValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("symbol chances below 100", () => actions.SetSymbolChances(Chances(99f)));
            ExpectFailure("symbol chances above 100", () => actions.SetSymbolChances(Chances(101f)));

            Dictionary<SymbolScript.Kind, float> negative = Chances(100f);
            negative[SymbolScript.Kind.lemon] = -1f;
            ExpectFailure("negative symbol chance", () => actions.SetSymbolChances(negative));

            Dictionary<SymbolScript.Kind, float> nan = Chances(100f);
            nan[SymbolScript.Kind.lemon] = float.NaN;
            ExpectFailure("NaN symbol chance", () => actions.SetSymbolChances(nan));
        }

        private static void SymbolCoinValidation()
        {
            GameActions actions = CreateActions();
            Dictionary<SymbolScript.Kind, BigInteger> values = new();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                int basic = GameplayData.Symbol_CoinsValue_GetBasic(kind);
                values[kind] = basic - basic / 2;
            }

            values[SymbolScript.Kind.seven] = BigInteger.MinusOne;
            ExpectFailure("negative symbol coin value", () => actions.SetSymbolCoinValues(values));

            int sevenBasic = GameplayData.Symbol_CoinsValue_GetBasic(SymbolScript.Kind.seven);
            values[SymbolScript.Kind.seven] = sevenBasic - sevenBasic / 2;
            values[SymbolScript.Kind.lemon] -= 1;
            ExpectFailure("symbol coin value below the game minimum", () => actions.SetSymbolCoinValues(values));
        }

        private static void PatternValidation()
        {
            GameActions actions = CreateActions();
            Dictionary<PatternScript.Kind, double> nan = new()
            {
                [PatternScript.Kind.horizontal3] = double.NaN,
            };
            ExpectFailure("NaN pattern value", () => actions.AddPatternValues(nan, false));

            Dictionary<PatternScript.Kind, double> infinity = new()
            {
                [PatternScript.Kind.horizontal3] = double.PositiveInfinity,
            };
            ExpectFailure("infinite pattern value", () => actions.AddPatternValues(infinity, false));

            Dictionary<PatternScript.Kind, double> fractionalExponent = new()
            {
                [PatternScript.Kind.horizontal3] = 1.5,
            };
            ExpectFailure("fractional pattern exponent", () => actions.AddPatternValues(fractionalExponent, true));

            Dictionary<PatternScript.Kind, double> largeExponent = new()
            {
                [PatternScript.Kind.horizontal3] = 301,
            };
            ExpectFailure("large pattern exponent", () => actions.AddPatternValues(largeExponent, true));
        }

        private static void RunEditorValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("negative deadline level", () => actions.SetDeadlineLevel(BigInteger.MinusOne));
            ExpectFailure("negative deposit", () => actions.SetDeposit(BigInteger.MinusOne));
        }

        private static void MemoryAndSpinValidation()
        {
            GameActions actions = CreateActions();
            ExpectFailure("negative memory-card count", () => actions.SetMemoryCardCounts(-1));
            ExpectFailure("too large memory-card count", () => actions.SetMemoryCardCounts(1000001));
            ExpectFailure("negative memory-card wins", () => actions.SetMemoryCardWins(-1));
            ExpectFailure("too many memory-card wins", () => actions.SetMemoryCardWins(1000001));
            ExpectFailure("zero extra rounds", () => actions.AddExtraRounds(0));
            ExpectFailure("too many extra rounds", () => actions.AddExtraRounds(1000001));
            ExpectFailure("zero extra spins", () => actions.AddExtraSpins(0));
            ExpectFailure("too many extra spins", () => actions.AddExtraSpins(1000001));
            if (GameplayData.Instance == null)
            {
                ExpectFailure("extra spins outside a run", () => actions.AddExtraSpins(1));
            }
        }

        private static void SlotLuckBonusUndo()
        {
            GameActions actions = CreateActions();
            LuckModifierPatch.Reset();
            try
            {
                ExpectFailure("negative slot luck bonus", () => actions.SetSlotLuckBonus(-1f));
                ExpectFailure("too large slot luck bonus", () => actions.SetSlotLuckBonus(100001f));
                ExpectFailure("NaN slot luck bonus", () => actions.SetSlotLuckBonus(float.NaN));

                ExpectSuccess("valid slot luck bonus", () => actions.SetSlotLuckBonus(5f));
                Assert.NearlyEqual(5f, LuckModifierPatch.Bonus);
                Assert.True(actions.TryReadSlotLuckBonus(out float read));
                Assert.NearlyEqual(5f, read);

                ExpectSuccess("undo slot luck bonus", () => actions.UndoLastChange());
                Assert.NearlyEqual(0f, LuckModifierPatch.Bonus);
            }
            finally
            {
                LuckModifierPatch.Reset();
            }
        }

        private static void StatusReaders()
        {
            GameActions actions = CreateActions();
            string status = actions.ReadStatus();
            Assert.NotNull(status);
            Assert.True(status.Length > 0, "Status should not be empty.");
            Assert.True(
                status.StartsWith("Coins:", StringComparison.Ordinal) ||
                status.StartsWith("Start or continue", StringComparison.Ordinal),
                "Unexpected status text: " + status);

            string details = actions.ReadRunDetails();
            Assert.NotNull(details);
            Assert.True(details.Length > 0, "Run details should return a message outside a run.");
        }

        private static void SlotLuckCap()
        {
            GameActions actions = CreateActions();
            LuckModifierPatch.Reset();
            try
            {
                ExpectSuccess(
                    "maximum slot luck bonus",
                    () => actions.SetSlotLuckBonus(LuckModifierPatch.MaximumBonus));
                Assert.NearlyEqual(LuckModifierPatch.MaximumBonus, LuckModifierPatch.Bonus);

                ExpectFailure(
                    "slot luck bonus above the board cap",
                    () => actions.SetSlotLuckBonus(LuckModifierPatch.MaximumBonus + 0.1f));
                Assert.NearlyEqual(LuckModifierPatch.MaximumBonus, LuckModifierPatch.Bonus);

                ExpectFailure(
                    "old oversized slot luck bonus",
                    () => actions.SetSlotLuckBonus(100000f));

                LuckModifierPatch.SetBonus(1000f);
                Assert.NearlyEqual(LuckModifierPatch.MaximumBonus, LuckModifierPatch.Bonus);
            }
            finally
            {
                LuckModifierPatch.Reset();
            }
        }
    }
}
