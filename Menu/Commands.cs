using System.Reflection;
using Laniakea;

namespace CloverMod.Menu;

/// <summary>
/// Sends button presses to the plugin, which runs them with <c>link.On</c>.
/// <para>Laniakea UI 1.3 raises a press for the game only from its built-in [Button]; CloverMod draws its own
/// buttons, so a press goes through the same internal call (<c>LaniakeaBridge.Pressed</c>, pinned to 1.3.0).
/// A press waits two frames so a value typed just before it has reached the game first.</para>
/// Every command is answered with a Result; when none comes within 3 seconds the status bar says so.
/// Commands the menu answers itself (shares, locks) are registered with <see cref="Local"/>.
/// </summary>
public static class Commands
{
    private const int DelayFrames = 2;
    private const long AnswerMilliseconds = 3000;
    private const long ConfirmMilliseconds = 6000;

    private static readonly MethodInfo? PressedMethod =
        typeof(LaniakeaBridge).GetMethod("Pressed", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(string)]);

    private static readonly Dictionary<string, Action> LocalHandlers = new(StringComparer.Ordinal);
    private static readonly List<(string Command, int Frames)> Queue = [];
    private static readonly Dictionary<string, long> Waiting = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, long> ArmedUntil = new(StringComparer.Ordinal);

    static Commands()
    {
        Live.Answered += message =>
        {
            Waiting.Remove(message.Command);
            if (message.Confirm)
            {
                ArmedUntil[message.Command] = Environment.TickCount64 + ConfirmMilliseconds;
            }
            else
            {
                ArmedUntil.Remove(message.Command);
            }
        };
    }

    /// <summary>A command the menu runs itself, without the game.</summary>
    public static void Local(string name, Action action) => LocalHandlers[name] = action;

    /// <summary>True while <paramref name="command"/> waits for its second press (CONFIRM, discard, achievements).</summary>
    public static bool Armed(string command) =>
        ArmedUntil.TryGetValue(command, out long until) && Environment.TickCount64 < until;

    /// <summary>Forget armed confirmations (the overlay was hidden, like the IMGUI menu on close).</summary>
    public static void Disarm() => ArmedUntil.Clear();

    public static void Press(string command)
    {
        if (LocalHandlers.TryGetValue(command, out Action? local))
        {
            local();
            return;
        }

        Queue.Add((command, DelayFrames));
    }

    /// <summary>Every frame on the menu thread.</summary>
    public static void Tick()
    {
        for (int i = 0; i < Queue.Count; i++)
        {
            (string command, int frames) = Queue[i];
            if (frames > 0)
            {
                Queue[i] = (command, frames - 1);
                continue;
            }

            Queue.RemoveAt(i--);
            Send(command);
        }

        long now = Environment.TickCount64;
        foreach ((string command, long since) in Waiting.ToList())
        {
            if (now - since > AnswerMilliseconds)
            {
                Waiting.Remove(command);
                Live.Say($"No answer from CloverPit for \"{command}\". Try again.", false, command);
            }
        }
    }

    private static void Send(string command)
    {
        LaniakeaBridge? bridge = Live.Bridge;
        if (bridge == null || !bridge.Connected)
        {
            Live.Say("CloverPit is not connected. Start the game with CloverMod first.", false, command);
            return;
        }

        if (PressedMethod == null)
        {
            Live.Say("This Laniakea version cannot send presses. CloverMod needs Laniakea 1.3.0.", false, command);
            return;
        }

        try
        {
            PressedMethod.Invoke(bridge, [command]);
            Waiting[command] = Environment.TickCount64;
        }
        catch (TargetInvocationException exception)
        {
            Live.Say($"Could not send \"{command}\": {exception.InnerException?.Message}", false, command);
        }
    }
}
