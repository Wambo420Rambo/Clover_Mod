using CloverMod.Menu.Pages;
using Laniakea;

namespace CloverMod.Menu;

/// <summary>
/// The CloverMod menu: the nine tabs of the IMGUI menu, in the same order, each a page. The plugin reads the
/// fields as "Page.Field" (Currency.Coins, Symbols.ChanceLemon, ...): every name is in BridgeContract.Setting,
/// and BridgeContractTests check both sides. Rows are only CloverMod's own controls.
/// </summary>
public sealed class Settings
{
    [Page("Currency")]
    public CurrencyPage Currency = new();

    [Page("Multipliers")]
    public MultipliersPage Multipliers = new();

    [Page("Rates & 666")]
    public RatesPage Rates = new();

    [Page("Charms")]
    public CharmsPage Charms = new();

    [Page("Memory Cards")]
    public CardsPage Cards = new();

    [Page("Symbols")]
    public SymbolsPage Symbols = new();

    [Page("Patterns")]
    public PatternsPage Patterns = new();

    [Page("Run")]
    public RunPage Run = new();

    [Page("Extras")]
    public ExtrasPage Extras = new();
}

/// <summary>Commands the menu runs itself; they never reach the game.</summary>
public static class LocalCommand
{
    public const string ShareEqually = "Local.ShareEqually";
    public const string UnlockChances = "Local.UnlockChances";
}
