using System;
using System.Collections.Generic;
using System.Globalization;
using CloverMod.Core;
using CloverMod.Patches;
using Laniakea.Bridge;
using UnityEngine;

namespace CloverMod.Bridge
{
    /// <summary>
    /// Sends the game's state to the menu: the status line, run details and undo state about four times a
    /// second, the charm and memory-card catalogs when they change, and the answer to every command.
    /// BigInteger values go as the game's own short text ("4.81M"). Only changed values are sent again.
    /// </summary>
    internal sealed class LivePublisher
    {
        private const float LiveInterval = 0.25f;
        private const float CatalogInterval = 1f;

        private readonly LaniakeaLink link;
        private readonly GameActions actions;
        private readonly Dictionary<string, string> sent = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<RunModifierScript.Identifier, string> cardNames = new Dictionary<RunModifierScript.Identifier, string>();

        private float nextLive;
        private float nextCatalog;
        private bool charmsDirty = true;
        private int resultId;

        public LivePublisher(LaniakeaLink link, GameActions actions)
        {
            this.link = link;
            this.actions = actions;
        }

        /// <summary>A new menu has nothing yet: send everything again.</summary>
        public void Reset()
        {
            sent.Clear();
            nextLive = 0f;
            nextCatalog = 0f;
            charmsDirty = true;
            Publish(BridgeContract.Live.Version, Plugin.PluginVersion);
            Publish(BridgeContract.Live.LuckMaximum, LuckModifierPatch.MaximumBonus.ToString("0", CultureInfo.InvariantCulture));
            PublishSymbols();
        }

        /// <summary>The next tick sends the charm and card lists again (after a charm or card action).</summary>
        public void InvalidateCatalogs()
        {
            charmsDirty = true;
            nextCatalog = 0f;
        }

        /// <summary>The next tick sends every live value at once.</summary>
        public void Soon()
        {
            nextLive = 0f;
        }

        public void Tick()
        {
            if (!link.Connected)
            {
                return;
            }

            float now = Time.realtimeSinceStartup;
            if (now >= nextLive)
            {
                nextLive = now + LiveInterval;
                PublishLive();
            }

            if (now >= nextCatalog)
            {
                nextCatalog = now + CatalogInterval;
                PublishCharms(charmsDirty);
                charmsDirty = false;
                PublishCards();
            }
        }

        /// <summary>Shows a command's answer in the menu's status bar. <paramref name="confirm"/> marks "click again" prompts.</summary>
        public void Report(string command, ActionResult result, bool confirm = false)
        {
            resultId++;
            string json = new Json()
                .BeginObject()
                .Field("id", resultId)
                .Field("cmd", command ?? string.Empty)
                .Field("ok", result.Succeeded)
                .Field("confirm", confirm)
                .Field("msg", result.Message ?? string.Empty)
                .EndObject()
                .ToString();
            link.Publish(BridgeContract.Result, json);
            Soon();
        }

        /// <summary>The charm list as the Charms tab needs it; also the count for the refresh message.</summary>
        public IReadOnlyList<CharmInfo> ReadCharms(out string json)
        {
            IReadOnlyList<CharmInfo> infos;
            try
            {
                infos = actions.ReadCharmInfos();
            }
            catch
            {
                json = "[]";
                return Array.Empty<CharmInfo>();
            }

            Json list = new Json().BeginArray();
            foreach (CharmInfo info in infos)
            {
                string state = info.Equipped ? "EQUIPPED" : info.InDrawer ? "DRAWER" : info.Unlocked ? "UNLOCKED" : "LOCKED";
                list.BeginObject()
                    .Field("id", info.Identifier.ToString())
                    .Field("name", InputParsing.CharmDisplayName(info.Identifier.ToString()))
                    .Field("state", state)
                    .Field("owned", info.Owned)
                    .Field("equipped", info.Equipped)
                    .Field("drawer", info.InDrawer)
                    .Field("unlocked", info.Unlocked)
                    .Field("mod", info.Modifier.ToString())
                    .Field("modName", InputParsing.ModifierDisplayName(info.Modifier))
                    .Field("chargesUsed", info.ChargesUsed)
                    .Field("chargesMax", info.ChargesMaximum)
                    .EndObject();
            }

            json = list.EndArray().ToString();
            return infos;
        }

