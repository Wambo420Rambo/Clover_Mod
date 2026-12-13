using System.Collections.Generic;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Every name that crosses the Laniakea bridge between the CloverPit plugin and the CloverMod menu.
    /// This one file is compiled into both sides (the menu links it), and BridgeContractTests check that
    /// the menu's settings and the plugin's handlers use exactly these names.
    /// <para>Settings are the menu's nested page members ("Page.Member"), read with <c>link.Get</c>.
    /// Commands are presses the plugin handles with <c>link.On</c>. Live, catalog and art values are
    /// published by the plugin and read by the menu with <c>bridge.Value</c>.</para>
    /// </summary>
    internal static class BridgeContract
    {
        /// <summary>The bridge (pipe) name: <c>LaniakeaLink.Connect</c> and <c>menu.OpenBridge</c>.</summary>
        public const string BridgeName = "CloverPit";

        /// <summary>The game process the overlay follows.</summary>
        public const string TargetExe = "CloverPit.exe";

        /// <summary>The order the menu shows symbols in, and the suffix of their setting names.</summary>
        public static readonly string[] SymbolKeys = { "Lemon", "Cherry", "Clover", "Bell", "Diamond", "Coins", "Seven" };

        /// <summary>The order the menu shows patterns in, and the suffix of their setting names.</summary>
        public static readonly string[] PatternKeys =
        {
            "Horizontal3", "Horizontal4", "Horizontal5", "Vertical3", "Diagonal3", "Pyramid",
            "PyramidInverted", "Triangle", "TriangleInverted", "Eye", "Jackpot",
        };

        /// <summary>Modifier names in the order of the Charms tab's chips ("none" first).</summary>
        public static readonly string[] ModifierKeys =
        {
            "none", "symbolMultiplier", "patternMultiplier", "cloverTicket", "obsessive", "gambler", "speculative", "devious",
        };

        /// <summary>Settings: the menu's saved values, read by the plugin.</summary>
        internal static class Setting
        {
            // Currency
            public const string CurrencyCoins = "Currency.Coins";
            public const string CurrencyCoinExponent = "Currency.CoinExponent";
            public const string CurrencyTickets = "Currency.Tickets";

            // Multipliers
            public const string MultipliersPattern = "Multipliers.Pattern";
            public const string MultipliersPatternExponent = "Multipliers.PatternExponent";
            public const string MultipliersSymbol = "Multipliers.Symbol";
            public const string MultipliersSymbolExponent = "Multipliers.SymbolExponent";

            // Rates & 666
            public const string RatesInterest = "Rates.Interest";
            public const string RatesSixChance = "Rates.SixChance";
            public const string RatesRedButton = "Rates.RedButton";
            public const string RatesAscension = "Rates.Ascension";

            // Charms
            public const string CharmsSlots = "Charms.Slots";
            public const string CharmsRestocks = "Charms.Restocks";
            public const string CharmsSelected = "Charms.Selected";
            public const string CharmsModifier = "Charms.Modifier";

            // Memory cards
            public const string CardsEnabled = "Cards.Enabled";
            public const string CardsSelected = "Cards.Selected";
            public const string CardsUnlimited = "Cards.Unlimited";
            public const string CardsCopies = "Cards.Copies";
            public const string CardsWins = "Cards.Wins";

            // Symbols: "Symbols.ChanceLemon", "Symbols.LockLemon", "Symbols.ValueLemon", ...
            public const string SymbolsChancePrefix = "Symbols.Chance";
            public const string SymbolsLockPrefix = "Symbols.Lock";
            public const string SymbolsValuePrefix = "Symbols.Value";

            // Patterns: "Patterns.Horizontal3", ...
            public const string PatternsPrefix = "Patterns.";

            // Run
            public const string RunActivationLuck = "Run.ActivationLuck";
            public const string RunCharmLuck = "Run.CharmLuck";
            public const string RunStoreLuck = "Run.StoreLuck";
            public const string RunSlotLuck = "Run.SlotLuck";
            public const string RunDeadline = "Run.Deadline";
            public const string RunDeposit = "Run.Deposit";

            // Extras, General
            public const string ExtrasRounds = "Extras.Rounds";
            public const string ExtrasSpins = "Extras.Spins";
            public const string ExtrasAutoMode = "Extras.AutoMode";
            public const string ExtrasMenuKey = "Extras.MenuKey";
            public const string ExtrasFallbackKey = "Extras.FallbackKey";

            // Extras, Speed & QoL
            public const string ExtrasTransitionSpeed = "Extras.TransitionSpeed";
            public const string ExtrasGameSpeed = "Extras.GameSpeed";
            public const string ExtrasPauseWhileOpen = "Extras.PauseWhileOpen";
            public const string ExtrasSkipIntro = "Extras.SkipIntro";
            public const string ExtrasAutoCorpse = "Extras.AutoCorpse";
            public const string ExtrasSkipPackPunch = "Extras.SkipPackPunch";
            public const string ExtrasAutoFlipCards = "Extras.AutoFlipCards";
            public const string ExtrasFastPacks = "Extras.FastPacks";
            public const string ExtrasDisableTwitch = "Extras.DisableTwitch";
            public const string ExtrasPhaseSpeeds = "Extras.PhaseSpeeds";
            public const string ExtrasNormalSpeed = "Extras.NormalSpeed";
            public const string ExtrasGamblingSpeed = "Extras.GamblingSpeed";
            public const string ExtrasJackpotSpeed = "Extras.JackpotSpeed";
            public const string ExtrasCutsceneSpeed = "Extras.CutsceneSpeed";
            public const string ExtrasDiscardSpeed = "Extras.DiscardSpeed";

            public static string SymbolChance(string key) => SymbolsChancePrefix + key;

            public static string SymbolLock(string key) => SymbolsLockPrefix + key;

            public static string SymbolValue(string key) => SymbolsValuePrefix + key;

            public static string Pattern(string key) => PatternsPrefix + key;

            /// <summary>Every setting name, the per-symbol and per-pattern ones included.</summary>
            public static IEnumerable<string> All()
            {
                foreach (System.Reflection.FieldInfo field in typeof(Setting).GetFields())
                {
                    if (field.IsLiteral && field.FieldType == typeof(string) && !field.Name.EndsWith("Prefix"))
                    {
                        yield return field.GetRawConstantValue() as string ?? string.Empty;
                    }
                }

                foreach (string key in SymbolKeys)
                {
                    yield return SymbolChance(key);
                    yield return SymbolLock(key);
                    yield return SymbolValue(key);
                }

                foreach (string key in PatternKeys)
                {
                    yield return Pattern(key);
                }
            }
        }

        /// <summary>Commands: presses the plugin runs with <c>link.On</c>. Each one answers with a <see cref="Result"/>.</summary>
        internal static class Command
        {
            public const string Undo = "Undo";

            public const string AddCoins = "AddCoins";
            public const string AddCoinPower = "AddCoinPower";
            public const string AddTickets = "AddTickets";

            public const string AddPatternMultiplier = "AddPatternMultiplier";
            public const string AddPatternMultiplierPower = "AddPatternMultiplierPower";
            public const string AddSymbolMultiplier = "AddSymbolMultiplier";
            public const string AddSymbolMultiplierPower = "AddSymbolMultiplierPower";

            public const string SetInterest = "SetInterest";
            public const string SetSixMaximum = "SetSixMaximum";
            public const string SetSixChance = "SetSixChance";
            public const string SetRedButton = "SetRedButton";
            public const string SetAscension = "SetAscension";

            public const string AddCharmSlots = "AddCharmSlots";
            public const string SetCharmSlots = "SetCharmSlots";
            public const string UnlockAllCharms = "UnlockAllCharms";
            public const string EquipCorpsePieces = "EquipCorpsePieces";
            public const string SetFreeRestocks = "SetFreeRestocks";
            public const string RefreshCharms = "RefreshCharms";
            public const string UnlockCharm = "UnlockCharm";
            public const string EquipCharm = "EquipCharm";
            public const string PutCharmInDrawer = "PutCharmInDrawer";
            public const string UnlockDrawers = "UnlockDrawers";
            public const string RechargeCharm = "RechargeCharm";
            public const string RechargeAllCharms = "RechargeAllCharms";
            public const string SetCharmModifier = "SetCharmModifier";

            /// <summary>Two presses within 6 seconds: the first arms, the second discards.</summary>
            public const string DiscardCharm = "DiscardCharm";

            public const string SelectAllCards = "SelectAllCards";
            public const string ClearAllCards = "ClearAllCards";
            public const string ToggleCard = "ToggleCard";
            public const string SetCardCopies = "SetCardCopies";
            public const string SetCardWins = "SetCardWins";

            public const string LoadSymbolChances = "LoadSymbolChances";
            public const string ApplySymbolChances = "ApplySymbolChances";
            public const string LoadSymbolValues = "LoadSymbolValues";
            public const string ResetSymbolBonuses = "ResetSymbolBonuses";
            public const string ApplySymbolValues = "ApplySymbolValues";

            public const string AddPatternValues = "AddPatternValues";
            public const string AddPatternPowers = "AddPatternPowers";

            /// <summary>One pattern only: the prefix plus a <see cref="PatternKeys"/> entry, e.g. "AddPattern.Eye".</summary>
            public const string AddPatternPrefix = "AddPattern.";

            /// <summary>One pattern only, as 10^x: "AddPatternPower.Eye".</summary>
            public const string AddPatternPowerPrefix = "AddPatternPower.";

            public const string RefreshRun = "RefreshRun";
            public const string CopySeed = "CopySeed";
            public const string SetActivationLuck = "SetActivationLuck";
            public const string SetCharmLuck = "SetCharmLuck";
            public const string SetStoreLuck = "SetStoreLuck";
            public const string ApplySlotLuck = "ApplySlotLuck";
            public const string ResetSlotLuck = "ResetSlotLuck";
            public const string ReloadLuck = "ReloadLuck";
            public const string ClearTimedLuck = "ClearTimedLuck";

            /// <summary>Set, then CONFIRM within 6 seconds (two presses).</summary>
            public const string SetDeadline = "SetDeadline";

            /// <summary>Set, then CONFIRM within 6 seconds (two presses).</summary>
            public const string SetDeposit = "SetDeposit";

            public const string PresetNormal = "PresetNormal";
            public const string PresetLucky = "PresetLucky";
            public const string PresetLoadCustom = "PresetLoadCustom";
            public const string PresetSaveCustom = "PresetSaveCustom";
            public const string PhoneTransform = "PhoneTransform";
            public const string RingPhone = "RingPhone";
            public const string AddRounds = "AddRounds";
            public const string AddSpins = "AddSpins";

            /// <summary>Two presses within 6 seconds: the first arms, the second unlocks.</summary>
            public const string UnlockAchievements = "UnlockAchievements";

            /// <summary>Every command name.</summary>
            public static IEnumerable<string> All()
            {
                foreach (System.Reflection.FieldInfo field in typeof(Command).GetFields())
                {
                    if (field.IsLiteral && field.FieldType == typeof(string))
                    {
                        yield return field.GetRawConstantValue() as string ?? string.Empty;
                    }
                }
            }
        }

        /// <summary>Live values the plugin publishes about four times a second.</summary>
        internal static class Live
        {
            /// <summary>True while a run is loaded.</summary>
            public const string InRun = "Live.InRun";

            /// <summary>Coins as the game shows them ("4.81M"), a string because they are a BigInteger.</summary>
            public const string Coins = "Live.Coins";

            /// <summary>Clover tickets, as a string (a long).</summary>
            public const string Tickets = "Live.Tickets";

            public const string Spins = "Live.Spins";

            /// <summary>The status line exactly as the IMGUI menu shows it (or the "start a run" hint).</summary>
            public const string Status = "Live.Status";

            /// <summary>The multi-line text of the Run tab's "Current run" box.</summary>
            public const string RunDetails = "Live.RunDetails";

            public const string CharmSlots = "Live.CharmSlots";

            /// <summary>"2 / 4 unlocked, 1 in use", empty outside a run.</summary>
            public const string Drawers = "Live.Drawers";
            public const string CanUndo = "Live.CanUndo";
            public const string UndoDescription = "Live.UndoDescription";
            public const string Paused = "Live.Paused";
            public const string PrimaryCard = "Live.PrimaryCard";
            public const string SavedExtras = "Live.SavedExtras";
            public const string ActiveExtras = "Live.ActiveExtras";
            public const string LuckMaximum = "Live.LuckMaximum";
            public const string Version = "Live.Version";
        }

        /// <summary>Lists from the game, as JSON arrays.</summary>
        internal static class Catalog
        {
            /// <summary>[{"id","name","state","owned","equipped","drawer","unlocked","mod","modName","chargesUsed","chargesMax"}]</summary>
            public const string Charms = "Catalog.Charms";

            /// <summary>[{"id","name","desc","primary","on","dlc"}]</summary>
            public const string Cards = "Catalog.Cards";

            /// <summary>[{"id","key","name"}] in <see cref="SymbolKeys"/> order.</summary>
            public const string Symbols = "Catalog.Symbols";
        }

        /// <summary>Game art the plugin exported for the menu.</summary>
        internal static class Art
        {
            /// <summary>The folder with the exported PNGs and the game font.</summary>
            public const string Folder = "Art.Folder";

            /// <summary>JSON object: art key → file name in <see cref="Folder"/>.</summary>
            public const string Index = "Art.Index";

            public const string Logo = "logo";
            public const string CrtBorder = "crt";
            public const string Scanlines = "scanlines";
            public const string Check = "check";
            public const string Lock = "lock";
            public const string Button = "button";
            public const string Arrow = "arrow";
            public const string Coin = "coin";
            public const string Ticket = "ticket";
            public const string KeyM = "key.M";
            public const string KeyInsert = "key.Insert";
            public const string KeyEnd = "key.End";
            public const string Font = "font";

            /// <summary>"tab.Currency", ... one icon per page.</summary>
            public const string TabPrefix = "tab.";

            /// <summary>"mod.gambler", ... one icon per charm modifier.</summary>
            public const string ModifierPrefix = "mod.";

            /// <summary>"symbol.Lemon", ... one icon per symbol.</summary>
            public const string SymbolPrefix = "symbol.";

            /// <summary>"card.bigDebt", ... one picture per memory card.</summary>
            public const string CardPrefix = "card.";

            /// <summary>The page names, in sidebar order: the keys of the tab icons.</summary>
            public static readonly string[] Tabs =
            {
                "Currency", "Multipliers", "Rates", "Charms", "Cards", "Symbols", "Patterns", "Run", "Extras",
            };
        }

        /// <summary>
        /// The answer to a command or setting: JSON {"id":n,"cmd":"AddCoins","ok":true,"confirm":false,"msg":"..."}.
        /// id rises with every answer; cmd names what it answers; confirm=true means "click again within 6 seconds".
        /// </summary>
        public const string Result = "Result";
    }
}
