using System.Runtime.CompilerServices;
using CloverMod.Bridge;
using CloverMod.Menu.Look;
using CloverMod.Menu.Pages;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Controls;

// ---------------------------------------------------------------------------------------------------------------
// SymbolChanceRow: a symbol's spawn chance with its game icon, the field and the Lock box.

/// <summary><c>[SymbolChance("Lemon")] public string ChanceLemon = "20";</c> — the lock is the page's LockLemon.</summary>
public sealed class SymbolChanceAttribute(string key, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new SymbolChanceControl(key);
    }
}

public sealed class SymbolChanceControl(string key) : Control<string>
{
    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => Widgets.RowHeight;

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        Painter painter = context.Painter;
        SymbolsPage? page = App.Settings?.Symbols;
        PitPaint.Fit(painter, BridgeContract.Art.SymbolPrefix + key, new Rect(b.X, b.Y + 2f, 21f, 21f));
        Widgets.Label(painter, new Rect(b.X + 28f, b.Y, 80f, Widgets.RowHeight), key);

        float fieldX = b.X + 111f;
        string text = value ?? string.Empty;
        if (Widgets.Field(context, new Rect(fieldX, b.Y, 82f, Widgets.RowHeight), ref text, "chance", maxLength: 16))
        {
            value = text;
            if (page != null && SymbolsPage.TryChance(text, out float chance) && chance >= 0f && chance <= 100f)
            {
                App.Set(s => s.Symbols.Adjust(key, chance));
            }
        }

        bool locked = page?.IsLocked(key) == true;
        float lockX = b.X + 201f;
        float size = Widgets.CheckSize;
        Rect lockArea = new(lockX, b.Y, size + 8f + Painter.Measure(TextStyle.Body, "Lock").X, Widgets.RowHeight);
        if (context.Clicked(lockArea, out bool hovered, "lock"))
        {
            App.Set(s => s.Symbols.SetLocked(key, !locked));
        }

        Widgets.PaintCheck(painter, new Rect(lockX, b.Y + (Widgets.RowHeight - size) / 2f, size, size), locked, hovered);
        Widgets.Label(painter, new Rect(lockX + 25f, b.Y, 40f, Widgets.RowHeight), "Lock", hovered ? PitTheme.Orange : PitTheme.Ash);
        if (locked)
        {
            PitPaint.Fit(painter, BridgeContract.Art.Lock, new Rect(lockX + 63f, b.Y + 4f, 15f, 15f));
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------
// KeyRow: the IMGUI HotkeyRow — the key, and Change / Press key... to capture a new one.

/// <summary><c>[KeyRow("Menu")] public string MenuKey = "M";</c> — a Unity KeyCode name, as the plugin's config.</summary>
public sealed class KeyRowAttribute(string label, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new KeyRowControl(label);
    }
}

public sealed class KeyRowControl(string label) : Control<string>
{
    /// <summary>Laniakea keys and the Unity KeyCode names CloverPit's config uses; the specific keys first.</summary>
    private static readonly (Key Key, string Unity)[] Map = BuildMap();

    private static KeyRowControl? capturing;
    private readonly HashSet<Key> held = [];

    /// <summary>True while a hotkey row waits for a key (the "Press a key now" hint).</summary>
    public static bool Capturing => capturing != null;

    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => Widgets.RowHeight;

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        Painter painter = context.Painter;
        Widgets.Label(painter, new Rect(b.X, b.Y, Widgets.LabelWidth, Widgets.RowHeight), label);
        Widgets.Label(painter, new Rect(b.X + Widgets.LabelWidth, b.Y, 120f, Widgets.RowHeight), value ?? string.Empty, PitTheme.Ash);

