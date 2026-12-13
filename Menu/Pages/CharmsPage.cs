using CloverMod.Menu.Controls;
using Laniakea;
using Cmd = CloverMod.Bridge.BridgeContract.Command;

namespace CloverMod.Menu.Pages;

/// <summary>The Charms tab, 1:1 from CloverMenu.DrawCharms and DrawCharmBrowser.</summary>
public sealed class CharmsPage
{
    [Section("")]
    [SectionHeader("Charm browser")] public string BrowserHeader => "";

    /// <summary>The selected charm's id; the plugin's charm actions use it.</summary>
    [CharmList] public string Selected = "";

    [Note("Choose a charm above to unlock, equip, recharge, or change its modifier.", ShowIf = "!HasCharm")]
    public string ChooseNote => "";

    [Buttons("Refresh list", Cmd.RefreshCharms, "Recharge all", Cmd.RechargeAllCharms, ShowIf = "!HasCharm")]
    public string NoSelectionButtons => "";

    [Note(Tone.Warning, ShowIf = "HasCharm")]
    public string SelectedName => "Selected: " + (Charm?.Name ?? string.Empty);

    [Note(ShowIf = "HasCharm")]
    public string SelectedState
    {
        get
        {
            CharmEntry? charm = Charm;
            if (charm == null)
            {
                return string.Empty;
            }

            string charges = charm.ChargesMax > 0
                ? $" | Charges {Math.Max(0, charm.ChargesMax - charm.ChargesUsed)}/{charm.ChargesMax}"
                : string.Empty;
            return $"Owned: {YesNo(charm.Owned)} | Equipped: {YesNo(charm.Equipped)} | Drawer: {YesNo(charm.Drawer)} | Unlocked: {YesNo(charm.Unlocked)}{charges}";
        }
    }

    [Buttons(
        "Unlock selected", Cmd.UnlockCharm,
        "Equip selected", Cmd.EquipCharm,
        "Put in drawer", Cmd.PutCharmInDrawer,
        Fill = true, Primary = 1, ShowIf = "HasCharm")]
    public string CharmButtons => "";

    [Note("Equip takes a DRAWER charm out of its drawer into a free slot. Put in drawer moves the charm into the first free unlocked drawer.", ShowIf = "HasCharm")]
    public string CharmButtonsNote => "";

    [Buttons("Recharge selected", Cmd.RechargeCharm, "Recharge all", Cmd.RechargeAllCharms, Fill = true, ShowIf = "HasCharm")]
    public string RechargeButtons => "";

    [Note("Modifier for selected charm", ShowIf = "HasCharm")] public string ModifierNote => "";

    /// <summary>The modifier to give the selected charm (sent with SetCharmModifier).</summary>
    [ModifierChips(ShowIf = "HasCharm")] public string Modifier = "none";

    [Buttons(
        "Discard selected charm", Cmd.DiscardCharm,
        ArmedText = "Click again: discard selected charm",
        Note = "Discard returns the selected charm to the unbought pool and can trigger vanilla discard effects. This cannot be undone.",
        ShowIf = "HasCharm")]
    public string DiscardButton => "";

    [SectionHeader("Charm slots")] public string SlotsHeader => "";

    [Note] public string BaseSlots => "Base charm slots: " + (Live.Connected && Live.CharmSlots.Length > 0 ? Live.CharmSlots : "unavailable");

    [ActionRow("Slots", "Add", Cmd.AddCharmSlots, "Set total", Cmd.SetCharmSlots)] public string Slots = "1";

    [Note("Adds slots or sets the total number of charm slots. Keep totals under 50; higher values can break the vanilla charm UI.", Tone.Warning)]
    public string SlotsNote => "";

    [Buttons("Unlock all charms", Cmd.UnlockAllCharms, "Equip corpse pieces", Cmd.EquipCorpsePieces)] public string SlotButtons => "";

    [SectionHeader("Drawers")] public string DrawersHeader => "";

    [Note] public string DrawersState => "Drawers: " + (Live.Connected && Live.Drawers.Length > 0 ? Live.Drawers : "only in a run");

    [Buttons("Unlock drawers", Cmd.UnlockDrawers, Note = "Opens all four drawers, as the drawer keys would. Stays unlocked in your save.")]
    public string DrawerButtons => "";

    [SectionHeader("Store")] public string StoreHeader => "";

    [ActionRow("Free restocks", "Set", Cmd.SetFreeRestocks)] public string Restocks = "25";

    [Note("Number of free store rerolls available.")] public string RestocksNote => "";


    /// <summary>A charm is selected and the game lists it.</summary>
    public bool HasCharm => Charm != null;

    private CharmEntry? Charm => Selected.Length == 0 ? null : Live.Charms.FirstOrDefault(c => c.Id == Selected);

    private static string YesNo(bool value) => value ? "yes" : "no";
}

/// <summary>The Memory Cards tab, 1:1 from CloverMenu.DrawMemoryCards.</summary>
public sealed class CardsPage
{
    [Section("")]
    [SectionHeader("Multiple memory cards")] public string MultipleHeader => "";

    [CheckBox("Enable extra memory cards")] public bool Enabled;

    [Note]
    public string Counts =>
        $"Primary card: {(Live.Connected && Live.PrimaryCard.Length > 0 ? Live.PrimaryCard : "None")}  |  saved extras: {Count(Live.SavedExtras)}  |  active extras this run: {Count(Live.ActiveExtras)}";

    [Note("PRIMARY = the card CloverPit chose for this run. It is locked. ON = enabled as an extra card. OFF = not enabled. Click an ON/OFF card to toggle it. Your selection is saved for future runs.", Tone.Warning)]
    public string Legend => "";

    [Note("Enabling every card can glitch or break the run because some card rules overlap. Enable only the cards you actually need.", Tone.Warning)]
    public string OverlapNote => "";

    [Note("Turning a card OFF stops its ongoing rule. One-time bonuses already received (tickets, slots, starting coins) stay for this run.", Tone.Warning)]
    public string OffNote => "";

    [Note("Extra cards are currently OFF. Turn on 'Enable extra memory cards' to activate the cards marked ON.", Tone.Warning, ShowIf = "!Enabled")]
    public string DisabledNote => "";

    [Buttons("Select all available", Cmd.SelectAllCards, "Clear all", Cmd.ClearAllCards)] public string SelectButtons => "";

    [SectionHeader("Available cards")] public string AvailableHeader => "";

    /// <summary>The card the last click was on; ToggleCard turns it on or off.</summary>
    [CardList] public string Selected = "";

    [SectionHeader("Memory card counts")] public string CountsHeader => "";

    [CheckBox("Unlimited memory cards (owned counts do not decrease)")] public bool Unlimited;

    [Note("Owned copies are spent when a card is used. Win count is the card's saved victory total.")] public string CountsNote => "";

    [ActionRow("Set owned copies", "Set all", Cmd.SetCardCopies)] public string Copies = "999";

    [ActionRow("Set win count", "Set all", Cmd.SetCardWins)] public string Wins = "10";

    private static string Count(string value) => string.IsNullOrEmpty(value) ? "0" : value;
}
