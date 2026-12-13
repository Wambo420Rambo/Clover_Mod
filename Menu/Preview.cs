using Laniakea;

namespace CloverMod.Menu;

/// <summary>The --preview walk: every page and tab once, with the log in preview.log (developer check).</summary>
public static class Preview
{
    private static readonly (string Page, string? Tab)[] Stops =
    [
        ("Currency", null), ("Multipliers", null), ("Rates & 666", null), ("Charms", null), ("Memory Cards", null),
        ("Symbols", null), ("Patterns", null), ("Run", null), ("Extras", "General"), ("Extras", "Speed & QoL"),
        ("Charms", "*scrolled"),
    ];

    /// <summary>More demo rows, so the charm list has something to scroll.</summary>
    private static readonly string[] DemoCharms =
    [
        "Lucky Cat", "Horseshoe", "Four Leaf Clover", "Red Dice", "Golden Pepper", "Old Coin", "Broken Mirror",
        "Rabbit Foot", "Ladybug", "Wishbone",
    ];

    public static void Start(LaniakeaApp<Settings> menu)
    {
        // Stand-in values in the shape the plugin publishes, so every page shows what it shows in a run.
        Live.Demo = new Dictionary<string, string>
        {
            [Bridge.BridgeContract.Live.InRun] = "true",
            [Bridge.BridgeContract.Live.Coins] = "4.81M",
            [Bridge.BridgeContract.Live.Tickets] = "37",
            [Bridge.BridgeContract.Live.Spins] = "3",
            [Bridge.BridgeContract.Live.Paused] = "true",
            [Bridge.BridgeContract.Live.CharmSlots] = "6",
            [Bridge.BridgeContract.Live.Drawers] = "2 / 4 unlocked, 1 in use",
            [Bridge.BridgeContract.Live.CanUndo] = "true",
            [Bridge.BridgeContract.Live.UndoDescription] = "Coins +1000",
            [Bridge.BridgeContract.Live.Version] = "3.0.0",
            [Bridge.BridgeContract.Live.LuckMaximum] = "15",
            [Bridge.BridgeContract.Live.PrimaryCard] = "First Love",
            [Bridge.BridgeContract.Live.SavedExtras] = "2",
            [Bridge.BridgeContract.Live.ActiveExtras] = "2",
            [Bridge.BridgeContract.Live.RunDetails] =
                "Deadline level: 3  |  Round 2 of 3\nDeposit: 1,250  |  Debt: 4,000\nActivation luck: 1  |  Store luck: 1\nSeed: 7F3A-22C1",
            [Bridge.BridgeContract.Catalog.Charms] =
                "[" +
                "{\"id\":\"Skeleton_Head\",\"name\":\"Skeleton Head\",\"state\":\"EQUIPPED\",\"owned\":true,\"equipped\":true,\"drawer\":false,\"unlocked\":true,\"mod\":\"none\",\"modName\":\"None\",\"chargesUsed\":0,\"chargesMax\":0}," +
                "{\"id\":\"Skeleton_Arm1\",\"name\":\"Skeleton Arm1\",\"state\":\"DRAWER\",\"owned\":true,\"equipped\":false,\"drawer\":true,\"unlocked\":true,\"mod\":\"none\",\"modName\":\"None\",\"chargesUsed\":0,\"chargesMax\":0}," +
                "{\"id\":\"Skeleton_Arm2\",\"name\":\"Skeleton Arm2\",\"state\":\"UNLOCKED\",\"owned\":true,\"equipped\":false,\"drawer\":false,\"unlocked\":true,\"mod\":\"symbolMultiplier\",\"modName\":\"Symbol mult.\",\"chargesUsed\":0,\"chargesMax\":0}," +
                "{\"id\":\"Skeleton_Leg1\",\"name\":\"Skeleton Leg1\",\"state\":\"UNLOCKED\",\"owned\":true,\"equipped\":false,\"drawer\":false,\"unlocked\":true,\"mod\":\"gambler\",\"modName\":\"Gambler\",\"chargesUsed\":0,\"chargesMax\":0}," +
                "{\"id\":\"Skeleton_Leg2\",\"name\":\"Skeleton Leg2\",\"state\":\"LOCKED\",\"owned\":true,\"equipped\":false,\"drawer\":false,\"unlocked\":false,\"mod\":\"none\",\"modName\":\"None\",\"chargesUsed\":0,\"chargesMax\":0}" +
                string.Concat(DemoCharms.Select(name =>
                    ",{\"id\":\"" + name.Replace(' ', '_') + "\",\"name\":\"" + name + "\",\"state\":\"UNLOCKED\",\"owned\":true,\"equipped\":false,\"drawer\":false,\"unlocked\":true,\"mod\":\"none\",\"modName\":\"None\",\"chargesUsed\":0,\"chargesMax\":0}")) +
                "]",
            [Bridge.BridgeContract.Catalog.Cards] =
                "[" +
                "{\"id\":\"FirstLove\",\"name\":\"First Love\",\"desc\":\"Start every run with more coins.\",\"primary\":true,\"on\":true,\"dlc\":false}," +
                "{\"id\":\"Candle\",\"name\":\"Candle\",\"desc\":\"Charms recharge a little faster.\",\"primary\":false,\"on\":true,\"dlc\":false}," +
                "{\"id\":\"LetsGoGambling\",\"name\":\"Lets Go Gambling\",\"desc\":\"More spins, higher stakes.\",\"primary\":false,\"on\":true,\"dlc\":false}," +
                "{\"id\":\"HeartBreak\",\"name\":\"Heart Break\",\"desc\":\"Lose a charm, gain a ticket.\",\"primary\":false,\"on\":false,\"dlc\":false}," +
                "{\"id\":\"ViciousCircles\",\"name\":\"Vicious Circles\",\"desc\":\"Patterns repeat once more.\",\"primary\":false,\"on\":false,\"dlc\":true}" +
                "]",
        };
        Live.Say("Click again within 6 seconds to discard Skeleton Head.", false);
        menu.Loaded += () => menu.Set(s =>
        {
            s.Charms.Selected = "Skeleton_Head";
            s.Extras.HideFromCapture = false; // the preview is screenshotted
            s.Charms.Slots = "2";
            s.Cards.Selected = "Candle";
        });

        string path = Path.Combine(AppContext.BaseDirectory, "preview.log");
        File.WriteAllText(path, string.Empty);
        void Write(string line)
        {
            lock (Stops)
            {
                File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff ") + line + Environment.NewLine);
            }
        }

        foreach (LogEntry entry in menu.Log.Entries)
        {
            Write(entry.ToString() ?? string.Empty);
        }

        menu.Log.Written += entry => Write(entry.ToString() ?? string.Empty);
        menu.ErrorReported += error => Write("ERROR " + error);
        System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        int stop = 0;
        menu.Frame += () =>
        {
            if (clock.ElapsedMilliseconds < 1500)
            {
                return;
            }

            clock.Restart();

            if (stop < Stops.Length)
            {
                (string page, string? tab) = Stops[stop++];
                if (tab == "*scrolled")
                {
                    // The charm buttons further down: the same page, scrolled by the scroll bar's code.
                    menu.ShowPage(page);
                    Layout.PitLayout.PreviewScroll = 470f;
                }
                else
                {
                    menu.ShowPage(page, tab);
                }

                Write($"page {page}{(tab != null ? " / " + tab : string.Empty)}");
            }
            else if (stop++ == Stops.Length)
            {
                Write("walk done");
            }
        };
    }
}