        /// <summary>The memory card's name from the game's own text, "None" for no card.</summary>
        public string CardName(RunModifierScript.Identifier identifier)
        {
            if (!MultipleMemoryCards.IsValidCard(identifier))
            {
                return identifier == RunModifierScript.Identifier.defaultModifier ? "None" : identifier.ToString();
            }

            if (cardNames.TryGetValue(identifier, out string cached))
            {
                return cached;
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

            cardNames[identifier] = name;
            return name;
        }

        private void PublishLive()
        {
            bool inRun = GameplayData.Instance != null;
            Publish(BridgeContract.Live.InRun, inRun ? "true" : "false");
            Publish(BridgeContract.Live.Status, actions.ReadStatus());
            Publish(BridgeContract.Live.RunDetails, actions.ReadRunDetails());
            Publish(BridgeContract.Live.CharmSlots, actions.ReadCharmSlots());
            Publish(BridgeContract.Live.Drawers, actions.ReadDrawers());
            Publish(BridgeContract.Live.CanUndo, actions.CanUndo ? "true" : "false");
            Publish(BridgeContract.Live.UndoDescription, actions.UndoDescription);
            Publish(BridgeContract.Live.Paused, Time.timeScale <= 0f ? "true" : "false");

            string coins = string.Empty;
            string tickets = string.Empty;
            string spins = string.Empty;
            if (inRun)
            {
                try
                {
                    coins = ClassExtensions.ToStringSmart(GameplayData.CoinsGet());
                    tickets = GameplayData.CloverTicketsGet().ToString("N0", CultureInfo.InvariantCulture);
                    spins = GameplayData.SpinsLeftGet().ToString(CultureInfo.InvariantCulture);
                }
                catch
                {
                    coins = tickets = spins = string.Empty;
                }
            }

            Publish(BridgeContract.Live.Coins, coins);
            Publish(BridgeContract.Live.Tickets, tickets);
            Publish(BridgeContract.Live.Spins, spins);

            Publish(BridgeContract.Live.PrimaryCard, CardName(MultipleMemoryCards.PrimaryCard));
            Publish(BridgeContract.Live.SavedExtras, MultipleMemoryCards.ConfiguredCards.Count.ToString(CultureInfo.InvariantCulture));
            Publish(BridgeContract.Live.ActiveExtras, MultipleMemoryCards.ActiveRunCards.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void PublishCharms(bool force)
        {
            ReadCharms(out string json);
            if (force)
            {
                sent.Remove(BridgeContract.Catalog.Charms);
            }

            Publish(BridgeContract.Catalog.Charms, json);
        }

        private void PublishCards()
        {
            // Card names follow the game's language: read them again each round.
            cardNames.Clear();
            Json list = new Json().BeginArray();
            foreach (RunModifierScript.Identifier identifier in Enum.GetValues(typeof(RunModifierScript.Identifier)))
            {
                if (!MultipleMemoryCards.IsValidCard(identifier))
                {
                    continue;
                }

                string description;
                try
                {
                    description = InputParsing.StripSpriteTags(RunModifierScript.DescriptionGet(identifier));
                }
                catch
                {
                    description = identifier.ToString();
                }

                list.BeginObject()
                    .Field("id", identifier.ToString())
                    .Field("name", CardName(identifier))
                    .Field("desc", description)
                    .Field("primary", MultipleMemoryCards.PrimaryCard == identifier)
                    .Field("on", MultipleMemoryCards.IsConfigured(identifier))
                    .Field("dlc", (int)identifier >= (int)RunModifierScript.Identifier.Fusion_ViciousCicle)
                    .EndObject();
            }

            Publish(BridgeContract.Catalog.Cards, list.EndArray().ToString());
        }

        private void PublishSymbols()
        {
            Json list = new Json().BeginArray();
            foreach (string key in BridgeContract.SymbolKeys)
            {
                list.BeginObject()
                    .Field("id", key.ToLowerInvariant())
                    .Field("key", key)
                    .Field("name", key)
                    .EndObject();
            }

            Publish(BridgeContract.Catalog.Symbols, list.EndArray().ToString());
        }

        private void Publish(string name, string value)
        {
            value ??= string.Empty;
            if (sent.TryGetValue(name, out string previous) && previous == value)
            {
                return;
            }

            sent[name] = value;
            link.Publish(name, value);
        }
    }
}
