using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using BepInEx.Logging;
using CloverMod.Configuration;
using CloverMod.Core;
using CloverMod.Patches;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace CloverMod.UI
{
    internal sealed class CloverMenu : IDisposable
    {
        private const string CursorDisableReason = "CloverMod.Menu";

        private static readonly Regex TextMeshProSpriteTag = new(
            "<sprite[^>]*name=\"([^\"]+)\"[^>]*>",
            RegexOptions.IgnoreCase);

        private static readonly string[] Tabs =
        [
            "Currency",
            "Multipliers",
            "Rates & 666",
            "Charms",
            "Memory Cards",
            "Symbols",
            "Patterns",
            "Run",
            "Extras"
        ];

        private static readonly SymbolScript.Kind[] SymbolKinds =
        [
            SymbolScript.Kind.lemon,
            SymbolScript.Kind.cherry,
            SymbolScript.Kind.clover,
            SymbolScript.Kind.bell,
            SymbolScript.Kind.diamond,
            SymbolScript.Kind.coins,
            SymbolScript.Kind.seven
        ];

        private static readonly PatternScript.Kind[] PatternKinds =
        [
            PatternScript.Kind.horizontal3,
            PatternScript.Kind.horizontal4,
            PatternScript.Kind.horizontal5,
            PatternScript.Kind.vertical3,
            PatternScript.Kind.diagonal3,
            PatternScript.Kind.pyramid,
            PatternScript.Kind.pyramidInverted,
            PatternScript.Kind.triangle,
            PatternScript.Kind.triangleInverted,
            PatternScript.Kind.eye,
            PatternScript.Kind.jackpot
        ];

        private static readonly PowerupScript.Modifier[] CharmModifiers =
        [
            PowerupScript.Modifier.none,
            PowerupScript.Modifier.symbolMultiplier,
            PowerupScript.Modifier.patternMultiplier,
            PowerupScript.Modifier.cloverTicket,
            PowerupScript.Modifier.obsessive,
            PowerupScript.Modifier.gambler,
            PowerupScript.Modifier.speculative,
            PowerupScript.Modifier.devious
        ];

        private static readonly string[] CharmModifierNames = BuildCharmModifierNames();

        private static readonly RunModifierScript.Identifier[] MemoryCardIdentifiers =
            (RunModifierScript.Identifier[])Enum.GetValues(typeof(RunModifierScript.Identifier));

        private static readonly KeyCode[] AllKeyCodes =
            (KeyCode[])Enum.GetValues(typeof(KeyCode));

        private static readonly int[] TransitionSpeeds = [1, 2, 5, 10, 20];

        private static readonly float[] GameSpeeds = [0.5f, 1f, 2f, 4f];

        private static readonly Dictionary<PowerupScript.Identifier, string> CharmNameCache =
            new();

        private readonly GameActions actions;
        private readonly ModConfig config;
        private readonly ManualLogSource log;
        private readonly Dictionary<SymbolScript.Kind, string> symbolChanceInputs;
        private readonly Dictionary<SymbolScript.Kind, bool> symbolChanceLocks;
        private readonly Dictionary<SymbolScript.Kind, string> symbolValueInputs;
        private readonly Dictionary<PatternScript.Kind, string> patternValueInputs;
        private readonly List<CharmInfo> charmInfos = [];
        private readonly List<Texture2D> textures = [];
        private readonly Dictionary<RunModifierScript.Identifier, string> memoryCardNames = new();
        private readonly Dictionary<RunModifierScript.Identifier, string> memoryCardDescriptions = new();

        private int statusFrame = -1;
        private string cachedStatus;
        private int runDetailsFrame = -1;
        private string cachedRunDetails;
        private int charmSlotsFrame = -1;
        private string cachedCharmSlots;
        private int memoryCardCacheFrame = -1;

        private GUIStyle panelStyle;
        private GUIStyle headerStyle;
        private GUIStyle sectionStyle;
        private GUIStyle labelStyle;
        private GUIStyle mutedStyle;
        private GUIStyle warningStyle;
        private GUIStyle dangerStyle;
        private GUIStyle buttonStyle;
        private GUIStyle primaryButtonStyle;
        private GUIStyle tabStyle;
        private GUIStyle textFieldStyle;
        private GUIStyle statusStyle;
        private GUIStyle sliderStyle;
        private GUIStyle sliderThumbStyle;
        private Texture2D overlayTexture;
        private bool stylesReady;

        private bool isOpen;
        private RebindTarget rebindTarget;
        private int activeTab;
        private Vector2 scrollPosition;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        private float previousTimeScale = 1f;
        private float targetGameSpeed = 1f;
        private bool gameSpeedChanged;
        private int transitionSpeed = 1;

        private string statusMessage = "Ready.";
        private bool statusSucceeded = true;
        private bool achievementConfirmationArmed;
        private float achievementConfirmationUntil;
        private bool discardConfirmationArmed;
        private float discardConfirmationUntil;
        private RunEditTarget runEditConfirmation;
        private float runEditConfirmationUntil;
        private PowerupScript.Identifier? selectedCharm;
        private string charmSearch = string.Empty;
        private bool charmOwnedOnly = true;
        private RunModifierScript.Identifier? selectedMemoryCard;
        private string memoryCardSearch = string.Empty;

        private string coinsInput = "1000";
        private string coinExponentInput = "10";
        private string ticketsInput = "100";
        private string patternMultiplierInput = "1";
        private string patternMultiplierExponentInput = "10";
        private string symbolMultiplierInput = "1";
        private string symbolMultiplierExponentInput = "10";
        private string interestInput = "1";
        private string sixChanceInput = "30";
        private string redButtonInput = "1";
        private string ascensionInput = "10";
        private string charmSlotsInput = "1";
        private string restocksInput = "25";
        private string memoryCardsInput = "999";
        private string memoryWinsInput = "10";
        private string extraRoundsInput = "2";
        private string extraSpinsInput = "2";
        private string activationLuckInput = "0";
        private string powerupLuckInput = "0";
        private string storeLuckInput = "0";
        private string slotLuckBonusInput = "0";
        private string debtIndexInput = "0";
        private string depositInput = "0";

        public CloverMenu(GameActions actions, ModConfig config, ManualLogSource log)
        {
            this.actions = actions;
            this.config = config;
            this.log = log;
            symbolChanceInputs = new()
            {
                [SymbolScript.Kind.lemon] = "20",
                [SymbolScript.Kind.cherry] = "20",
                [SymbolScript.Kind.clover] = "20",
                [SymbolScript.Kind.bell] = "10",
                [SymbolScript.Kind.diamond] = "10",
                [SymbolScript.Kind.coins] = "10",
                [SymbolScript.Kind.seven] = "10",
            };

            symbolChanceLocks = new();
            symbolValueInputs = new();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                symbolChanceLocks[kind] = false;
                symbolValueInputs[kind] = "0";
            }

            patternValueInputs = new();
            foreach (PatternScript.Kind kind in PatternKinds)
            {
                patternValueInputs[kind] = "1";
            }
        }

        public bool IsOpen => isOpen;

        public bool IsRebinding => rebindTarget != RebindTarget.None;

        public void Toggle()
        {
            if (isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            if (isOpen)
            {
                return;
            }

            ResetPendingConfirmations();
            InvalidateReadoutCaches();
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            previousTimeScale = Time.timeScale;
            targetGameSpeed = previousTimeScale > 0f ? previousTimeScale : 1f;
            gameSpeedChanged = false;

            if (Panik.Data.SettingsData.inst != null)
            {
                transitionSpeed = Mathf.Clamp(AnimationSpeedSafetyPatch.GetRequestedSpeed(), 1, 20);
            }

            LoadCurrentSymbolChances(showStatus: false);
            LoadCurrentSymbolValues(showStatus: false);
            LoadRunEditorValues(showStatus: false);
            RefreshCharmBrowser(showStatus: false);

            isOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (config.PauseWhileOpen.Value)
            {
                Time.timeScale = 0f;
            }

            try
            {
                CameraController.DisableReason_Add(CursorDisableReason);
            }
            catch (Exception exception)
            {
                log.LogWarning($"Could not disable camera input: {exception.Message}");
            }

            log.LogInfo("CloverMod menu opened.");
        }

        public void Close()
        {
            rebindTarget = RebindTarget.None;
            ResetPendingConfirmations();
            InvalidateReadoutCaches();
            if (!isOpen)
            {
                return;
            }

            isOpen = false;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            Time.timeScale = gameSpeedChanged ? targetGameSpeed : previousTimeScale;

            try
            {
                CameraController.DisableReason_Remove(CursorDisableReason);
            }
            catch (Exception exception)
            {
                log.LogWarning($"Could not restore camera input: {exception.Message}");
            }

            log.LogInfo("CloverMod menu closed.");
        }

        public void CapturePressedKey()
        {
            if (!Input.anyKeyDown)
            {
                return;
            }

            foreach (KeyCode key in AllKeyCodes)
            {
                if (key == KeyCode.None || !Input.GetKeyDown(key))
                {
                    continue;
                }

                if (key == KeyCode.Escape)
                {
                    rebindTarget = RebindTarget.None;
                    SetStatus(ActionResult.Failure("Key rebinding cancelled."));
                    return;
                }

                switch (rebindTarget)
                {
                    case RebindTarget.Menu:
                        config.MenuKey.Value = key;
                        break;
                    case RebindTarget.FallbackMenu:
                        config.FallbackMenuKey.Value = key;
                        break;
                }

                rebindTarget = RebindTarget.None;
                SetStatus(ActionResult.Success($"Hotkey changed to {key}."));
                return;
            }
        }

        public void Draw()
        {
            if (!isOpen)
            {
                return;
            }

            EnsureStyles();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), overlayTexture);

            float width = Mathf.Min(680f, Screen.width - 24f);
            float height = Mathf.Min(760f, Screen.height - 24f);
            Rect panel = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            GUI.Box(panel, GUIContent.none, panelStyle);

            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 12f, panel.width - 28f, panel.height - 24f));
            DrawHeader();
            DrawStatusBar();
            DrawTabs();

            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
            switch (activeTab)
            {
                case 0:
                    DrawCurrency();
                    break;
                case 1:
                    DrawMultipliers();
                    break;
                case 2:
                    DrawRates();
                    break;
                case 3:
                    DrawCharms();
                    break;
                case 4:
                    DrawMemoryCards();
                    break;
                case 5:
                    DrawSymbols();
                    break;
                case 6:
                    DrawPatterns();
                    break;
                case 7:
                    DrawRunTools();
                    break;
                default:
                    DrawExtras();
                    break;
            }

            GUILayout.EndScrollView();
            DrawFooter();
            GUILayout.EndArea();
        }

        public void Dispose()
        {
            Close();
            foreach (Texture2D texture in textures.Where(item => item != null))
            {
                UnityEngine.Object.Destroy(texture);
            }

            textures.Clear();
            stylesReady = false;
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("CLOVER MOD", headerStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("v" + Plugin.PluginVersion, mutedStyle);
            GUILayout.EndHorizontal();
        }

        private void DrawStatusBar()
        {
            Color old = statusStyle.normal.textColor;
            statusStyle.normal.textColor = statusSucceeded ? new Color(0.65f, 1f, 0.72f) : new Color(1f, 0.55f, 0.55f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(ReadStatusCached() + "\n" + statusMessage, statusStyle, GUILayout.Height(72f));
            if (actions.CanUndo && GUILayout.Button("UNDO\n" + actions.UndoDescription, buttonStyle, GUILayout.Width(165f), GUILayout.Height(72f)))
            {
                Run(actions.UndoLastChange());
                transitionSpeed = Mathf.Clamp(AnimationSpeedSafetyPatch.GetRequestedSpeed(), 1, 20);
                LoadCurrentSymbolChances(showStatus: false);
                LoadCurrentSymbolValues(showStatus: false);
                LoadRunEditorValues(showStatus: false);
                RefreshCharmBrowser(showStatus: false);
            }
            GUILayout.EndHorizontal();
            statusStyle.normal.textColor = old;
        }

        private void DrawTabs()
        {
            int selected = GUILayout.SelectionGrid(activeTab, Tabs, 4, tabStyle, GUILayout.Height(56f));
            if (selected != activeTab)
            {
                activeTab = selected;
                scrollPosition = Vector2.zero;
            }

            GUILayout.Space(8f);
        }

        private void DrawFooter()
        {
            GUILayout.Space(8f);
            if (GUILayout.Button("CLOSE MENU", primaryButtonStyle, GUILayout.Height(34f)))
            {
                Close();
            }

            GUILayout.Label(
                $"Menu: {config.MenuKey.Value}  |  Fallback: {config.FallbackMenuKey.Value}  |  Escape closes",
                mutedStyle);
        }

        private void DrawCurrency()
        {
            Section("Coins");
            TextActionRow("Amount", ref coinsInput, "Add", () =>
            {
                if (TryParseBigInteger(coinsInput, out BigInteger value))
                {
                    Run(actions.AddCoins(value));
                }
                else
                {
                    Invalid("Enter a whole-number coin amount.");
                }
            });

            TextActionRow("10^ exponent", ref coinExponentInput, "Add power", () =>
            {
                if (TryParseInt(coinExponentInput, out int value))
                {
                    Run(actions.AddCoinPower(value));
                }
                else
                {
                    Invalid("Enter a whole-number exponent.");
                }
            });
            GUILayout.Label("Large values work, but extreme payouts can make the game's animations take a long time.", warningStyle);

            Section("Clover tickets");
            TextActionRow("Amount", ref ticketsInput, "Add", () =>
            {
                if (TryParseLong(ticketsInput, out long value))
                {
                    Run(actions.AddCloverTickets(value));
                }
                else
                {
                    Invalid("Enter a whole-number ticket amount.");
                }
            });
        }

        private void DrawMultipliers()
        {
            Section("Pattern multiplier");
            TextActionRow("Amount", ref patternMultiplierInput, "Add", () =>
            {
                if (TryParseBigInteger(patternMultiplierInput, out BigInteger value))
                {
                    Run(actions.AddPatternMultiplier(value));
                }
                else
                {
                    Invalid("Enter a whole-number pattern multiplier.");
                }
            });
            TextActionRow("10^ exponent", ref patternMultiplierExponentInput, "Add power", () =>
            {
                if (TryParseInt(patternMultiplierExponentInput, out int value))
                {
                    Run(actions.AddPatternMultiplierPower(value));
                }
                else
                {
                    Invalid("Enter a whole-number exponent.");
                }
            });
            GUILayout.Label("Adds to the multiplier applied to every pattern payout.", mutedStyle);

            Section("Symbol multiplier");
            TextActionRow("Amount", ref symbolMultiplierInput, "Add", () =>
            {
                if (TryParseBigInteger(symbolMultiplierInput, out BigInteger value))
                {
                    Run(actions.AddSymbolMultiplier(value));
                }
                else
                {
                    Invalid("Enter a whole-number symbol multiplier.");
                }
            });
            TextActionRow("10^ exponent", ref symbolMultiplierExponentInput, "Add power", () =>
            {
                if (TryParseInt(symbolMultiplierExponentInput, out int value))
                {
                    Run(actions.AddSymbolMultiplierPower(value));
                }
                else
                {
                    Invalid("Enter a whole-number exponent.");
                }
            });
            GUILayout.Label("Adds to the multiplier applied to every symbol payout.", mutedStyle);
        }

        private void DrawRates()
        {
            Section("Interest rate");
            TextActionRow("Percent (0-100)", ref interestInput, "Set", () =>
            {
                if (TryParseFloat(interestInput, out float value))
                {
                    Run(actions.SetInterestRate(value));
                }
                else
                {
                    Invalid("Enter a valid interest rate.");
                }
            });
            GUILayout.Label("Coins earn this percentage in interest between rounds.", mutedStyle);

            Section("666 chance");
            TextActionRow("666 %", ref sixChanceInput, "Set maximum", () =>
            {
                if (TryParseFloat(sixChanceInput, out float value))
                {
                    Run(actions.SetSixMaxPercent(value));
                }
                else
                {
                    Invalid("Enter a valid percentage.");
                }
            }, "Set chance", () =>
            {
                if (TryParseFloat(sixChanceInput, out float value))
                {
                    Run(actions.SetSixChancePercent(value));
                }
                else
                {
                    Invalid("Enter a valid percentage.");
                }
            });
            GUILayout.Label("The maximum must be at least as high as the chance you want. Raise the maximum first.", mutedStyle);

            Section("Run values");
            TextActionRow("Red-button mult.", ref redButtonInput, "Set", () =>
            {
                if (TryParseInt(redButtonInput, out int value))
                {
                    Run(actions.SetRedButtonMultiplier(value));
                }
                else
                {
                    Invalid("Enter a whole-number multiplier.");
                }
            });
            GUILayout.Label("Multiplier applied when the red button is activated.", mutedStyle);

            TextActionRow("Ascension count", ref ascensionInput, "Set", () =>
            {
                if (TryParseInt(ascensionInput, out int value))
                {
                    Run(actions.SetAscensionCounter(value));
                }
                else
                {
                    Invalid("Enter a whole-number ascension counter.");
                }
            });
            GUILayout.Label("Saved good-ending count. Some unlocks depend on it.", mutedStyle);
        }

        private void DrawCharms()
        {
            Section("Charm slots");
            GUILayout.Label("Base charm slots: " + ReadCharmSlotsCached(), mutedStyle);
            TextActionRow("Slots", ref charmSlotsInput, "Add", () =>
            {
                if (TryParseInt(charmSlotsInput, out int value))
                {
                    Run(actions.AddCharmSlots(value));
                }
                else
                {
                    Invalid("Enter a whole-number slot count.");
                }
            }, "Set total", () =>
            {
                if (TryParseInt(charmSlotsInput, out int value))
                {
                    Run(actions.SetCharmSlots(value));
                }
                else
                {
                    Invalid("Enter a whole-number slot count.");
                }
            });
            GUILayout.Label("Adds slots or sets the total number of charm slots. Keep totals under 50; higher values can break the vanilla charm UI.", warningStyle);

            ButtonRow(
                "Unlock all charms",
                () => Run(actions.UnlockAllCharms()),
                "Equip corpse pieces",
                () => Run(actions.EquipAllCorpsePieces()));

            Section("Store");
            TextActionRow("Free restocks", ref restocksInput, "Set", () =>
            {
                if (TryParseLong(restocksInput, out long value))
                {
                    Run(actions.SetFreeRestocks(value));
                }
                else
                {
                    Invalid("Enter a whole-number restock count.");
                }
            });
            GUILayout.Label("Number of free store rerolls available.", mutedStyle);

            DrawCharmBrowser();
        }

        private void DrawCharmBrowser()
        {
            Section("Charm browser");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", labelStyle, GUILayout.Width(90f));
            charmSearch = GUILayout.TextField(charmSearch, textFieldStyle, GUILayout.ExpandWidth(true));
            charmOwnedOnly = GUILayout.Toggle(charmOwnedOnly, "Owned only", GUILayout.Width(110f));
            if (GUILayout.Button("Refresh", buttonStyle, GUILayout.Width(90f)))
            {
                RefreshCharmBrowser(showStatus: true);
            }
            GUILayout.EndHorizontal();

            int shown = 0;
            int matched = 0;
            foreach (CharmInfo info in charmInfos)
            {
                if (charmOwnedOnly && !info.Owned)
                {
                    continue;
                }

                string name = CharmDisplayName(info.Identifier);
                if (!string.IsNullOrWhiteSpace(charmSearch) &&
                    name.IndexOf(charmSearch, StringComparison.OrdinalIgnoreCase) < 0 &&
                    info.Identifier.ToString().IndexOf(charmSearch, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                matched++;
                if (shown >= 60)
                {
                    continue;
                }

                shown++;
                string state = info.Equipped ? "EQUIPPED" : info.InDrawer ? "DRAWER" : info.Unlocked ? "UNLOCKED" : "LOCKED";
                string chargeText = info.ChargesMaximum > 0
                    ? $" | charges {Mathf.Max(0, info.ChargesMaximum - info.ChargesUsed)}/{info.ChargesMaximum}"
                    : string.Empty;
                string label = $"{name}  [{state}]  | {ModifierDisplayName(info.Modifier)}{chargeText}";
                GUIStyle style = selectedCharm.HasValue && selectedCharm.Value.Equals(info.Identifier)
                    ? primaryButtonStyle
                    : buttonStyle;
                if (GUILayout.Button(label, style, GUILayout.Height(29f)))
                {
                    selectedCharm = info.Identifier;
                    discardConfirmationArmed = false;
                }
            }

            if (matched == 0)
            {
                GUILayout.Label(
                    charmOwnedOnly ? "No owned charm matches the search." : "No charm matches the search.",
                    mutedStyle);
            }
            else if (matched > shown)
            {
                GUILayout.Label($"Showing the first {shown} of {matched} matches. Refine the search to narrow the list.", warningStyle);
            }

            CharmInfo selected = FindSelectedCharm();
            if (selected == null)
            {
                GUILayout.Label("Choose a charm above to unlock, equip, recharge, or change its modifier.", mutedStyle);
                ButtonRow("Refresh list", () => RefreshCharmBrowser(showStatus: true), "Recharge all", () => RunCharmAction(actions.RechargeAllCharms()));
                return;
            }

            GUILayout.Space(5f);
            string charges = selected.ChargesMaximum > 0
                ? $" | Charges {Mathf.Max(0, selected.ChargesMaximum - selected.ChargesUsed)}/{selected.ChargesMaximum}"
                : string.Empty;
            GUILayout.Label(
                $"Selected: {CharmDisplayName(selected.Identifier)}\n" +
                $"Owned: {(selected.Owned ? "yes" : "no")} | Equipped: {(selected.Equipped ? "yes" : "no")} | Drawer: {(selected.InDrawer ? "yes" : "no")} | Unlocked: {(selected.Unlocked ? "yes" : "no")}{charges}",
                labelStyle);

            ButtonRow(
                "Unlock selected",
                () => RunCharmAction(actions.UnlockCharm(selected.Identifier)),
                "Add / equip selected",
                () => RunCharmAction(actions.EquipCharm(selected.Identifier)));
            ButtonRow(
                "Recharge selected",
                () => RunCharmAction(actions.RechargeCharm(selected.Identifier)),
                "Recharge all",
                () => RunCharmAction(actions.RechargeAllCharms()));

            GUILayout.Label("Modifier for selected charm", mutedStyle);
            int selectedModifierIndex = 0;
            for (int index = 0; index < CharmModifiers.Length; index++)
            {
                if (CharmModifiers[index] == selected.Modifier)
                {
                    selectedModifierIndex = index;
                    break;
                }
            }

            int newModifierIndex = GUILayout.SelectionGrid(
                selectedModifierIndex,
                CharmModifierNames,
                4,
                tabStyle);
            if (newModifierIndex != selectedModifierIndex)
            {
                RunCharmAction(actions.SetCharmModifier(selected.Identifier, CharmModifiers[newModifierIndex]));
            }

            if (discardConfirmationArmed && Time.realtimeSinceStartup > discardConfirmationUntil)
            {
                discardConfirmationArmed = false;
            }

            GUILayout.Label("Discard returns the selected charm to the unbought pool and can trigger vanilla discard effects. This cannot be undone.", dangerStyle);
            string discardLabel = discardConfirmationArmed
                ? "CLICK AGAIN: DISCARD SELECTED CHARM"
                : "Discard selected charm";
            if (GUILayout.Button(discardLabel, dangerStyle, GUILayout.Height(32f)))
            {
                if (discardConfirmationArmed)
                {
                    discardConfirmationArmed = false;
                    RunCharmAction(actions.DiscardCharm(selected.Identifier));
                }
                else
                {
                    discardConfirmationArmed = true;
                    discardConfirmationUntil = Time.realtimeSinceStartup + 6f;
                    Invalid("Discard armed for 6 seconds. Click again to confirm; this cannot be undone.");
                }
            }
        }

        private void DrawMemoryCards()
        {
            PrepareMemoryCardCache();
            Section("Multiple memory cards");
            bool enabled = GUILayout.Toggle(
                config.MultipleMemoryCardsEnabled.Value,
                "Enable extra memory cards");
            if (enabled != config.MultipleMemoryCardsEnabled.Value)
            {
                config.MultipleMemoryCardsEnabled.Value = enabled;
                MultipleMemoryCards.EnabledChanged();
                Run(ActionResult.Success(
                    enabled
                        ? "Extra memory cards enabled."
                        : "Extra memory cards disabled."));
            }

            string primaryName = MemoryCardDisplayName(MultipleMemoryCards.PrimaryCard);
            GUILayout.Label(
                $"Primary card: {primaryName}  |  saved extras: {MultipleMemoryCards.ConfiguredCards.Count}  |  active extras this run: {MultipleMemoryCards.ActiveRunCards.Count}",
                mutedStyle);
            GUILayout.Label(
                "PRIMARY = the card CloverPit chose for this run. It is locked.\n" +
                "ON = enabled as an extra card. OFF = not enabled.\n" +
                "Click an ON/OFF card to toggle it. Your selection is saved for future runs.",
                warningStyle);
            GUILayout.Label(
                "Enabling every card can glitch or break the run because some card rules overlap. Enable only the cards you actually need.",
                warningStyle);
            GUILayout.Label(
                "Turning a card OFF stops its ongoing rule. One-time bonuses already received (tickets, slots, starting coins) stay for this run.",
                warningStyle);
            if (!MultipleMemoryCards.Enabled)
            {
                GUILayout.Label(
                    "Extra cards are currently OFF. Turn on 'Enable extra memory cards' to activate the cards marked ON.",
                    warningStyle);
            }

            ButtonRow(
                "Select all available",
                () =>
                {
                    MultipleMemoryCards.SelectAllConfigured();
                    Run(ActionResult.Success("Selected every available memory card as an extra."));
                },
                "Clear all",
                () =>
                {
                    MultipleMemoryCards.ClearConfigured();
                    Run(ActionResult.Success("Cleared the extra memory-card selection."));
                });

            Section("Available cards");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", labelStyle, GUILayout.Width(90f));
            memoryCardSearch = GUILayout.TextField(
                memoryCardSearch,
                textFieldStyle,
                GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            int shown = 0;
            foreach (RunModifierScript.Identifier identifier in MemoryCardIdentifiers)
            {
                if (!MultipleMemoryCards.IsValidCard(identifier))
                {
                    continue;
                }

                string name = MemoryCardDisplayName(identifier);
                if (!string.IsNullOrWhiteSpace(memoryCardSearch) &&
                    name.IndexOf(memoryCardSearch, StringComparison.OrdinalIgnoreCase) < 0 &&
                    identifier.ToString().IndexOf(
                        memoryCardSearch,
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                shown++;
                bool primary = MultipleMemoryCards.PrimaryCard == identifier;
                string dlc = IsFusionMemoryCard(identifier) ? " | FUSION DLC" : string.Empty;

                if (primary)
                {
                    if (GUILayout.Button(
                            $"[PRIMARY - LOCKED]  {name}{dlc}",
                            primaryButtonStyle,
                            GUILayout.Height(31f)))
                    {
                        selectedMemoryCard = identifier;
                    }

                    continue;
                }

                bool configured = MultipleMemoryCards.IsConfigured(identifier);
                string state = configured ? "ON" : "OFF";
                GUIStyle style = configured ? primaryButtonStyle : buttonStyle;

                if (GUILayout.Button(
                        $"[{state}]  {name}{dlc}",
                        style,
                        GUILayout.Height(31f)))
                {
                    selectedMemoryCard = identifier;
                    if (configured)
                    {
                        MultipleMemoryCards.RemoveConfigured(identifier);
                        Run(ActionResult.Success($"Turned off extra card: {name}."));
                    }
                    else
                    {
                        bool added = MultipleMemoryCards.AddConfigured(identifier);
                        Run(added
                            ? ActionResult.Success($"Turned on extra card: {name}.")
                            : ActionResult.Failure($"Could not turn on additional card: {name} (Fusion DLC or game version unavailable)."));
                    }
                }
            }

            if (shown == 0)
            {
                GUILayout.Label("No memory card matches the search.", mutedStyle);
            }

            if (selectedMemoryCard.HasValue)
            {
                GUILayout.Space(5f);
                GUILayout.Label(
                    "Selected card: " + MemoryCardDisplayName(selectedMemoryCard.Value),
                    labelStyle);
                GUILayout.Label(
                    MemoryCardDescription(selectedMemoryCard.Value),
                    statusStyle);
            }

            Section("Memory card counts");
            bool unlimited = GUILayout.Toggle(
                config.UnlimitedMemoryCards.Value,
                "Unlimited memory cards (owned counts do not decrease)");
            if (unlimited != config.UnlimitedMemoryCards.Value)
            {
                config.UnlimitedMemoryCards.Value = unlimited;
                Run(ActionResult.Success(
                    unlimited
                        ? "Unlimited memory cards enabled."
                        : "Unlimited memory cards disabled."));
            }
            GUILayout.Label("Owned copies are spent when a card is used. Win count is the card's saved victory total.", mutedStyle);

            TextActionRow("Set owned copies", ref memoryCardsInput, "Set all", () =>
            {
                if (TryParseInt(memoryCardsInput, out int value))
                {
                    Run(actions.SetMemoryCardCounts(value));
                }
                else
                {
                    Invalid("Enter a whole-number owned-copy count.");
                }
            });
            TextActionRow("Set win count", ref memoryWinsInput, "Set all", () =>
            {
                if (TryParseInt(memoryWinsInput, out int value))
                {
                    Run(actions.SetMemoryCardWins(value));
                }
                else
                {
                    Invalid("Enter a whole-number win count.");
                }
            });
        }

        private string MemoryCardDisplayName(
            RunModifierScript.Identifier identifier)
        {
            PrepareMemoryCardCache();
            if (!MultipleMemoryCards.IsValidCard(identifier))
            {
                return identifier == RunModifierScript.Identifier.defaultModifier
                    ? "None"
                    : identifier.ToString();
            }

            if (memoryCardNames.TryGetValue(identifier, out string cachedName))
            {
                return cachedName;
            }

            string name;
            try
            {
                name = RunModifierScript.TitleGet(identifier);
            }
            catch
            {
                name = identifier.ToString();
            }

            memoryCardNames[identifier] = name;
            return name;
        }

        private string MemoryCardDescription(
            RunModifierScript.Identifier identifier)
        {
            PrepareMemoryCardCache();
            if (memoryCardDescriptions.TryGetValue(identifier, out string cachedDescription))
            {
                return cachedDescription;
            }

            string description;
            try
            {
                string gameDescription = RunModifierScript.DescriptionGet(identifier);
                description = TextMeshProSpriteTag.Replace(
                    gameDescription,
                    match => "[" + SplitPascalCase(match.Groups[1].Value) + "]");
            }
            catch
            {
                description = identifier.ToString();
            }

            memoryCardDescriptions[identifier] = description;
            return description;
        }

        private static string SplitPascalCase(string value)
        {
            return Regex.Replace(value, "(?<!^)([A-Z])", " $1");
        }

        private static bool IsFusionMemoryCard(
            RunModifierScript.Identifier identifier)
        {
            return (int)identifier >=
                   (int)RunModifierScript.Identifier.Fusion_ViciousCicle;
        }

        private void DrawSymbols()
        {
            Section("Symbol spawn chances");
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                string input = symbolChanceInputs[kind];
                GUILayout.BeginHorizontal();
                GUILayout.Label(DisplayName(kind.ToString()), labelStyle, GUILayout.Width(150f));
                string changedInput = GUILayout.TextField(input, textFieldStyle, GUILayout.Width(120f));
                symbolChanceInputs[kind] = changedInput;
                symbolChanceLocks[kind] = GUILayout.Toggle(symbolChanceLocks[kind], "Lock", GUILayout.Width(75f));
                GUILayout.EndHorizontal();

                if (changedInput != input && TryParseFloat(changedInput, out float changedValue) &&
                    !float.IsNaN(changedValue) && !float.IsInfinity(changedValue) &&
                    changedValue >= 0f && changedValue <= 100f)
                {
                    AdjustSymbolChances(kind, changedValue);
                }
            }

            float total = 0f;
            bool allValid = TryGetSymbolChanceTotal(out total);
            GUILayout.Label(
                allValid ? $"Total: {total:0.####} / 100" : "Total: invalid input",
                allValid && Math.Abs(total - 100f) <= 0.05f ? mutedStyle : warningStyle);
            ButtonRow(
                "Load current chances",
                () => LoadCurrentSymbolChances(showStatus: true),
                "Share remaining equally",
                EqualizeSymbolChances);
            if (GUILayout.Button("Unlock all chances", buttonStyle, GUILayout.Height(30f)))
            {
                foreach (SymbolScript.Kind kind in SymbolKinds)
                {
                    symbolChanceLocks[kind] = false;
                }

                Run(ActionResult.Success("Cleared all symbol chance locks."));
            }
            if (GUILayout.Button("APPLY SYMBOL CHANCES", primaryButtonStyle, GUILayout.Height(34f)))
            {
                ApplySymbolChances();
            }

            GUILayout.Label("Changing one value keeps it fixed and shares the remaining 100% across unlocked symbols. Locked values never move.", mutedStyle);

            Section("Symbol coin values");
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                string input = symbolValueInputs[kind];
                GUILayout.BeginHorizontal();
                GUILayout.Label(DisplayName(kind.ToString()), labelStyle, GUILayout.Width(150f));
                symbolValueInputs[kind] = GUILayout.TextField(input, textFieldStyle, GUILayout.Width(180f));
                GUILayout.EndHorizontal();
            }

            ButtonRow(
                "Load current values",
                () => LoadCurrentSymbolValues(showStatus: true),
                "Reset vanilla bonuses",
                () =>
                {
                    Run(actions.ResetSymbolCoinBonuses(SymbolKinds));
                    LoadCurrentSymbolValues(showStatus: false);
                });
            if (GUILayout.Button("APPLY SYMBOL COIN VALUES", primaryButtonStyle, GUILayout.Height(34f)))
            {
                ApplySymbolValues();
            }
            GUILayout.Label("Base coin value for each symbol, before global multipliers and charm effects.", mutedStyle);
        }

        private void DrawPatterns()
        {
            Section("Pattern coin values to add");
            foreach (PatternScript.Kind kind in PatternKinds)
            {
                string input = patternValueInputs[kind];
                GUILayout.BeginHorizontal();
                GUILayout.Label(PatternDisplayName(kind), labelStyle, GUILayout.Width(170f));
                input = GUILayout.TextField(input, textFieldStyle, GUILayout.Width(120f));
                patternValueInputs[kind] = input;
                GUILayout.EndHorizontal();
            }

            ButtonRow("Add values", () => ApplyPatternValues(false), "Add 10^x", () => ApplyPatternValues(true));
            GUILayout.Label("Exponential mode accepts whole-number exponents from 0 to 300.", warningStyle);
        }

        private void DrawRunTools()
        {
            Section("Current run");
            GUILayout.Label("Live values from the active run.", mutedStyle);
            GUILayout.Label(ReadRunDetailsCached(), statusStyle);
            ButtonRow(
                "Refresh run data",
                () => LoadRunEditorValues(showStatus: true),
                "Copy seed",
                () =>
                {
                    string seed = actions.ReadSeed();
                    if (string.IsNullOrEmpty(seed))
                    {
                        Invalid("No active run seed is available.");
                    }
                    else
                    {
                        GUIUtility.systemCopyBuffer = seed;
                        Run(ActionResult.Success($"Copied seed {seed}."));
                    }
                });

            Section("Luck editor");
            TextActionRow("Activation luck", ref activationLuckInput, "Set", () => SetLuckInput(activationLuckInput, actions.SetActivationLuck));
            GUILayout.Label("Multiplies the chance that a charm activates. 1.0 is normal; 2.0 is about twice as likely.", mutedStyle);
            TextActionRow("Charm luck mult.", ref powerupLuckInput, "Set", () => SetLuckInput(powerupLuckInput, actions.SetPowerupLuck));
            GUILayout.Label("Multiplies temporary slot luck added by charm effects. It does not raise charm activation chance.", mutedStyle);
            TextActionRow("Store luck", ref storeLuckInput, "Set", () => SetLuckInput(storeLuckInput, actions.SetStoreLuck));
            GUILayout.Label("Improves lucky reroll checks in the store. Higher is better.", mutedStyle);
            TextActionRow(
                "Slot luck bonus",
                ref slotLuckBonusInput,
                "Apply",
                ApplySlotLuckBonus,
                "Reset",
                ResetSlotLuckBonus);
            GUILayout.Label("Adds matching symbols directly to each spin. 1 point = 1 matching cell; 15 fills the 3×5 board. Applies on the next spin and is not saved.", mutedStyle);
            ButtonRow(
                "Reload luck values",
                () => LoadRunEditorValues(showStatus: true),
                "Clear timed luck",
                () => Run(actions.ResetTemporaryLuck()));
            GUILayout.Label($"Ranges: activation, charm, and store luck 0.5–100,000 (normal 1.0); slot luck bonus 0–{LuckModifierPatch.MaximumBonus:0}. Values outside these ranges are rejected.", warningStyle);

            Section("Run value editor");
            if (runEditConfirmation != RunEditTarget.None && Time.realtimeSinceStartup > runEditConfirmationUntil)
            {
                runEditConfirmation = RunEditTarget.None;
            }

            TextActionRow(
                "Deadline level",
                ref debtIndexInput,
                runEditConfirmation == RunEditTarget.DebtIndex ? "CONFIRM" : "Set",
                () => ConfirmRunEdit(RunEditTarget.DebtIndex));
            TextActionRow(
                "Deposit",
                ref depositInput,
                runEditConfirmation == RunEditTarget.Deposit ? "CONFIRM" : "Set",
                () => ConfirmRunEdit(RunEditTarget.Deposit));
            GUILayout.Label("Deadline level chooses the debt-progression step; it does not change the current round. These fields rewrite the active run. Click Set, then CONFIRM within 6 seconds.", warningStyle);
        }

        private void DrawExtras()
        {
            Section("Presets");
            ButtonRow("Normal", ApplyNormalPreset, "Lucky", ApplyLuckyPreset);
            if (GUILayout.Button("Load custom preset", buttonStyle, GUILayout.Height(32f)))
            {
                LoadCustomPreset();
            }
            if (GUILayout.Button("Save current settings as custom preset", buttonStyle, GUILayout.Height(32f)))
            {
                SaveCustomPreset();
            }
            GUILayout.Label(
                "Normal: 1x speed, normal animations, Auto off.\n" +
                "Lucky: Seven 40%, all other symbols 10%, activation luck 10.\n" +
                "Custom: restores your saved speed, slot settings, symbol chances, and locks.",
                statusStyle,
                GUILayout.Height(88f));
            GUILayout.Label("Undo only reverses the latest reversible number change. Unlocks, achievements, charm discard, and other irreversible actions are not stored.", mutedStyle);

            DrawQualityOfLife();

            Section("Quick actions");
            ButtonRow("Phone transform", () => Run(actions.TriggerPhoneTransformation()), "Ring phone", () => Run(actions.TriggerPhoneRing()));
            if (GUILayout.Button("Equip corpse pieces", buttonStyle, GUILayout.Height(32f)))
            {
                Run(actions.EquipAllCorpsePieces());
            }

            Section("Slot machine");
            bool autoSlotMode = GUILayout.Toggle(
                config.AutoSlotMode.Value,
                "Auto mode (start the next spin automatically)");
            if (autoSlotMode != config.AutoSlotMode.Value)
            {
                config.AutoSlotMode.Value = autoSlotMode;
                if (!autoSlotMode)
                {
                    SlotMachineAutoPatch.StopAutoMode();
                }
                log.LogInfo(autoSlotMode ? "Auto slot mode enabled." : "Auto slot mode disabled.");
                Run(ActionResult.Success(autoSlotMode ? "Auto mode enabled." : "Auto mode disabled."));
            }
            GUILayout.Label("Auto starts the next spin when the machine is idle. It is off by default and keeps the game's normal animations.", mutedStyle);

            Section("Rounds and spins");
            GUILayout.Label("Adds rounds to the current deadline or spins to the current round.", mutedStyle);
            TextActionRow("Extra rounds", ref extraRoundsInput, "Add", () =>
            {
                if (TryParseInt(extraRoundsInput, out int value))
                {
                    Run(actions.AddExtraRounds(value));
                }
                else
                {
                    Invalid("Enter a whole-number round count.");
                }
            });
            TextActionRow("Extra spins", ref extraSpinsInput, "Add", () =>
            {
                if (TryParseInt(extraSpinsInput, out int value))
                {
                    Run(actions.AddExtraSpins(value));
                }
                else
                {
                    Invalid("Enter a whole-number spin count.");
                }
            });

            Section("Payout / transition animation speed");
            GUILayout.Label($"Current target: {transitionSpeed}x. This controls win and charm animation speed, not overall game speed.", mutedStyle);
            int sliderSpeed = Mathf.RoundToInt(GUILayout.HorizontalSlider(transitionSpeed, 1f, 20f, sliderStyle, sliderThumbStyle));
            if (sliderSpeed != transitionSpeed)
            {
                ApplyTransitionSpeed(sliderSpeed);
            }
            SpeedButtons(TransitionSpeeds, ApplyTransitionSpeed);

            Section("Global game speed");
            GUILayout.Label($"Target after closing menu: {targetGameSpeed:0.0}x. 1x is normal.", mutedStyle);
            float speedValue = GUILayout.HorizontalSlider(targetGameSpeed, 0.25f, 4f, sliderStyle, sliderThumbStyle);
            speedValue = Mathf.Round(speedValue * 4f) / 4f;
            if (!Mathf.Approximately(speedValue, targetGameSpeed))
            {
                SetGameSpeed(speedValue);
            }
            FloatSpeedButtons(GameSpeeds, SetGameSpeed);

            bool pause = GUILayout.Toggle(config.PauseWhileOpen.Value, "Pause gameplay while this menu is open");
            if (pause != config.PauseWhileOpen.Value)
            {
                config.PauseWhileOpen.Value = pause;
                Time.timeScale = pause ? 0f : targetGameSpeed;
            }

            Section("Hotkeys");
            HotkeyRow("Menu", config.MenuKey.Value, RebindTarget.Menu);
            HotkeyRow("Fallback menu", config.FallbackMenuKey.Value, RebindTarget.FallbackMenu);
            if (IsRebinding)
            {
                GUILayout.Label("Press a key now. Escape cancels.", warningStyle);
            }

            Section("Achievements");
            if (achievementConfirmationArmed && Time.realtimeSinceStartup > achievementConfirmationUntil)
            {
                achievementConfirmationArmed = false;
            }

            GUILayout.Label("Requests every Steam achievement for CloverPit. This cannot be undone.", mutedStyle);

            string achievementLabel = achievementConfirmationArmed
                ? "CLICK AGAIN TO UNLOCK EVERY ACHIEVEMENT"
                : "Unlock all Steam achievements";
            if (GUILayout.Button(achievementLabel, dangerStyle, GUILayout.Height(34f)))
            {
                if (achievementConfirmationArmed)
                {
                    achievementConfirmationArmed = false;
                    Run(actions.UnlockAllAchievements());
                }
                else
                {
                    achievementConfirmationArmed = true;
                    achievementConfirmationUntil = Time.realtimeSinceStartup + 6f;
                    Invalid("Achievement unlock armed for 6 seconds. Click again to confirm.");
                }
            }
        }

        private void LoadCurrentSymbolChances(bool showStatus)
        {
            try
            {
                Dictionary<SymbolScript.Kind, float> current = new();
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
                    symbolChanceInputs[kind] = FormatSymbolChance(percentage);
                    if (TryParseFloat(symbolChanceInputs[kind], out float displayed))
                    {
                        allocated += displayed;
                    }
                }

                if (showStatus)
                {
                    Run(ActionResult.Success("Loaded current chances and adjusted them to total 100."));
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

        private void LoadCurrentSymbolValues(bool showStatus)
        {
            try
            {
                foreach (SymbolScript.Kind kind in SymbolKinds)
                {
                    symbolValueInputs[kind] = actions.ReadSymbolCoinValue(kind).ToString(CultureInfo.InvariantCulture);
                }

                if (showStatus)
                {
                    Run(ActionResult.Success("Loaded current symbol coin values."));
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

        private void ApplySymbolValues()
        {
            Dictionary<SymbolScript.Kind, BigInteger> values = new();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (!TryParseBigInteger(symbolValueInputs[kind], out BigInteger value) || value < BigInteger.Zero)
                {
                    Invalid($"Enter a whole-number coin value of zero or greater for {DisplayName(kind.ToString())}.");
                    return;
                }

                values[kind] = value;
            }

            Run(actions.SetSymbolCoinValues(values));
            if (statusSucceeded)
            {
                LoadCurrentSymbolValues(showStatus: false);
            }
        }

        private void EqualizeSymbolChances()
        {
            float lockedTotal = 0f;
            int unlockedCount = 0;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (symbolChanceLocks[kind])
                {
                    if (!TryParseFloat(symbolChanceInputs[kind], out float lockedValue))
                    {
                        Invalid($"Locked chance for {DisplayName(kind.ToString())} is invalid.");
                        return;
                    }

                    lockedTotal += lockedValue;
                }
                else
                {
                    unlockedCount++;
                }
            }

            if (unlockedCount == 0 || lockedTotal > 100f)
            {
                Invalid(unlockedCount == 0 ? "Unlock at least one symbol first." : "Locked symbol chances already exceed 100.");
                return;
            }

            float remaining = 100f - lockedTotal;
            float allocated = 0f;
            int assigned = 0;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (symbolChanceLocks[kind])
                {
                    continue;
                }

                assigned++;
                float value = assigned == unlockedCount ? remaining - allocated : remaining / unlockedCount;
                symbolChanceInputs[kind] = FormatSymbolChance(value);
                if (TryParseFloat(symbolChanceInputs[kind], out float displayed))
                {
                    allocated += displayed;
                }
            }

            Run(ActionResult.Success("Unlocked symbol chances distributed equally. Click Apply to save them."));
        }

        private void AdjustSymbolChances(SymbolScript.Kind editedKind, float editedValue)
        {
            float lockedTotal = 0f;
            int adjustableCount = 0;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (kind == editedKind)
                {
                    continue;
                }

                if (symbolChanceLocks[kind])
                {
                    if (TryParseFloat(symbolChanceInputs[kind], out float lockedValue))
                    {
                        lockedTotal += Mathf.Max(0f, lockedValue);
                    }
                }
                else
                {
                    adjustableCount++;
                }
            }

            editedValue = Mathf.Clamp(editedValue, 0f, Mathf.Max(0f, 100f - lockedTotal));
            if (adjustableCount == 0)
            {
                editedValue = Mathf.Max(0f, 100f - lockedTotal);
            }

            symbolChanceInputs[editedKind] = FormatSymbolChance(editedValue);

            float remaining = Mathf.Max(0f, 100f - editedValue - lockedTotal);
            float otherTotal = 0f;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (kind == editedKind || symbolChanceLocks[kind])
                {
                    continue;
                }

                if (TryParseFloat(symbolChanceInputs[kind], out float current) &&
                    !float.IsNaN(current) && !float.IsInfinity(current))
                {
                    otherTotal += Mathf.Max(0f, current);
                }
            }

            int adjustedCount = 0;
            float allocated = 0f;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (kind == editedKind || symbolChanceLocks[kind])
                {
                    continue;
                }

                adjustedCount++;
                float adjusted;
                if (adjustedCount == adjustableCount)
                {
                    adjusted = remaining - allocated;
                }
                else if (otherTotal <= 0f)
                {
                    adjusted = remaining / adjustableCount;
                }
                else
                {
                    TryParseFloat(symbolChanceInputs[kind], out float current);
                    adjusted = Mathf.Max(0f, current) / otherTotal * remaining;
                }

                symbolChanceInputs[kind] = FormatSymbolChance(Mathf.Max(0f, adjusted));
                if (TryParseFloat(symbolChanceInputs[kind], out float displayed))
                {
                    allocated += displayed;
                }
            }
        }

        private bool TryGetSymbolChanceTotal(out float total)
        {
            total = 0f;
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (!TryParseFloat(symbolChanceInputs[kind], out float value) ||
                    float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 100f)
                {
                    return false;
                }

                total += value;
            }

            return true;
        }

        private static string FormatSymbolChance(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private void ApplySymbolChances()
        {
            Dictionary<SymbolScript.Kind, float> values = new();
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                if (!TryParseFloat(symbolChanceInputs[kind], out float value))
                {
                    Invalid($"Enter a valid chance for {DisplayName(kind.ToString())}.");
                    return;
                }

                values[kind] = value;
            }

            Run(actions.SetSymbolChances(values));
        }

        private void ApplyPatternValues(bool exponentMode)
        {
            Dictionary<PatternScript.Kind, double> values = new();
            foreach (PatternScript.Kind kind in PatternKinds)
            {
                if (!TryParseDouble(patternValueInputs[kind], out double value))
                {
                    Invalid($"Enter a valid value for {PatternDisplayName(kind)}.");
                    return;
                }

                values[kind] = value;
            }

            Run(actions.AddPatternValues(values, exponentMode));
        }

        private void RefreshCharmBrowser(bool showStatus)
        {
            try
            {
                charmInfos.Clear();
                charmInfos.AddRange(actions.ReadCharmInfos());
                if (selectedCharm.HasValue && FindSelectedCharm() == null)
                {
                    selectedCharm = null;
                }

                if (showStatus)
                {
                    int owned = charmInfos.Count(info => info.Owned);
                    Run(ActionResult.Success($"Charm list refreshed: {owned} owned, {charmInfos.Count} known."));
                }
            }
            catch (Exception exception)
            {
                charmInfos.Clear();
                if (showStatus)
                {
                    Invalid($"Could not load charms: {exception.Message}");
                }
            }
        }

        private CharmInfo FindSelectedCharm()
        {
            if (!selectedCharm.HasValue)
            {
                return null;
            }

            foreach (CharmInfo info in charmInfos)
            {
                if (info.Identifier.Equals(selectedCharm.Value))
                {
                    return info;
                }
            }

            return null;
        }

        private void RunCharmAction(ActionResult result)
        {
            Run(result);
            if (result.Succeeded)
            {
                RefreshCharmBrowser(showStatus: false);
            }
        }

        private void LoadRunEditorValues(bool showStatus)
        {
            bool loaded = false;
            if (actions.TryReadLuckValues(out float activation, out float powerup, out float store))
            {
                activationLuckInput = activation.ToString("0.###", CultureInfo.InvariantCulture);
                powerupLuckInput = powerup.ToString("0.###", CultureInfo.InvariantCulture);
                storeLuckInput = store.ToString("0.###", CultureInfo.InvariantCulture);
                loaded = true;
            }

            if (actions.TryReadSlotLuckBonus(out float slotLuckBonus))
            {
                slotLuckBonusInput = slotLuckBonus.ToString("0.###", CultureInfo.InvariantCulture);
            }

            if (actions.TryReadRunEditorValues(out BigInteger debtIndex, out BigInteger deposit))
            {
                debtIndexInput = debtIndex.ToString(CultureInfo.InvariantCulture);
                depositInput = deposit.ToString(CultureInfo.InvariantCulture);
                loaded = true;
            }

            if (showStatus)
            {
                Run(loaded
                    ? ActionResult.Success("Reloaded run and luck values.")
                    : ActionResult.Failure("No active run data could be loaded."));
            }
        }

        private void SetLuckInput(string input, Func<float, ActionResult> setter)
        {
            if (!TryParseFloat(input, out float value))
            {
                Invalid("Enter a valid luck value.");
                return;
            }

            Run(setter(value));
            if (statusSucceeded)
            {
                LoadRunEditorValues(showStatus: false);
            }
        }

        private void ApplySlotLuckBonus()
        {
            if (!TryParseFloat(slotLuckBonusInput, out float value))
            {
                Invalid($"Enter a slot luck bonus between 0 and {LuckModifierPatch.MaximumBonus:0}.");
                return;
            }

            Run(actions.SetSlotLuckBonus(value));
            if (statusSucceeded)
            {
                slotLuckBonusInput = value.ToString("0.###", CultureInfo.InvariantCulture);
            }
        }

        private void ResetSlotLuckBonus()
        {
            Run(actions.ResetSlotLuckBonus());
            if (statusSucceeded)
            {
                slotLuckBonusInput = "0";
            }
        }

        private void ConfirmRunEdit(RunEditTarget target)
        {
            if (runEditConfirmation != target || Time.realtimeSinceStartup > runEditConfirmationUntil)
            {
                runEditConfirmation = target;
                runEditConfirmationUntil = Time.realtimeSinceStartup + 6f;
                Run(ActionResult.Success("Click CONFIRM again within 6 seconds to apply this change."));
                return;
            }

            runEditConfirmation = RunEditTarget.None;
            string input = target == RunEditTarget.DebtIndex ? debtIndexInput : depositInput;
            if (!TryParseBigInteger(input, out BigInteger value))
            {
                Invalid("Enter a whole number (0 or greater).");
                return;
            }

            Run(target == RunEditTarget.DebtIndex ? actions.SetDeadlineLevel(value) : actions.SetDeposit(value));
            if (statusSucceeded)
            {
                LoadRunEditorValues(showStatus: false);
            }
        }

        private void ApplyNormalPreset()
        {
            config.AutoSlotMode.Value = false;
            SlotMachineAutoPatch.StopAutoMode();
            SetGameSpeed(1f);
            ApplyTransitionSpeed(1);
            if (!statusSucceeded)
            {
                return;
            }
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                symbolChanceLocks[kind] = false;
            }

            LoadCurrentSymbolChances(showStatus: false);
            Run(ActionResult.Success("Normal preset applied: 1x speed, normal animations, Auto off."));
        }

        private void ApplyLuckyPreset()
        {
            config.AutoSlotMode.Value = false;
            SlotMachineAutoPatch.StopAutoMode();
            SetGameSpeed(1f);
            ApplyTransitionSpeed(1);
            if (!statusSucceeded)
            {
                return;
            }
            foreach (SymbolScript.Kind kind in SymbolKinds)
            {
                symbolChanceLocks[kind] = false;
                symbolChanceInputs[kind] = kind == SymbolScript.Kind.seven ? "40" : "10";
            }

            ApplySymbolChances();
            if (!statusSucceeded)
            {
                return;
            }
            Run(actions.SetActivationLuck(10f));
            if (statusSucceeded)
            {
                LoadRunEditorValues(showStatus: false);
                Run(ActionResult.Success("Lucky preset applied: Seven 40%, every other symbol 10%, activation luck 10."));
            }
        }

        private void SaveCustomPreset()
        {
            string[] chances = new string[SymbolKinds.Length];
            string[] locks = new string[SymbolKinds.Length];
            for (int index = 0; index < SymbolKinds.Length; index++)
            {
                chances[index] = symbolChanceInputs[SymbolKinds[index]];
                locks[index] = symbolChanceLocks[SymbolKinds[index]] ? "1" : "0";
            }

            config.CustomPreset.Value = string.Join(";", new[]
            {
                "v1",
                "game=" + targetGameSpeed.ToString("0.###", CultureInfo.InvariantCulture),
                "transition=" + transitionSpeed.ToString(CultureInfo.InvariantCulture),
                "auto=" + (config.AutoSlotMode.Value ? "1" : "0"),
                "chances=" + string.Join(",", chances),
                "locks=" + string.Join(",", locks),
            });
            Run(ActionResult.Success("Saved the current settings as the custom preset."));
        }

        private void LoadCustomPreset()
        {
            string preset = config.CustomPreset.Value;
            if (string.IsNullOrWhiteSpace(preset))
            {
                Invalid("No custom preset has been saved yet.");
                return;
            }

            try
            {
                Dictionary<string, string> fields = new(StringComparer.OrdinalIgnoreCase);
                string[] parts = preset.Split(';');
                foreach (string part in parts)
                {
                    int separator = part.IndexOf('=');
                    if (separator > 0)
                    {
                        fields[part.Substring(0, separator)] = part.Substring(separator + 1);
                    }
                }

                if (!fields.TryGetValue("game", out string gameText) || !TryParseFloat(gameText, out float game) ||
                    !fields.TryGetValue("transition", out string transitionText) || !TryParseInt(transitionText, out int animation) ||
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
                config.AutoSlotMode.Value = ReadPresetBool(fields, "auto");

                float chanceTotal = 0f;
                for (int index = 0; index < SymbolKinds.Length; index++)
                {
                    if (!TryParseFloat(chances[index], out float chance) || chance < 0f || chance > 100f)
                    {
                        throw new FormatException("A saved symbol chance is invalid.");
                    }

                    symbolChanceInputs[SymbolKinds[index]] = FormatSymbolChance(chance);
                    symbolChanceLocks[SymbolKinds[index]] = locks[index] == "1";
                    chanceTotal += chance;
                }

                if (Math.Abs(chanceTotal - 100f) > 0.05f)
                {
                    throw new FormatException($"Saved symbol chances total {chanceTotal:0.###} instead of 100.");
                }

                ApplySymbolChances();
                if (!statusSucceeded)
                {
                    return;
                }
                if (!config.AutoSlotMode.Value)
                {
                    SlotMachineAutoPatch.StopAutoMode();
                }
                Run(ActionResult.Success("Custom preset loaded and applied."));
            }
            catch (Exception exception)
            {
                Invalid($"Could not load custom preset: {exception.Message}");
            }
        }

        private static bool ReadPresetBool(IReadOnlyDictionary<string, string> fields, string key)
        {
            return fields.TryGetValue(key, out string value) && value == "1";
        }

        private void DrawQualityOfLife()
        {
            Section("Quality of life");
            ConfigToggle(config.AutoSkipIntro, "Auto-skip the intro");
            ConfigToggle(config.AutoCompleteCorpse, "Auto-fill missing corpse pieces");
            ConfigToggle(config.SkipMemoryPackPunch, "Skip the memory-pack punch");
            ConfigToggle(config.AutoFlipMemoryPackCards, "Auto-flip memory-pack cards");
            ConfigToggle(config.FastMemoryPackFlow, "Fast memory-pack flow");
            ConfigToggle(config.DisableTwitchIntegration, "Disable Twitch integration");
            GUILayout.Label("All gameplay options here are off by default. Twitch integration is disabled by default. Fast packs still leave the Yes/No deal choice to you.", mutedStyle);

            ConfigToggle(config.UsePhaseSpeedProfiles, "Use automatic phase speeds");
            if (config.UsePhaseSpeedProfiles.Value)
            {
                ConfigSpeedSlider("Normal game", config.NormalPhaseSpeed, 4);
                ConfigSpeedSlider("Gambling animation", config.GamblingAnimationSpeed, 20);
                ConfigSpeedSlider("Post-jackpot animation", config.JackpotAnimationSpeed, 20);
                ConfigSpeedSlider("Cutscene game", config.CutsceneGameSpeed, 4);
                ConfigSpeedSlider("Charm-discard burst", config.CharmDiscardSpeed, 4);
            }
        }

        private void ConfigToggle(ConfigEntry<bool> entry, string label)
        {
            bool value = GUILayout.Toggle(entry.Value, label);
            if (value == entry.Value)
            {
                return;
            }

            entry.Value = value;
            Run(ActionResult.Success($"{label}: {(value ? "enabled" : "disabled")}."));
        }

        private void ConfigSpeedSlider(string label, ConfigEntry<int> entry, int maximum)
        {
            GUILayout.Label($"{label}: {entry.Value}x", mutedStyle);
            int value = Mathf.RoundToInt(GUILayout.HorizontalSlider(
                entry.Value,
                1f,
                maximum,
                sliderStyle,
                sliderThumbStyle));
            if (value != entry.Value)
            {
                entry.Value = value;
            }
        }

        private void ApplyTransitionSpeed(int speed)
        {
            ActionResult result = actions.SetTransitionSpeed(speed);
            if (result.Succeeded)
            {
                transitionSpeed = speed;
            }

            Run(result);
        }

        private void SetGameSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                Invalid("Game speed must be a finite number.");
                return;
            }

            targetGameSpeed = Mathf.Clamp(speed, 0.25f, 4f);
            gameSpeedChanged = true;
            if (!config.PauseWhileOpen.Value)
            {
                Time.timeScale = targetGameSpeed;
            }

            Run(ActionResult.Success($"Global game speed target set to {targetGameSpeed:0.00}x."));
        }

        private void HotkeyRow(string label, KeyCode key, RebindTarget target)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, labelStyle, GUILayout.Width(170f));
            GUILayout.Label(key.ToString(), mutedStyle, GUILayout.Width(130f));
            string button = rebindTarget == target ? "Press key..." : "Change";
            if (GUILayout.Button(button, buttonStyle, GUILayout.Width(120f)))
            {
                rebindTarget = rebindTarget == target ? RebindTarget.None : target;
            }
            GUILayout.EndHorizontal();
        }

        private void TextActionRow(
            string label,
            ref string input,
            string actionLabel,
            Action action,
            string secondaryLabel = null,
            Action secondaryAction = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, labelStyle, GUILayout.Width(150f));
            input = GUILayout.TextField(input, textFieldStyle, GUILayout.Width(150f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(actionLabel, buttonStyle, GUILayout.Width(110f)))
            {
                action();
            }

            if (secondaryLabel != null && GUILayout.Button(secondaryLabel, buttonStyle, GUILayout.Width(110f)))
            {
                secondaryAction?.Invoke();
            }
            GUILayout.EndHorizontal();
        }

        private void ButtonRow(string firstLabel, Action first, string secondLabel, Action second)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(firstLabel, buttonStyle, GUILayout.Height(32f)))
            {
                first();
            }
            if (GUILayout.Button(secondLabel, buttonStyle, GUILayout.Height(32f)))
            {
                second();
            }
            GUILayout.EndHorizontal();
        }

        private void SpeedButtons(IEnumerable<int> speeds, Action<int> apply)
        {
            GUILayout.BeginHorizontal();
            foreach (int speed in speeds)
            {
                if (GUILayout.Button(speed + "x", buttonStyle))
                {
                    apply(speed);
                }
            }
            GUILayout.EndHorizontal();
        }

        private void FloatSpeedButtons(IEnumerable<float> speeds, Action<float> apply)
        {
            GUILayout.BeginHorizontal();
            foreach (float speed in speeds)
            {
                if (GUILayout.Button(speed.ToString("0.#", CultureInfo.InvariantCulture) + "x", buttonStyle))
                {
                    apply(speed);
                }
            }
            GUILayout.EndHorizontal();
        }

        private void Section(string title)
        {
            GUILayout.Space(7f);
            GUILayout.Label(title.ToUpperInvariant(), sectionStyle);
            GUILayout.Space(3f);
        }

        private string ReadStatusCached()
        {
            if (statusFrame != Time.frameCount)
            {
                cachedStatus = actions.ReadStatus();
                statusFrame = Time.frameCount;
            }

            return cachedStatus;
        }

        private string ReadRunDetailsCached()
        {
            if (runDetailsFrame != Time.frameCount)
            {
                cachedRunDetails = actions.ReadRunDetails();
                runDetailsFrame = Time.frameCount;
            }

            return cachedRunDetails;
        }

        private string ReadCharmSlotsCached()
        {
            if (charmSlotsFrame != Time.frameCount)
            {
                cachedCharmSlots = actions.ReadCharmSlots();
                charmSlotsFrame = Time.frameCount;
            }

            return cachedCharmSlots;
        }

        private void InvalidateReadoutCaches()
        {
            statusFrame = -1;
            runDetailsFrame = -1;
            charmSlotsFrame = -1;
            memoryCardCacheFrame = -1;
        }

        private void ResetPendingConfirmations()
        {
            achievementConfirmationArmed = false;
            discardConfirmationArmed = false;
            runEditConfirmation = RunEditTarget.None;
        }

        private void PrepareMemoryCardCache()
        {
            if (memoryCardCacheFrame == Time.frameCount)
            {
                return;
            }

            memoryCardCacheFrame = Time.frameCount;
            memoryCardNames.Clear();
            memoryCardDescriptions.Clear();
        }

        private void Run(ActionResult result)
        {
            SetStatus(result);
        }

        private void Invalid(string message)
        {
            SetStatus(ActionResult.Failure(message));
        }

        private void SetStatus(ActionResult result)
        {
            statusSucceeded = result.Succeeded;
            statusMessage = result.Message;
            InvalidateReadoutCaches();
        }

        private void EnsureStyles()
        {
            if (stylesReady)
            {
                return;
            }

            overlayTexture = MakeTexture(new Color(0.01f, 0.015f, 0.02f, 0.72f));
            Texture2D panel = MakeTexture(new Color(0.055f, 0.065f, 0.075f, 0.98f));
            Texture2D button = MakeTexture(new Color(0.12f, 0.15f, 0.17f, 1f));
            Texture2D buttonHover = MakeTexture(new Color(0.18f, 0.38f, 0.25f, 1f));
            Texture2D primary = MakeTexture(new Color(0.10f, 0.46f, 0.25f, 1f));
            Texture2D tab = MakeTexture(new Color(0.09f, 0.11f, 0.13f, 1f));
            Texture2D slider = MakeTexture(new Color(0.10f, 0.14f, 0.16f, 1f));
            Texture2D thumb = MakeTexture(new Color(0.18f, 0.72f, 0.36f, 1f));

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = panel },
                padding = new RectOffset(12, 12, 12, 12),
            };
            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 27,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.55f, 1f, 0.67f) },
            };
            sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.45f, 0.95f, 0.58f) },
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                normal = { textColor = Color.white },
            };
            mutedStyle = new GUIStyle(labelStyle)
            {
                fontSize = 14,
                wordWrap = true,
                normal = { textColor = new Color(0.68f, 0.72f, 0.75f) },
            };
            warningStyle = new GUIStyle(mutedStyle)
            {
                normal = { textColor = new Color(1f, 0.78f, 0.25f) },
            };
            dangerStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.55f, 0.55f), background = button },
                hover = { textColor = Color.white, background = MakeTexture(new Color(0.55f, 0.12f, 0.12f, 1f)) },
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                normal = { textColor = Color.white, background = button },
                hover = { textColor = Color.white, background = buttonHover },
                active = { textColor = Color.white, background = primary },
            };
            primaryButtonStyle = new GUIStyle(buttonStyle)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white, background = primary },
            };
            tabStyle = new GUIStyle(buttonStyle)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.78f, 0.82f, 0.84f), background = tab },
                onNormal = { textColor = Color.white, background = primary },
                onHover = { textColor = Color.white, background = buttonHover },
            };
            textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 16,
                normal = { textColor = Color.white, background = tab },
                focused = { textColor = Color.white, background = button },
            };
            statusStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                padding = new RectOffset(8, 8, 4, 4),
                normal = { background = tab },
            };
            sliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
            {
                normal = { background = slider },
                fixedHeight = 8f,
            };
            sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                normal = { background = thumb },
                fixedWidth = 18f,
                fixedHeight = 18f,
            };

            stylesReady = true;
        }

        private Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            textures.Add(texture);
            return texture;
        }

        private static bool TryParseBigInteger(string input, out BigInteger value)
        {
            return BigInteger.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   BigInteger.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        private static bool TryParseInt(string input, out int value)
        {
            return int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        private static bool TryParseLong(string input, out long value)
        {
            return long.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   long.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        private static bool TryParseFloat(string input, out float value)
        {
            if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                float.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                if (!float.IsNaN(value) && !float.IsInfinity(value))
                {
                    return true;
                }
            }

            value = 0f;
            return false;
        }

        private static bool TryParseDouble(string input, out double value)
        {
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                if (!double.IsNaN(value) && !double.IsInfinity(value))
                {
                    return true;
                }
            }

            value = 0d;
            return false;
        }

        private static string DisplayName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        private static string[] BuildCharmModifierNames()
        {
            string[] names = new string[CharmModifiers.Length];
            for (int index = 0; index < CharmModifiers.Length; index++)
            {
                names[index] = ModifierDisplayName(CharmModifiers[index]);
            }

            return names;
        }

        private static string CharmDisplayName(PowerupScript.Identifier identifier)
        {
            if (CharmNameCache.TryGetValue(identifier, out string cachedName))
            {
                return cachedName;
            }

            string value = identifier.ToString().Replace('_', ' ');
            StringBuilder result = new StringBuilder(value.Length + 8);
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (index > 0 && char.IsUpper(character) && value[index - 1] != ' ' && !char.IsUpper(value[index - 1]))
                {
                    result.Append(' ');
                }

                result.Append(character);
            }

            string name = result.ToString();
            CharmNameCache[identifier] = name;
            return name;
        }

        private static string ModifierDisplayName(PowerupScript.Modifier modifier)
        {
            return modifier switch
            {
                PowerupScript.Modifier.symbolMultiplier => "Symbol mult.",
                PowerupScript.Modifier.patternMultiplier => "Pattern mult.",
                PowerupScript.Modifier.cloverTicket => "Clover ticket",
                _ => DisplayName(modifier.ToString()),
            };
        }

        private static string PatternDisplayName(PatternScript.Kind kind)
        {
            return kind switch
            {
                PatternScript.Kind.horizontal3 => "3 horizontal",
                PatternScript.Kind.horizontal4 => "4 horizontal",
                PatternScript.Kind.horizontal5 => "5 horizontal",
                PatternScript.Kind.vertical3 => "3 vertical",
                PatternScript.Kind.diagonal3 => "3 diagonal",
                PatternScript.Kind.pyramidInverted => "Pyramid inverted",
                PatternScript.Kind.triangleInverted => "Triangle inverted",
                _ => DisplayName(kind.ToString()),
            };
        }

        private enum RebindTarget
        {
            None,
            Menu,
            FallbackMenu,
        }

        private enum RunEditTarget
        {
            None,
            DebtIndex,
            Deposit,
        }
    }
}
