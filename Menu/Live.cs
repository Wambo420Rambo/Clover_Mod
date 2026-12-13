using System.Text.Json;
using CloverMod.Bridge;
using Laniakea;

namespace CloverMod.Menu;

/// <summary>A charm as the plugin lists it (Catalog.Charms).</summary>
public sealed record CharmEntry(
    string Id, string Name, string State, bool Owned, bool Equipped, bool Drawer, bool Unlocked,
    string Mod, string ModName, int ChargesUsed, int ChargesMax);

/// <summary>A memory card as the plugin lists it (Catalog.Cards).</summary>
public sealed record CardEntry(string Id, string Name, string Desc, bool Primary, bool On, bool Dlc);

/// <summary>The status bar's message: the plugin's answer to a command, or the menu's own.</summary>
public sealed record StatusMessage(string Text, bool Ok, bool Confirm, string Command);

/// <summary>
/// What the plugin publishes, read from the bridge. Every value falls back to empty while CloverPit is not
/// connected. Catalogs are parsed once per change. Menu thread only.
/// </summary>
public static class Live
{
    private static string? charmsJson;
    private static string? cardsJson;
    private static string? lastResult;
    private static bool resultPrimed;
    private static bool wasConnected;

    public static LaniakeaBridge? Bridge { get; set; }

    /// <summary>Values that stand in for the game (the --preview check only).</summary>
    public static Dictionary<string, string>? Demo { get; set; }

    public static bool Connected => Demo != null || Bridge?.Connected == true;

    public static string Text(string name)
    {
        if (Demo != null)
        {
            return Demo.TryGetValue(name, out string? value) ? value : string.Empty;
        }

        return Bridge == null ? string.Empty : Bridge.Value(name, string.Empty) ?? string.Empty;
    }

    public static bool Flag(string name) => Demo != null ? Text(name) == "true" : Bridge != null && Bridge.Value(name, false);

    public static bool InRun => Flag(BridgeContract.Live.InRun);
    public static string Coins => Text(BridgeContract.Live.Coins);
    public static string Tickets => Text(BridgeContract.Live.Tickets);
    public static string Spins => Text(BridgeContract.Live.Spins);
    public static string Status => Text(BridgeContract.Live.Status);
    public static string RunDetails => Text(BridgeContract.Live.RunDetails);
    public static string CharmSlots => Text(BridgeContract.Live.CharmSlots);

    public static string Drawers => Text(BridgeContract.Live.Drawers);
    public static bool CanUndo => Flag(BridgeContract.Live.CanUndo);
    public static string UndoDescription => Text(BridgeContract.Live.UndoDescription);
    public static bool Paused => Flag(BridgeContract.Live.Paused);
    public static string PrimaryCard => Text(BridgeContract.Live.PrimaryCard);
    public static string SavedExtras => Text(BridgeContract.Live.SavedExtras);
    public static string ActiveExtras => Text(BridgeContract.Live.ActiveExtras);
    public static string LuckMaximum => Connected ? Text(BridgeContract.Live.LuckMaximum) : "15";

    public static IReadOnlyList<CharmEntry> Charms { get; private set; } = [];

    public static IReadOnlyList<CardEntry> Cards { get; private set; } = [];

    /// <summary>The last message, shown in the status bar.</summary>
    public static StatusMessage Message { get; private set; } = new("Ready.", true, false, string.Empty);

    /// <summary>A new answer from the plugin arrived (for the no-answer check and confirm buttons).</summary>
    public static event Action<StatusMessage>? Answered;

    /// <summary>Shows a message of the menu's own (a local action, a check before sending).</summary>
    public static void Say(string text, bool ok, string command = "")
    {
        Message = new StatusMessage(text, ok, false, command);
    }

    /// <summary>Every frame on the menu thread.</summary>
    public static void Tick()
    {
        bool connected = Connected;
        if (connected != wasConnected)
        {
            wasConnected = connected;
            resultPrimed = false;
            if (!connected)
            {
                Charms = [];
                Cards = [];
                charmsJson = cardsJson = null;
            }
        }

        if (!connected)
        {
            return;
        }

        ReadResult();
        string charms = Text(BridgeContract.Catalog.Charms);
        if (charms != charmsJson)
        {
            charmsJson = charms;
            Charms = Parse(charms, ReadCharm);
        }

        string cards = Text(BridgeContract.Catalog.Cards);
        if (cards != cardsJson)
        {
            cardsJson = cards;
            Cards = Parse(cards, ReadCard);
        }
    }

    private static void ReadResult()
    {
        string json = Text(BridgeContract.Result);
        if (!resultPrimed)
        {
            // An answer from before this connection is old news.
            resultPrimed = true;
            lastResult = json;
            return;
        }

        if (json == lastResult || string.IsNullOrEmpty(json))
        {
            return;
        }

        lastResult = json;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            StatusMessage message = new(
                Str(root, "msg"),
                Bool(root, "ok"),
                Bool(root, "confirm"),
                Str(root, "cmd"));
            Message = message;
            Answered?.Invoke(message);
        }
        catch (JsonException)
        {
            // Not an answer we understand.
        }
    }

    private static IReadOnlyList<T> Parse<T>(string json, Func<JsonElement, T> read)
    {
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            List<T> list = [];
            foreach (JsonElement item in document.RootElement.EnumerateArray())
            {
                list.Add(read(item));
            }

            return list;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return [];
        }
    }

    private static CharmEntry ReadCharm(JsonElement e) => new(
        Str(e, "id"), Str(e, "name"), Str(e, "state"), Bool(e, "owned"), Bool(e, "equipped"), Bool(e, "drawer"),
        Bool(e, "unlocked"), Str(e, "mod"), Str(e, "modName"), Int(e, "chargesUsed"), Int(e, "chargesMax"));

    private static CardEntry ReadCard(JsonElement e) => new(
        Str(e, "id"), Str(e, "name"), Str(e, "desc"), Bool(e, "primary"), Bool(e, "on"), Bool(e, "dlc"));

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.True;

    private static int Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : 0;
}
