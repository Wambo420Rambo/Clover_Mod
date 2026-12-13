using System.Numerics;
using CloverMod.Bridge;
using CloverMod.Menu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Controls;

/// <summary>How a CloverMod button looks.</summary>
public enum ButtonKind
{
    /// <summary>The game's surgery-button frame, white upper-case text.</summary>
    Normal,

    /// <summary>Solid orange with black text (APPLY, the main action).</summary>
    Primary,

    /// <summary>Solid red, for what cannot be undone.</summary>
    Danger,
}

/// <summary>How a note reads: the IMGUI menu's muted, warning, danger and plain styles.</summary>
public enum Tone
{
    Muted,
    Warning,
    Danger,

    /// <summary>Paper text (the IMGUI status style).</summary>
    Box,

    /// <summary>Green, like a successful status message (totals, live run values).</summary>
    Ok,
}

/// <summary>The pieces every CloverMod control is drawn from (sizes in the mockups' 1x pixels).</summary>
public static class Widgets
{
    public const float RowHeight = 25f;
    public const float LabelWidth = 128f;
    public const float ButtonWidth = 72f;
    public const float Gap = 8f;
    public const float LineHeight = 15f;
    public const float CheckSize = 18f;

    /// <summary>A button. True on the click.</summary>
    public static bool Button(ControlContext context, Rect area, string label, string part, ButtonKind kind = ButtonKind.Normal, bool enabled = true)
    {
        bool hovered = false;
        bool clicked = enabled && context.Clicked(area, out hovered, part);
        PaintButton(context.Painter, area, label, kind, hovered && enabled, active: false, enabled);
        return clicked;
    }

    /// <summary>A button wide enough for its text (at least <see cref="ButtonWidth"/>).</summary>
    public static float ButtonFor(string label) => MathF.Max(ButtonWidth, Painter.Measure(TextStyle.Body, label.ToUpperInvariant()).X + 28f);

    public static void PaintButton(Painter painter, Rect area, string label, ButtonKind kind, bool hovered, bool active, bool enabled = true)
    {
        Rect r = PitPaint.Snap(area);
        string text = label.ToUpperInvariant();
        switch (kind)
        {
            case ButtonKind.Primary:
                PitPaint.Fill(painter, r, hovered ? Laniakea.Theme.Rgb(0xFFA040) : PitTheme.Orange);
                painter.Text(TextStyle.Body, r, text, PitTheme.Black, Align.Center);
                return;
            case ButtonKind.Danger:
                PitPaint.Fill(painter, r, hovered ? Laniakea.Theme.Rgb(0xE23A2C) : PitTheme.Danger);
                PitPaint.Outline(painter, r, Laniakea.Theme.Rgb(0xFF6A5A), 1f);
                painter.Text(TextStyle.Body, r, text, PitTheme.Paper, Align.Center);
                return;
        }

        Vector4 frame = !enabled ? PitTheme.DarkAsh : hovered ? PitTheme.Orange : PitTheme.Paper;
        Vector4 ink = !enabled ? PitTheme.DarkAsh : hovered ? PitTheme.Orange : PitTheme.Paper;
        PitPaint.Fill(painter, r.Inset(2f), PitTheme.Black);
        if (!PitPaint.Frame9(painter, BridgeContract.Art.Button, r, frame, 12f, 6f))
        {
            PitPaint.Outline(painter, r, frame, 2f);
        }

        painter.Text(TextStyle.Body, r, text, ink, Align.Center);
    }

    /// <summary>A chip (sub-tabs, quick speeds, modifiers without icons): gray frame, solid orange when active.</summary>
    public static void PaintChip(Painter painter, Rect area, string label, bool active, bool hovered)
    {
        Rect r = PitPaint.Snap(area);
        PitPaint.Fill(painter, r, active ? PitTheme.Orange : PitTheme.Black);
        if (!active)
        {
            PitPaint.Outline(painter, r, hovered ? PitTheme.Orange : PitTheme.Frame);
        }

        painter.Text(TextStyle.Body, r, label, active ? PitTheme.Black : hovered ? PitTheme.Orange : PitTheme.Paper, Align.Center);
    }

    /// <summary>A black text field. True while the text changed this frame.</summary>
    public static bool Field(ControlContext context, Rect area, ref string text, string part, string placeholder = "", int maxLength = 64)
    {
        Rect r = PitPaint.Snap(area);
        PitPaint.Fill(context.Painter, r, PitTheme.Black);
        bool changed = context.TextField(r.Inset(2f), ref text, placeholder, maxLength, part);
        PitPaint.Outline(context.Painter, r, context.Typing(part) ? PitTheme.Orange : PitTheme.Frame);
        return changed;
    }

    /// <summary>A check box with the game's check mark. True on the click.</summary>
    public static bool Check(ControlContext context, Rect box, bool on, string part)
    {
        bool clicked = context.Clicked(box, out bool hovered, part);
        PaintCheck(context.Painter, box, on, hovered);
        return clicked;
    }

    public static void PaintCheck(Painter painter, Rect box, bool on, bool hovered)
    {
        Rect r = PitPaint.Snap(box);
        PitPaint.Fill(painter, r, PitTheme.Black);
        PitPaint.Outline(painter, r, on || hovered ? PitTheme.Orange : PitTheme.Frame);
        if (on && !PitPaint.Fit(painter, BridgeContract.Art.Check, r.Inset(4f)))
        {
            painter.Text(TextStyle.Body, r, "x", PitTheme.Paper, Align.Center);
        }
    }

    /// <summary>The colour of a note's tone.</summary>
    public static Vector4 Ink(Tone tone) => tone switch
    {
        Tone.Warning => PitTheme.Amber,
        Tone.Danger => PitTheme.Error,
        Tone.Box => PitTheme.Paper,
        Tone.Ok => PitTheme.Ok,
        _ => PitTheme.Ash,
    };

    /// <summary>A row label, vertically centred in a <see cref="RowHeight"/> row.</summary>
    public static void Label(Painter painter, Rect area, string text, Vector4? colour = null) =>
        painter.Text(TextStyle.Body, area with { H = RowHeight }, text, colour ?? PitTheme.Paper);
}
