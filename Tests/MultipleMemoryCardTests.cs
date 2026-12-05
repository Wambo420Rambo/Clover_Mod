using System;
using System.Linq;
using System.Reflection;
using CloverMod.Core;

namespace CloverMod.Tests
{
    internal static class MultipleMemoryCardTests
    {
        private static readonly RunModifierScript.Identifier[] Cards =
            (RunModifierScript.Identifier[])Enum.GetValues(typeof(RunModifierScript.Identifier));

        internal static void Register(TestRunner runner)
        {
            runner.Add("6.1 valid card boundaries", ValidCardBoundaries);
            runner.Add("6.2 configuration parsing ignores junk", ConfigurationParsing);
            runner.Add("6.3 configured cards can be added and removed", AddAndRemove);
            runner.Add("6.4 select-all excludes unavailable Fusion cards", SelectAllSkipsUnavailableDlc);
            runner.Add("6.5 clear removes both configured and active cards", ClearSelection);
            runner.Add("6.6 current-card override is disabled without a run", OverrideWithoutRun);
            runner.Add("6.7 primary card is never an extra", PrimaryExcluded);
        }

        private static void Reset()
        {
            MultipleMemoryCards.ClearConfigured();
            MultipleMemoryCards.LoadConfigured(string.Empty);
        }

        private static RunModifierScript.Identifier FirstBaseCard()
        {
            foreach (RunModifierScript.Identifier identifier in Cards)
            {
                if (MultipleMemoryCards.IsValidCard(identifier) &&
                    (int)identifier < (int)RunModifierScript.Identifier.Fusion_ViciousCicle)
                {
                    return identifier;
                }
            }

            throw new InvalidOperationException("No base memory card was found.");
        }

        private static RunModifierScript.Identifier FirstFusionCard()
        {
            foreach (RunModifierScript.Identifier identifier in Cards)
            {
                if ((int)identifier >= (int)RunModifierScript.Identifier.Fusion_ViciousCicle &&
                    MultipleMemoryCards.IsValidCard(identifier))
                {
                    return identifier;
                }
            }

            throw new InvalidOperationException("No Fusion memory card was found.");
        }

        private static void ValidCardBoundaries()
        {
            Assert.False(MultipleMemoryCards.IsValidCard(RunModifierScript.Identifier.defaultModifier));
            Assert.False(MultipleMemoryCards.IsValidCard(RunModifierScript.Identifier.count));
            Assert.True(MultipleMemoryCards.IsValidCard(FirstBaseCard()));
        }

        private static void ConfigurationParsing()
        {
            Reset();
            MultipleMemoryCards.LoadConfigured("NotARealCard, anotherBadName");
            Assert.Equal(0, MultipleMemoryCards.ConfiguredCards.Count);

            string valid = FirstBaseCard().ToString();
            MultipleMemoryCards.LoadConfigured(valid + "," + valid + ", junk");
            Assert.Equal(1, MultipleMemoryCards.ConfiguredCards.Count);
            Assert.True(MultipleMemoryCards.IsConfigured(FirstBaseCard()));

            MultipleMemoryCards.LoadConfigured(string.Empty);
            Assert.Equal(0, MultipleMemoryCards.ConfiguredCards.Count);
        }

        private static void AddAndRemove()
        {
            Reset();
            RunModifierScript.Identifier baseCard = FirstBaseCard();
            Assert.True(MultipleMemoryCards.AddConfigured(baseCard));
            Assert.False(MultipleMemoryCards.AddConfigured(baseCard));
            Assert.True(MultipleMemoryCards.IsConfigured(baseCard));
            Assert.True(MultipleMemoryCards.RemoveConfigured(baseCard));
            Assert.False(MultipleMemoryCards.IsConfigured(baseCard));
        }

        private static void SelectAllSkipsUnavailableDlc()
        {
            Reset();
            MultipleMemoryCards.SelectAllConfigured();

            Assert.True(MultipleMemoryCards.ConfiguredCards.Count > 0);
            Assert.True(MultipleMemoryCards.ConfiguredCards.All(identifier =>
                (int)identifier < (int)RunModifierScript.Identifier.Fusion_ViciousCicle));
        }

        private static void ClearSelection()
        {
            Reset();
            MultipleMemoryCards.AddConfigured(FirstBaseCard());
            Assert.True(MultipleMemoryCards.ConfiguredCards.Count > 0);

            MultipleMemoryCards.ClearConfigured();
            Assert.Equal(0, MultipleMemoryCards.ConfiguredCards.Count);
            Assert.Equal(0, MultipleMemoryCards.ActiveRunCards.Count);

            MultipleMemoryCards.ClearConfigured();
            Assert.Equal(0, MultipleMemoryCards.ConfiguredCards.Count);
        }

        private static void OverrideWithoutRun()
        {
            Reset();
            RunModifierScript.Identifier card = FirstBaseCard();
            MultipleMemoryCards.AddConfigured(card);
            MultipleMemoryCards.CurrentCardOverride state =
                MultipleMemoryCards.OverrideCurrentCard(card);
            Assert.False(state.Changed);
        }

        private static void PrimaryExcluded()
        {
            Reset();
            RunModifierScript.Identifier card = FirstBaseCard();
            FieldInfo primaryField = typeof(MultipleMemoryCards).GetField(
                "primaryCard",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(primaryField, "MultipleMemoryCards.primaryCard was not found.");

            object previous = primaryField.GetValue(null);
            try
            {
                primaryField.SetValue(null, card);
                MultipleMemoryCards.LoadConfigured(card.ToString());
                Assert.True(MultipleMemoryCards.IsConfigured(card));
                Assert.False(MultipleMemoryCards.AddConfigured(card));

                MultipleMemoryCards.SelectAllConfigured();
                Assert.False(MultipleMemoryCards.IsConfigured(card));
            }
            finally
            {
                primaryField.SetValue(null, previous);
                Reset();
            }
        }
    }
}
