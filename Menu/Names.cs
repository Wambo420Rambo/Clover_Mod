namespace CloverMod.Menu;

/// <summary>The display names the IMGUI menu uses (InputParsing in the plugin), for the menu's own labels.</summary>
public static class Names
{
    /// <summary>The selected charm in the Charms tab, if the game lists it.</summary>
    public static CharmEntry? SelectedCharm
    {
        get
        {
            string id = App.Settings?.Charms.Selected ?? string.Empty;
            return id.Length == 0 ? null : Live.Charms.FirstOrDefault(c => c.Id == id);
        }
    }

    public static string Modifier(string key) => key switch
    {
        "symbolMultiplier" => "Symbol mult.",
        "patternMultiplier" => "Pattern mult.",
        "cloverTicket" => "Clover ticket",
        _ => Capital(key),
    };

    public static string Pattern(string key) => key switch
    {
        "Horizontal3" => "3 horizontal",
        "Horizontal4" => "4 horizontal",
        "Horizontal5" => "5 horizontal",
        "Vertical3" => "3 vertical",
        "Diagonal3" => "3 diagonal",
        "PyramidInverted" => "Pyramid inverted",
        "TriangleInverted" => "Triangle inverted",
        _ => key,
    };

    public static string Capital(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
}