        bool mine = capturing == this;
        float width = Widgets.ButtonFor("Press key...");
        Rect button = new(b.Right - width, b.Y, width, Widgets.RowHeight);
        if (Widgets.Button(context, button, mine ? "Press key..." : "Change", "change"))
        {
            if (mine)
            {
                Stop(context);
                return;
            }

            capturing = this;
            held.Clear();
            foreach ((Key key, _) in Map)
            {
                if (context.IsKeyDown(key))
                {
                    held.Add(key);
                }
            }

            if (context.IsKeyDown(Key.Escape))
            {
                held.Add(Key.Escape);
            }

            context.StartKeyCapture();
            return;
        }

        if (!mine)
        {
            return;
        }

        context.StartKeyCapture(); // keeps the menu key quiet while waiting
        if (context.IsKeyDown(Key.Escape))
        {
            if (held.Add(Key.Escape))
            {
                Stop(context);
                Live.Say("Key rebinding cancelled.", false);
            }

            return;
        }

        held.Remove(Key.Escape);
        foreach ((Key key, string unity) in Map)
        {
            if (!context.IsKeyDown(key))
            {
                held.Remove(key);
                continue;
            }

            if (!held.Add(key))
            {
                continue;
            }

            value = unity;
            Stop(context);
            return;
        }
    }

    private void Stop(ControlContext context)
    {
        capturing = null;
        held.Clear();
        context.StopKeyCapture();
    }

    private static (Key, string)[] BuildMap()
    {
        List<(Key, string)> map =
        [
            (Key.Mouse1, "Mouse0"), (Key.Mouse2, "Mouse1"), (Key.Mouse3, "Mouse2"), (Key.Mouse4, "Mouse3"), (Key.Mouse5, "Mouse4"),
            (Key.Backspace, "Backspace"), (Key.Tab, "Tab"), (Key.Enter, "Return"), (Key.Pause, "Pause"), (Key.CapsLock, "CapsLock"),
            (Key.Space, "Space"), (Key.PageUp, "PageUp"), (Key.PageDown, "PageDown"), (Key.End, "End"), (Key.Home, "Home"),
            (Key.Left, "LeftArrow"), (Key.Up, "UpArrow"), (Key.Right, "RightArrow"), (Key.Down, "DownArrow"),
            (Key.PrintScreen, "Print"), (Key.Insert, "Insert"), (Key.Delete, "Delete"),
            (Key.NumPadMultiply, "KeypadMultiply"), (Key.NumPadAdd, "KeypadPlus"), (Key.NumPadSubtract, "KeypadMinus"),
            (Key.NumPadDecimal, "KeypadPeriod"), (Key.NumPadDivide, "KeypadDivide"),
            (Key.NumLock, "Numlock"), (Key.ScrollLock, "ScrollLock"),
            (Key.LeftShift, "LeftShift"), (Key.RightShift, "RightShift"), (Key.LeftCtrl, "LeftControl"), (Key.RightCtrl, "RightControl"),
            (Key.LeftAlt, "LeftAlt"), (Key.RightAlt, "RightAlt"),
            (Key.Semicolon, "Semicolon"), (Key.Plus, "Equals"), (Key.Comma, "Comma"), (Key.Minus, "Minus"), (Key.Period, "Period"),
            (Key.Slash, "Slash"), (Key.Backtick, "BackQuote"), (Key.LeftBracket, "LeftBracket"), (Key.Backslash, "Backslash"),
            (Key.RightBracket, "RightBracket"), (Key.Quote, "Quote"),
        ];

        for (int i = 0; i <= 9; i++)
        {
            map.Add((Key.D0 + i, "Alpha" + i));
            map.Add((Key.NumPad0 + i, "Keypad" + i));
        }

        for (char c = 'A'; c <= 'Z'; c++)
        {
            map.Add((Key.A + (c - 'A'), c.ToString()));
        }

        for (int i = 1; i <= 15; i++)
        {
            map.Add((Key.F1 + (i - 1), "F" + i));
        }

        // The plain Shift/Ctrl/Alt come last: the left/right key wins when both report down.
        map.Add((Key.Shift, "LeftShift"));
        map.Add((Key.Ctrl, "LeftControl"));
        map.Add((Key.Alt, "LeftAlt"));
        return [.. map];
    }
}
