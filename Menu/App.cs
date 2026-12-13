using Laniakea;

namespace CloverMod.Menu;

/// <summary>The running menu, for controls that change other settings than their own (shares, locks).</summary>
public static class App
{
    public static LaniakeaApp<Settings>? Menu { get; set; }

    public static Settings? Settings => Menu?.Settings;

    /// <summary>Changes settings between frames, like a click would (saved, sent to the game).</summary>
    public static void Set(Action<Settings> change) => Menu?.Set(change);
}
