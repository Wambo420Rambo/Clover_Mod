using CloverMod.Menu.Controls;
using Laniakea;
using Cmd = CloverMod.Bridge.BridgeContract.Command;

namespace CloverMod.Menu.Pages;

// The tabs that are only "label, field, button" rows, 1:1 from CloverMenu.DrawCurrency / DrawMultipliers / DrawRates.
// Saved fields (with "= value") are the settings the plugin reads; "=> ..." members are views.

public sealed class CurrencyPage
{
    [Section("")]
    [SectionHeader("Coins")] public string CoinsHeader => "";

    [ActionRow("Amount", "Add", Cmd.AddCoins)] public string Coins = "1000";

    [ActionRow("10^ exponent", "Add power", Cmd.AddCoinPower)] public string CoinExponent = "10";

    [Note("Large values work, but extreme payouts can make the game's animations take a long time.", Tone.Warning)]
    public string CoinsNote => "";

    [SectionHeader("Clover tickets")] public string TicketsHeader => "";

    [ActionRow("Amount", "Add", Cmd.AddTickets)] public string Tickets = "100";
}

public sealed class MultipliersPage
{
    [Section("")]
    [SectionHeader("Pattern multiplier")] public string PatternHeader => "";

    [ActionRow("Amount", "Add", Cmd.AddPatternMultiplier)] public string Pattern = "1";

    [ActionRow("10^ exponent", "Add power", Cmd.AddPatternMultiplierPower)] public string PatternExponent = "10";

    [Note("Adds to the multiplier applied to every pattern payout.")] public string PatternNote => "";

    [SectionHeader("Symbol multiplier")] public string SymbolHeader => "";

    [ActionRow("Amount", "Add", Cmd.AddSymbolMultiplier)] public string Symbol = "1";

    [ActionRow("10^ exponent", "Add power", Cmd.AddSymbolMultiplierPower)] public string SymbolExponent = "10";

    [Note("Adds to the multiplier applied to every symbol payout.")] public string SymbolNote => "";
}

public sealed class RatesPage
{
    [Section("")]
    [SectionHeader("Interest rate")] public string InterestHeader => "";

    [ActionRow("Percent (0-100)", "Set", Cmd.SetInterest)] public string Interest = "1";

    [Note("Coins earn this percentage in interest between rounds.")] public string InterestNote => "";

    [SectionHeader("666 chance")] public string SixHeader => "";

    [ActionRow("666 %", "Set maximum", Cmd.SetSixMaximum, "Set chance", Cmd.SetSixChance)] public string SixChance = "30";

    [Note("The maximum must be at least as high as the chance you want. Raise the maximum first.")] public string SixNote => "";

    [SectionHeader("Run values")] public string RunHeader => "";

    [ActionRow("Red-button mult.", "Set", Cmd.SetRedButton)] public string RedButton = "1";

    [Note("Multiplier applied when the red button is activated.")] public string RedButtonNote => "";

    [ActionRow("Ascension count", "Set", Cmd.SetAscension)] public string Ascension = "10";

    [Note("Saved good-ending count. Some unlocks depend on it.")] public string AscensionNote => "";
}

public sealed class PatternsPage
{
    [Section("")]
    [SectionHeader("Pattern coin values to add")] public string Header => "";

    [ActionRow("3 horizontal", "Add", Cmd.AddPatternPrefix + "Horizontal3", "10^x", Cmd.AddPatternPowerPrefix + "Horizontal3")] public string Horizontal3 = "1";
    [ActionRow("4 horizontal", "Add", Cmd.AddPatternPrefix + "Horizontal4", "10^x", Cmd.AddPatternPowerPrefix + "Horizontal4")] public string Horizontal4 = "1";
    [ActionRow("5 horizontal", "Add", Cmd.AddPatternPrefix + "Horizontal5", "10^x", Cmd.AddPatternPowerPrefix + "Horizontal5")] public string Horizontal5 = "1";
    [ActionRow("3 vertical", "Add", Cmd.AddPatternPrefix + "Vertical3", "10^x", Cmd.AddPatternPowerPrefix + "Vertical3")] public string Vertical3 = "1";
    [ActionRow("3 diagonal", "Add", Cmd.AddPatternPrefix + "Diagonal3", "10^x", Cmd.AddPatternPowerPrefix + "Diagonal3")] public string Diagonal3 = "1";
    [ActionRow("Pyramid", "Add", Cmd.AddPatternPrefix + "Pyramid", "10^x", Cmd.AddPatternPowerPrefix + "Pyramid")] public string Pyramid = "1";
    [ActionRow("Pyramid inverted", "Add", Cmd.AddPatternPrefix + "PyramidInverted", "10^x", Cmd.AddPatternPowerPrefix + "PyramidInverted")] public string PyramidInverted = "1";
    [ActionRow("Triangle", "Add", Cmd.AddPatternPrefix + "Triangle", "10^x", Cmd.AddPatternPowerPrefix + "Triangle")] public string Triangle = "1";
    [ActionRow("Triangle inverted", "Add", Cmd.AddPatternPrefix + "TriangleInverted", "10^x", Cmd.AddPatternPowerPrefix + "TriangleInverted")] public string TriangleInverted = "1";
    [ActionRow("Eye", "Add", Cmd.AddPatternPrefix + "Eye", "10^x", Cmd.AddPatternPowerPrefix + "Eye")] public string Eye = "1";
    [ActionRow("Jackpot", "Add", Cmd.AddPatternPrefix + "Jackpot", "10^x", Cmd.AddPatternPowerPrefix + "Jackpot")] public string Jackpot = "1";

    [Note("Add / 10^x on a row adds only that pattern. The buttons below add every row at once.")] public string RowNote => "";

    [Buttons("Add all values", Cmd.AddPatternValues, "Add all 10^x", Cmd.AddPatternPowers)] public string AddButtons => "";

    [Note("Exponential mode accepts whole-number exponents from 0 to 300.", Tone.Warning)] public string ExponentNote => "";
}
