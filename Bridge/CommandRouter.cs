using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using CloverMod.Configuration;
using CloverMod.Core;
using CloverMod.Patches;
using Laniakea.Bridge;
using UnityEngine;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Runs the menu's button presses on the game. Every handler does what the matching IMGUI button does:
    /// it reads its input fields from the menu's settings, checks them here in the plugin (same messages, same
    /// ranges), calls <see cref="GameActions"/> and answers with a <see cref="BridgeContract.Result"/>.
    /// The two-press confirmations (discard, achievements, deadline, deposit) are kept here too.
    /// </summary>
    internal sealed class CommandRouter
    {
        private const float ConfirmSeconds = 6f;

        private static readonly SymbolScript.Kind[] SymbolKinds =
        {
            SymbolScript.Kind.lemon, SymbolScript.Kind.cherry, SymbolScript.Kind.clover, SymbolScript.Kind.bell,
            SymbolScript.Kind.diamond, SymbolScript.Kind.coins, SymbolScript.Kind.seven,
        };

        private static readonly PatternScript.Kind[] PatternKinds =
        {
            PatternScript.Kind.horizontal3, PatternScript.Kind.horizontal4, PatternScript.Kind.horizontal5,
            PatternScript.Kind.vertical3, PatternScript.Kind.diagonal3, PatternScript.Kind.pyramid,
            PatternScript.Kind.pyramidInverted, PatternScript.Kind.triangle, PatternScript.Kind.triangleInverted,
            PatternScript.Kind.eye, PatternScript.Kind.jackpot,
        };

        private readonly LaniakeaLink link;
        private readonly GameActions actions;
        private readonly ModConfig config;
        private readonly OverlayState state;
        private readonly LivePublisher publisher;
        private readonly SettingsSync sync;
        private readonly Dictionary<string, Action> handlers;
        private readonly List<IDisposable> registrations = new List<IDisposable>();

        private string discardArmedFor;
        private float discardUntil;
        private float achievementsUntil;
        private string runEditArmed;
        private float runEditUntil;

        public CommandRouter(
            LaniakeaLink link,
            GameActions actions,
            ModConfig config,
            OverlayState state,
            LivePublisher publisher,
            SettingsSync sync)
        {
            this.link = link;
            this.actions = actions;
            this.config = config;
            this.state = state;
            this.publisher = publisher;
            this.sync = sync;

            handlers = new Dictionary<string, Action>(StringComparer.Ordinal)
            {
                [BridgeContract.Command.Undo] = Undo,

                [BridgeContract.Command.AddCoins] = () => WithBigInteger(BridgeContract.Setting.CurrencyCoins, "Enter a whole-number coin amount.", actions.AddCoins),
                [BridgeContract.Command.AddCoinPower] = () => WithInt(BridgeContract.Setting.CurrencyCoinExponent, "Enter a whole-number exponent.", actions.AddCoinPower),
                [BridgeContract.Command.AddTickets] = () => WithLong(BridgeContract.Setting.CurrencyTickets, "Enter a whole-number ticket amount.", actions.AddCloverTickets),

                [BridgeContract.Command.AddPatternMultiplier] = () => WithBigInteger(BridgeContract.Setting.MultipliersPattern, "Enter a whole-number pattern multiplier.", actions.AddPatternMultiplier),
                [BridgeContract.Command.AddPatternMultiplierPower] = () => WithInt(BridgeContract.Setting.MultipliersPatternExponent, "Enter a whole-number exponent.", actions.AddPatternMultiplierPower),
                [BridgeContract.Command.AddSymbolMultiplier] = () => WithBigInteger(BridgeContract.Setting.MultipliersSymbol, "Enter a whole-number symbol multiplier.", actions.AddSymbolMultiplier),
                [BridgeContract.Command.AddSymbolMultiplierPower] = () => WithInt(BridgeContract.Setting.MultipliersSymbolExponent, "Enter a whole-number exponent.", actions.AddSymbolMultiplierPower),

                [BridgeContract.Command.SetInterest] = () => WithFloat(BridgeContract.Setting.RatesInterest, "Enter a valid interest rate.", actions.SetInterestRate),
                [BridgeContract.Command.SetSixMaximum] = () => WithFloat(BridgeContract.Setting.RatesSixChance, "Enter a valid percentage.", actions.SetSixMaxPercent),
                [BridgeContract.Command.SetSixChance] = () => WithFloat(BridgeContract.Setting.RatesSixChance, "Enter a valid percentage.", actions.SetSixChancePercent),
                [BridgeContract.Command.SetRedButton] = () => WithInt(BridgeContract.Setting.RatesRedButton, "Enter a whole-number multiplier.", actions.SetRedButtonMultiplier),
                [BridgeContract.Command.SetAscension] = () => WithInt(BridgeContract.Setting.RatesAscension, "Enter a whole-number ascension counter.", actions.SetAscensionCounter),

                [BridgeContract.Command.AddCharmSlots] = () => WithInt(BridgeContract.Setting.CharmsSlots, "Enter a whole-number slot count.", actions.AddCharmSlots),
                [BridgeContract.Command.SetCharmSlots] = () => WithInt(BridgeContract.Setting.CharmsSlots, "Enter a whole-number slot count.", actions.SetCharmSlots),
                [BridgeContract.Command.UnlockAllCharms] = () => CharmAction(actions.UnlockAllCharms()),
                [BridgeContract.Command.EquipCorpsePieces] = () => CharmAction(actions.EquipAllCorpsePieces()),
                [BridgeContract.Command.SetFreeRestocks] = () => WithLong(BridgeContract.Setting.CharmsRestocks, "Enter a whole-number restock count.", actions.SetFreeRestocks),
                [BridgeContract.Command.RefreshCharms] = RefreshCharms,
                [BridgeContract.Command.UnlockCharm] = () => WithCharm(id => CharmAction(actions.UnlockCharm(id))),
                [BridgeContract.Command.EquipCharm] = () => WithCharm(id => CharmAction(actions.EquipCharm(id))),
                [BridgeContract.Command.PutCharmInDrawer] = () => WithCharm(id => CharmAction(actions.PutCharmInDrawer(id))),
                [BridgeContract.Command.UnlockDrawers] = () => CharmAction(actions.UnlockDrawers()),
                [BridgeContract.Command.RechargeCharm] = () => WithCharm(id => CharmAction(actions.RechargeCharm(id))),
                [BridgeContract.Command.RechargeAllCharms] = () => CharmAction(actions.RechargeAllCharms()),
                [BridgeContract.Command.SetCharmModifier] = SetCharmModifier,
                [BridgeContract.Command.DiscardCharm] = DiscardCharm,

                [BridgeContract.Command.SelectAllCards] = SelectAllCards,
                [BridgeContract.Command.ClearAllCards] = ClearAllCards,
                [BridgeContract.Command.ToggleCard] = ToggleCard,
                [BridgeContract.Command.SetCardCopies] = () => WithInt(BridgeContract.Setting.CardsCopies, "Enter a whole-number owned-copy count.", actions.SetMemoryCardCounts),
                [BridgeContract.Command.SetCardWins] = () => WithInt(BridgeContract.Setting.CardsWins, "Enter a whole-number win count.", actions.SetMemoryCardWins),

                [BridgeContract.Command.LoadSymbolChances] = () => LoadSymbolChances(showStatus: true),
                [BridgeContract.Command.ApplySymbolChances] = () => Report(ApplySymbolChances(ReadSymbolChanceInputs())),
                [BridgeContract.Command.LoadSymbolValues] = () => LoadSymbolValues(showStatus: true),
                [BridgeContract.Command.ResetSymbolBonuses] = ResetSymbolBonuses,
                [BridgeContract.Command.ApplySymbolValues] = ApplySymbolValues,

                [BridgeContract.Command.AddPatternValues] = () => AddPatternValues(exponentMode: false),
                [BridgeContract.Command.AddPatternPowers] = () => AddPatternValues(exponentMode: true),

                [BridgeContract.Command.RefreshRun] = () => LoadRunEditorValues(showStatus: true),
                [BridgeContract.Command.CopySeed] = CopySeed,
                [BridgeContract.Command.SetActivationLuck] = () => SetLuck(BridgeContract.Setting.RunActivationLuck, actions.SetActivationLuck),
                [BridgeContract.Command.SetCharmLuck] = () => SetLuck(BridgeContract.Setting.RunCharmLuck, actions.SetPowerupLuck),
                [BridgeContract.Command.SetStoreLuck] = () => SetLuck(BridgeContract.Setting.RunStoreLuck, actions.SetStoreLuck),
                [BridgeContract.Command.ApplySlotLuck] = ApplySlotLuck,
                [BridgeContract.Command.ResetSlotLuck] = ResetSlotLuck,
                [BridgeContract.Command.ReloadLuck] = () => LoadRunEditorValues(showStatus: true),
                [BridgeContract.Command.ClearTimedLuck] = () => Report(actions.ResetTemporaryLuck()),
                [BridgeContract.Command.SetDeadline] = () => ConfirmRunEdit(BridgeContract.Command.SetDeadline),
                [BridgeContract.Command.SetDeposit] = () => ConfirmRunEdit(BridgeContract.Command.SetDeposit),

                [BridgeContract.Command.PresetNormal] = PresetNormal,
                [BridgeContract.Command.PresetLucky] = PresetLucky,
                [BridgeContract.Command.PresetLoadCustom] = PresetLoadCustom,
                [BridgeContract.Command.PresetSaveCustom] = PresetSaveCustom,
                [BridgeContract.Command.PhoneTransform] = () => Report(actions.TriggerPhoneTransformation()),
                [BridgeContract.Command.RingPhone] = () => Report(actions.TriggerPhoneRing()),
                [BridgeContract.Command.AddRounds] = () => WithInt(BridgeContract.Setting.ExtrasRounds, "Enter a whole-number round count.", actions.AddExtraRounds),
                [BridgeContract.Command.AddSpins] = () => WithInt(BridgeContract.Setting.ExtrasSpins, "Enter a whole-number spin count.", actions.AddExtraSpins),
                [BridgeContract.Command.UnlockAchievements] = UnlockAchievements,
            };

            // One pattern at a time: every Patterns row has its own Add and 10^x.
            foreach (PatternScript.Kind kind in PatternKinds)
            {
                PatternScript.Kind only = kind;
                handlers[BridgeContract.Command.AddPatternPrefix + Key(kind)] = () => AddPatternValues(false, only);
                handlers[BridgeContract.Command.AddPatternPowerPrefix + Key(kind)] = () => AddPatternValues(true, only);
            }
        }

        /// <summary>The command names this router answers (for the contract tests).</summary>
        internal IEnumerable<string> HandledCommands => handlers.Keys;

        /// <summary>The command being run right now: its answer carries this name.</summary>
        private string Current { get; set; }

        public void Register()
        {
            foreach (KeyValuePair<string, Action> handler in handlers)
            {
                string name = handler.Key;
                Action action = handler.Value;
                registrations.Add(link.On(name, () => Run(name, action)));
            }
        }

        public void Dispose()
        {
            foreach (IDisposable registration in registrations)
            {
                registration.Dispose();
            }

            registrations.Clear();
        }

        /// <summary>The overlay opened or closed: forget armed confirmations, like the IMGUI menu.</summary>
        public void ResetConfirmations()
        {
            discardArmedFor = null;
            achievementsUntil = 0f;
            runEditArmed = null;
        }

        /// <summary>The overlay opened: fill its fields from the game, like the IMGUI menu does on open.</summary>
        public void LoadInputs()
        {
            Current = string.Empty;
            sync.PushSpeeds();
            LoadSymbolChances(showStatus: false);
            LoadSymbolValues(showStatus: false);
            LoadRunEditorValues(showStatus: false);
            publisher.InvalidateCatalogs();
        }

        private void Run(string name, Action action)
        {
            Current = name;
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Report(ActionResult.Failure($"Action failed: {exception.Message}"));
            }
            finally
            {
                Current = null;
            }
        }

        // ---- helpers -------------------------------------------------------------------------------------

        private string Text(string name) => link.Get(name, string.Empty) ?? string.Empty;

        private void Report(ActionResult result, bool confirm = false) => publisher.Report(Current, result, confirm);

        private void Invalid(string message) => Report(ActionResult.Failure(message));

        private void WithBigInteger(string setting, string invalid, Func<BigInteger, ActionResult> action)
        {
            if (InputParsing.TryParseBigInteger(Text(setting), out BigInteger value))
            {
                Report(action(value));
            }
            else
            {
                Invalid(invalid);
            }
        }

        private void WithInt(string setting, string invalid, Func<int, ActionResult> action)
        {
            if (InputParsing.TryParseInt(Text(setting), out int value))
            {
                Report(action(value));
            }
            else
            {
                Invalid(invalid);
            }
        }

        private void WithLong(string setting, string invalid, Func<long, ActionResult> action)
        {
            if (InputParsing.TryParseLong(Text(setting), out long value))
            {
                Report(action(value));
            }
            else
            {
                Invalid(invalid);
            }
        }

        private void WithFloat(string setting, string invalid, Func<float, ActionResult> action)
        {
            if (InputParsing.TryParseFloat(Text(setting), out float value))
            {
                Report(action(value));
            }
            else
            {
                Invalid(invalid);
            }
        }

        // ---- undo ----------------------------------------------------------------------------------------

        private void Undo()
        {
            Report(actions.UndoLastChange());
            sync.PushSpeeds();
            LoadSymbolChances(showStatus: false);
            LoadSymbolValues(showStatus: false);
            LoadRunEditorValues(showStatus: false);
            publisher.InvalidateCatalogs();
        }

        // ---- charms --------------------------------------------------------------------------------------

        private bool TryGetSelectedCharm(out PowerupScript.Identifier identifier)
        {
            identifier = default;
            string text = Text(BridgeContract.Setting.CharmsSelected);
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            try
            {
                identifier = (PowerupScript.Identifier)Enum.Parse(typeof(PowerupScript.Identifier), text, false);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void WithCharm(Action<PowerupScript.Identifier> action)
        {
            if (TryGetSelectedCharm(out PowerupScript.Identifier identifier))
            {
                action(identifier);
            }
            else
            {
                Invalid("Choose a charm above to unlock, equip, recharge, or change its modifier.");
            }
        }

        private void CharmAction(ActionResult result)
        {
            Report(result);
            if (result.Succeeded)
            {
                publisher.InvalidateCatalogs();
            }
        }

        private void RefreshCharms()
        {
            try
            {
                IReadOnlyList<CharmInfo> infos = actions.ReadCharmInfos();
                int owned = infos.Count(info => info.Owned);
                publisher.InvalidateCatalogs();
                Report(ActionResult.Success($"Charm list refreshed: {owned} owned, {infos.Count} known."));
            }
            catch (Exception exception)
            {
                Invalid($"Could not load charms: {exception.Message}");
            }
        }

        private void SetCharmModifier()
        {
            WithCharm(identifier =>
            {
                PowerupScript.Modifier modifier;
                try
                {
                    modifier = (PowerupScript.Modifier)Enum.Parse(typeof(PowerupScript.Modifier), Text(BridgeContract.Setting.CharmsModifier), false);
                }
                catch
                {
                    Invalid("Choose a modifier for the selected charm.");
                    return;
                }

                CharmAction(actions.SetCharmModifier(identifier, modifier));
            });
        }

        private void DiscardCharm()
        {
            WithCharm(identifier =>
            {
                string id = identifier.ToString();
                if (discardArmedFor == id && Time.realtimeSinceStartup <= discardUntil)
                {
                    discardArmedFor = null;
                    CharmAction(actions.DiscardCharm(identifier));
                    return;
                }

                discardArmedFor = id;
                discardUntil = Time.realtimeSinceStartup + ConfirmSeconds;
                Report(ActionResult.Failure("Discard armed for 6 seconds. Click again to confirm; this cannot be undone."), confirm: true);
            });
        }

        // ---- memory cards --------------------------------------------------------------------------------

        private void SelectAllCards()
        {
            MultipleMemoryCards.SelectAllConfigured();
            publisher.InvalidateCatalogs();
            Report(ActionResult.Success("Selected every available memory card as an extra."));
        }

        private void ClearAllCards()
        {
            MultipleMemoryCards.ClearConfigured();
            publisher.InvalidateCatalogs();
            Report(ActionResult.Success("Cleared the extra memory-card selection."));
        }

        private void ToggleCard()
        {
            RunModifierScript.Identifier identifier;
            try
            {
                identifier = (RunModifierScript.Identifier)Enum.Parse(
                    typeof(RunModifierScript.Identifier),
                    Text(BridgeContract.Setting.CardsSelected),
                    false);
            }
            catch
            {
                Invalid("Choose a memory card first.");
                return;
            }

            if (!MultipleMemoryCards.IsValidCard(identifier))
            {
                Invalid("Choose a memory card first.");
                return;
            }

            string name = publisher.CardName(identifier);
            if (MultipleMemoryCards.PrimaryCard == identifier)
            {
                Invalid($"{name} is the primary card for this run. It is locked.");
                return;
            }

            if (MultipleMemoryCards.IsConfigured(identifier))
            {
                MultipleMemoryCards.RemoveConfigured(identifier);
                Report(ActionResult.Success($"Turned off extra card: {name}."));
            }
            else
            {
                bool added = MultipleMemoryCards.AddConfigured(identifier);
                Report(added
                    ? ActionResult.Success($"Turned on extra card: {name}.")
                    : ActionResult.Failure($"Could not turn on additional card: {name} (Fusion DLC or game version unavailable)."));
            }

            publisher.InvalidateCatalogs();
        }

        // ---- symbols -------------------------------------------------------------------------------------

        private static string Key(SymbolScript.Kind kind)
        {
            string text = kind.ToString();
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string Key(PatternScript.Kind kind)
        {
            string text = kind.ToString();
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private Dictionary<SymbolScript.Kind, string> ReadSymbolChanceInputs()
        {
            Dictionary<SymbolScript.Kind, string> inputs = new Dictionary<SymbolScript.Kind, string>();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                inputs[kind] = Text(BridgeContract.Setting.SymbolChance(Key(kind)));
            }

            return inputs;
        }

        private void LoadSymbolChances(bool showStatus)
        {
            try
            {
                Dictionary<SymbolScript.Kind, float> current = new Dictionary<SymbolScript.Kind, float>();
                float total = 0f;
                foreach (SymbolScript.Kind kind in SymbolKinds)
                {
                    float value = Mathf.Max(0f, GameplayData.Symbol_Chance_Get(kind, false, false));
                    current[kind] = value;
                    total += value;
                }

                if (total <= 0f)
                {
                    if (showStatus)
                    {
                        Invalid("Current symbol chances could not be loaded.");
                    }

                    return;
                }

                float allocated = 0f;
                for (int index = 0; index < SymbolKinds.Length; index++)
                {
                    SymbolScript.Kind kind = SymbolKinds[index];
                    float percentage = index == SymbolKinds.Length - 1
                        ? 100f - allocated
                        : current[kind] * 100f / total;
                    string text = InputParsing.FormatSymbolChance(percentage);
                    sync.Push(BridgeContract.Setting.SymbolChance(Key(kind)), text);
                    if (InputParsing.TryParseFloat(text, out float displayed))
                    {
                        allocated += displayed;
                    }
                }

                if (showStatus)
                {
                    Report(ActionResult.Success("Loaded current chances and adjusted them to total 100."));
                }
            }
            catch (Exception exception)
            {
                if (showStatus)
                {
                    Invalid($"Could not load symbol chances: {exception.Message}");
                }
            }
        }

        private ActionResult ApplySymbolChances(IReadOnlyDictionary<SymbolScript.Kind, string> inputs)
        {
            Dictionary<SymbolScript.Kind, float> values = new Dictionary<SymbolScript.Kind, float>();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (!InputParsing.TryParseFloat(inputs[kind], out float value))
                {
                    return ActionResult.Failure($"Enter a valid chance for {InputParsing.DisplayName(kind.ToString())}.");
                }

                values[kind] = value;
            }

            return actions.SetSymbolChances(values);
        }

        private void LoadSymbolValues(bool showStatus)
        {
            try
            {
                foreach (SymbolScript.Kind kind in SymbolKinds)
                {
                    sync.Push(
                        BridgeContract.Setting.SymbolValue(Key(kind)),
                        actions.ReadSymbolCoinValue(kind).ToString(CultureInfo.InvariantCulture));
                }

                if (showStatus)
                {
                    Report(ActionResult.Success("Loaded current symbol coin values."));
                }
            }
            catch (Exception exception)
            {
                if (showStatus)
                {
                    Invalid($"Could not load symbol coin values: {exception.Message}");
                }
            }
        }

        private void ResetSymbolBonuses()
        {
            Report(actions.ResetSymbolCoinBonuses(SymbolKinds));
            LoadSymbolValues(showStatus: false);
        }

        private void ApplySymbolValues()
        {
            Dictionary<SymbolScript.Kind, BigInteger> values = new Dictionary<SymbolScript.Kind, BigInteger>();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (!InputParsing.TryParseBigInteger(Text(BridgeContract.Setting.SymbolValue(Key(kind))), out BigInteger value) ||
                    value < BigInteger.Zero)
                {
                    Invalid($"Enter a whole-number coin value of zero or greater for {InputParsing.DisplayName(kind.ToString())}.");
                    return;
                }

                values[kind] = value;
            }

            ActionResult result = actions.SetSymbolCoinValues(values);
            Report(result);
            if (result.Succeeded)
            {
                LoadSymbolValues(showStatus: false);
            }
        }

        // ---- patterns ------------------------------------------------------------------------------------

        private void AddPatternValues(bool exponentMode, PatternScript.Kind? only = null)
        {
            Dictionary<PatternScript.Kind, double> values = new Dictionary<PatternScript.Kind, double>();
            foreach (PatternScript.Kind kind in PatternKinds)
            {
                if (only.HasValue && kind != only.Value)
                {
                    continue;
                }

                if (!InputParsing.TryParseDouble(Text(BridgeContract.Setting.Pattern(Key(kind))), out double value))
                {
                    Invalid($"Enter a valid value for {InputParsing.PatternDisplayName(kind)}.");
                    return;
                }

                values[kind] = value;
            }

            Report(actions.AddPatternValues(values, exponentMode));
        }

        // ---- run -----------------------------------------------------------------------------------------

        private void CopySeed()
        {
            string seed = actions.ReadSeed();
            if (string.IsNullOrEmpty(seed))
            {
                Invalid("No active run seed is available.");
                return;
            }

            GUIUtility.systemCopyBuffer = seed;
            Report(ActionResult.Success($"Copied seed {seed}."));
        }

        private void LoadRunEditorValues(bool showStatus)
        {
            bool loaded = false;
            if (actions.TryReadLuckValues(out float activation, out float powerup, out float store))
            {
                sync.Push(BridgeContract.Setting.RunActivationLuck, activation.ToString("0.###", CultureInfo.InvariantCulture));
                sync.Push(BridgeContract.Setting.RunCharmLuck, powerup.ToString("0.###", CultureInfo.InvariantCulture));
                sync.Push(BridgeContract.Setting.RunStoreLuck, store.ToString("0.###", CultureInfo.InvariantCulture));
                loaded = true;
            }

            if (actions.TryReadSlotLuckBonus(out float slotLuckBonus))
            {
                sync.Push(BridgeContract.Setting.RunSlotLuck, slotLuckBonus.ToString("0.###", CultureInfo.InvariantCulture));
            }

            if (actions.TryReadRunEditorValues(out BigInteger debtIndex, out BigInteger deposit))
            {
                sync.Push(BridgeContract.Setting.RunDeadline, debtIndex.ToString(CultureInfo.InvariantCulture));
                sync.Push(BridgeContract.Setting.RunDeposit, deposit.ToString(CultureInfo.InvariantCulture));
                loaded = true;
            }

            if (showStatus)
            {
                Report(loaded
                    ? ActionResult.Success("Reloaded run and luck values.")
                    : ActionResult.Failure("No active run data could be loaded."));
            }
        }

        private void SetLuck(string setting, Func<float, ActionResult> setter)
        {
            if (!InputParsing.TryParseFloat(Text(setting), out float value))
            {
                Invalid("Enter a valid luck value.");
                return;
            }

            ActionResult result = setter(value);
            Report(result);
            if (result.Succeeded)
            {
                LoadRunEditorValues(showStatus: false);
            }
        }

        private void ApplySlotLuck()
        {
            if (!InputParsing.TryParseFloat(Text(BridgeContract.Setting.RunSlotLuck), out float value))
            {
                Invalid($"Enter a slot luck bonus between 0 and {LuckModifierPatch.MaximumBonus:0}.");
                return;
            }

            ActionResult result = actions.SetSlotLuckBonus(value);
            Report(result);
            if (result.Succeeded)
            {
                sync.Push(BridgeContract.Setting.RunSlotLuck, value.ToString("0.###", CultureInfo.InvariantCulture));
            }
        }

        private void ResetSlotLuck()
        {
            ActionResult result = actions.ResetSlotLuckBonus();
            Report(result);
            if (result.Succeeded)
            {
                sync.Push(BridgeContract.Setting.RunSlotLuck, "0");
            }
        }

        private void ConfirmRunEdit(string command)
        {
            if (runEditArmed != command || Time.realtimeSinceStartup > runEditUntil)
            {
                runEditArmed = command;
                runEditUntil = Time.realtimeSinceStartup + ConfirmSeconds;
                Report(ActionResult.Success("Click CONFIRM again within 6 seconds to apply this change."), confirm: true);
                return;
            }

            runEditArmed = null;
            bool deadline = command == BridgeContract.Command.SetDeadline;
            string input = Text(deadline ? BridgeContract.Setting.RunDeadline : BridgeContract.Setting.RunDeposit);
            if (!InputParsing.TryParseBigInteger(input, out BigInteger value))
            {
                Invalid("Enter a whole number (0 or greater).");
                return;
            }

            ActionResult result = deadline ? actions.SetDeadlineLevel(value) : actions.SetDeposit(value);
            Report(result);
            if (result.Succeeded)
            {
                LoadRunEditorValues(showStatus: false);
            }
        }

        // ---- extras --------------------------------------------------------------------------------------

        private void SetAutoMode(bool on)
        {
            sync.SetAutoMode(on);
            sync.Push(BridgeContract.Setting.ExtrasAutoMode, on);
        }

        private void SetGameSpeed(float speed)
        {
            ActionResult result = state.SetGameSpeed(speed);
            if (result.Succeeded)
            {
                sync.Push(BridgeContract.Setting.ExtrasGameSpeed, state.TargetGameSpeed);
            }
        }

        private ActionResult ApplyTransitionSpeed(int speed)
        {
            ActionResult result = actions.SetTransitionSpeed(speed);
            if (result.Succeeded)
            {
                sync.Push(BridgeContract.Setting.ExtrasTransitionSpeed, speed);
            }

            return result;
        }

        private void UnlockAllChanceLocks()
        {
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                sync.Push(BridgeContract.Setting.SymbolLock(Key(kind)), false);
            }
        }

        private void PresetNormal()
        {
            SetAutoMode(false);
            SetGameSpeed(1f);
            ActionResult transition = ApplyTransitionSpeed(1);
            if (!transition.Succeeded)
            {
                Report(transition);
                return;
            }

            UnlockAllChanceLocks();
            LoadSymbolChances(showStatus: false);
            Report(ActionResult.Success("Normal preset applied: 1x speed, normal animations, Auto off."));
        }

        private void PresetLucky()
        {
            SetAutoMode(false);
            SetGameSpeed(1f);
            ActionResult transition = ApplyTransitionSpeed(1);
            if (!transition.Succeeded)
            {
                Report(transition);
                return;
            }

            Dictionary<SymbolScript.Kind, string> chances = new Dictionary<SymbolScript.Kind, string>();
            UnlockAllChanceLocks();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                chances[kind] = kind == SymbolScript.Kind.seven ? "40" : "10";
                sync.Push(BridgeContract.Setting.SymbolChance(Key(kind)), chances[kind]);
            }

            ActionResult applied = ApplySymbolChances(chances);
            if (!applied.Succeeded)
            {
                Report(applied);
                return;
            }

            ActionResult luck = actions.SetActivationLuck(10f);
            if (!luck.Succeeded)
            {
                Report(luck);
                return;
            }

            LoadRunEditorValues(showStatus: false);
            Report(ActionResult.Success("Lucky preset applied: Seven 40%, every other symbol 10%, activation luck 10."));
        }

        private void PresetSaveCustom()
        {
            string[] chances = new string[SymbolKinds.Length];
            string[] locks = new string[SymbolKinds.Length];
            for (int index = 0; index < SymbolKinds.Length; index++)
            {
                string key = Key(SymbolKinds[index]);
                chances[index] = Text(BridgeContract.Setting.SymbolChance(key));
                locks[index] = link.Get(BridgeContract.Setting.SymbolLock(key), false) ? "1" : "0";
            }

            int transition = Panik.Data.SettingsData.inst != null
                ? Mathf.Clamp(AnimationSpeedSafetyPatch.GetRequestedSpeed(), 1, 20)
                : Mathf.Clamp(link.Get(BridgeContract.Setting.ExtrasTransitionSpeed, 1), 1, 20);

            config.CustomPreset.Value = string.Join(";", new[]
            {
                "v1",
                "game=" + state.TargetGameSpeed.ToString("0.###", CultureInfo.InvariantCulture),
                "transition=" + transition.ToString(CultureInfo.InvariantCulture),
                "auto=" + (config.AutoSlotMode.Value ? "1" : "0"),
                "chances=" + string.Join(",", chances),
                "locks=" + string.Join(",", locks),
            });
            Report(ActionResult.Success("Saved the current settings as the custom preset."));
        }

        private void PresetLoadCustom()
        {
            string preset = config.CustomPreset.Value;
            if (string.IsNullOrWhiteSpace(preset))
            {
                Invalid("No custom preset has been saved yet.");
                return;
            }

            try
            {
                Dictionary<string, string> fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string part in preset.Split(';'))
                {
                    int separator = part.IndexOf('=');
                    if (separator > 0)
                    {
                        fields[part.Substring(0, separator)] = part.Substring(separator + 1);
                    }
                }

                if (!fields.TryGetValue("game", out string gameText) || !InputParsing.TryParseFloat(gameText, out float game) ||
                    !fields.TryGetValue("transition", out string transitionText) || !InputParsing.TryParseInt(transitionText, out int animation) ||
                    !fields.TryGetValue("chances", out string chanceText) ||
                    !fields.TryGetValue("locks", out string lockText))
                {
                    throw new FormatException("Required preset values are missing.");
                }

                string[] chances = chanceText.Split(',');
                string[] locks = lockText.Split(',');
                if (chances.Length != SymbolKinds.Length || locks.Length != SymbolKinds.Length)
                {
                    throw new FormatException("The symbol list does not match this game version.");
                }

                SetGameSpeed(game);
                ApplyTransitionSpeed(Mathf.Clamp(animation, 1, 20));
                bool auto = fields.TryGetValue("auto", out string autoText) && autoText == "1";
                config.AutoSlotMode.Value = auto;
                sync.Push(BridgeContract.Setting.ExtrasAutoMode, auto);

                Dictionary<SymbolScript.Kind, string> inputs = new Dictionary<SymbolScript.Kind, string>();
                float chanceTotal = 0f;
                for (int index = 0; index < SymbolKinds.Length; index++)
                {
                    if (!InputParsing.TryParseFloat(chances[index], out float chance) || chance < 0f || chance > 100f)
                    {
                        throw new FormatException("A saved symbol chance is invalid.");
                    }

                    string key = Key(SymbolKinds[index]);
                    inputs[SymbolKinds[index]] = InputParsing.FormatSymbolChance(chance);
                    sync.Push(BridgeContract.Setting.SymbolChance(key), inputs[SymbolKinds[index]]);
                    sync.Push(BridgeContract.Setting.SymbolLock(key), locks[index] == "1");
                    chanceTotal += chance;
                }

                if (Math.Abs(chanceTotal - 100f) > 0.05f)
                {
                    throw new FormatException($"Saved symbol chances total {chanceTotal:0.###} instead of 100.");
                }

                ActionResult applied = ApplySymbolChances(inputs);
                if (!applied.Succeeded)
                {
                    Report(applied);
                    return;
                }

                if (!config.AutoSlotMode.Value)
                {
                    SlotMachineAutoPatch.StopAutoMode();
                }

                Report(ActionResult.Success("Custom preset loaded and applied."));
            }
            catch (Exception exception)
            {
                Invalid($"Could not load custom preset: {exception.Message}");
            }
        }

        private void UnlockAchievements()
        {
            if (Time.realtimeSinceStartup <= achievementsUntil)
            {
                achievementsUntil = 0f;
                Report(actions.UnlockAllAchievements());
                return;
            }

            achievementsUntil = Time.realtimeSinceStartup + ConfirmSeconds;
            Report(ActionResult.Failure("Achievement unlock armed for 6 seconds. Click again to confirm."), confirm: true);
        }
    }
}
