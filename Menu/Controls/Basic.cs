using System.Runtime.CompilerServices;
using CloverMod.Menu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Controls;

/// <summary>A control that only shows something (no setting): get-only, not saved, full width.</summary>
public abstract class ViewControl : Control<string>
{
    public override bool Wide => true;
    public override bool Saved => false;
    public override bool ReadOnly => true;
}

// ---------------------------------------------------------------------------------------------------------------
// SectionHeader: the IMGUI Section(...) title — orange capitals with a rust line to the right edge.

/// <summary><c>[SectionHeader("Coins")] public string CoinsHeader => "";</c></summary>
public sealed class SectionHeaderAttribute(string title, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new SectionHeaderControl(title);
    }
}

public sealed class SectionHeaderControl(string title) : ViewControl
{
    public override float Height(Laniakea.Theme theme) => 28f;

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        string text = title.ToUpperInvariant();
        float textHeight = Painter.MeasureAt(text, PitTheme.HeadingSize).Y;
        float top = b.Bottom - 4f - textHeight;
        context.Painter.TextAt(new System.Numerics.Vector2(b.X, MathF.Round(top)), text, PitTheme.Orange, PitTheme.HeadingSize, Align.Left, false);
        float end = b.X + Painter.MeasureAt(text, PitTheme.HeadingSize).X + 12f;
        if (end < b.Right)
        {
            PitPaint.Rule(context.Painter, end, b.Right, MathF.Round(top + textHeight / 2f));
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------
// Note: the IMGUI labels in muted, warning, danger or status style, wrapped to the column.

/// <summary><c>[Note("Text", Tone.Warning)]</c>, or <c>[Note]</c> on a property whose value is the text.</summary>
public sealed class NoteAttribute(string? text = null, Tone tone = Tone.Muted, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public NoteAttribute(Tone tone, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
        : this(null, tone, line, file)
    {
    }

    /// <summary>Lines the note always has (the IMGUI box had a fixed height).</summary>
    public int MinLines { get; set; }

    /// <summary>A black box with a frame around it (the run details).</summary>
    public bool Framed { get; set; }

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new NoteControl(text, tone, MinLines, Framed);
    }
}

public sealed class NoteControl(string? fixedText, Tone tone, int minLines = 0, bool framed = false) : ViewControl
{
    private const float Pad = 8f;
    private string lastText = string.Empty;
    private List<string> lines = [];
    private float wrappedAt = -1f;

    public override float Height(Laniakea.Theme theme)
    {
        int count = Math.Max(minLines, Math.Max(1, lines.Count));
        return count * Widgets.LineHeight + (framed ? Pad * 2f : 0f);
    }

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        float width = b.W - (framed ? Pad * 2f : 0f);
        string text = fixedText ?? value ?? string.Empty;
        if (text != lastText || Math.Abs(width - wrappedAt) > 0.5f)
        {
            lastText = text;
            wrappedAt = width;
            lines = PitPaint.Wrap(text, width);
        }

        if (framed)
        {
            PitPaint.Fill(context.Painter, b, PitTheme.Black);
            PitPaint.Outline(context.Painter, b, PitTheme.Groove);
            PitPaint.Lines(context.Painter, new Rect(b.X + Pad, b.Y + Pad, width, b.H), lines, Widgets.Ink(tone), Widgets.LineHeight);
            return;
        }

        PitPaint.Lines(context.Painter, b, lines, Widgets.Ink(tone), Widgets.LineHeight);
    }
}

// ---------------------------------------------------------------------------------------------------------------
// CheckBox: GUILayout.Toggle with the game's check mark.

/// <summary><c>[CheckBox("Enable extra memory cards")] public bool Enabled;</c></summary>
public sealed class CheckBoxAttribute(string text, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(bool));
        return new CheckBoxControl(text);
    }
}

public sealed class CheckBoxControl(string text) : Control<bool>
{
    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => Widgets.RowHeight;

    public override void Draw(ControlContext context, ref bool value)
    {
        Rect b = context.Bounds;
        float size = Widgets.CheckSize;
        Rect box = new(b.X, b.Y + (Widgets.RowHeight - size) / 2f, size, size);
        Rect whole = new(b.X, b.Y, MathF.Min(b.W, size + 10f + Painter.Measure(TextStyle.Body, text).X), Widgets.RowHeight);
        if (context.Clicked(whole, out bool hovered))
        {
            value = !value;
        }

        Widgets.PaintCheck(context.Painter, box, value, hovered);
        // As wide as the text needs: a long label may run into the column gap, as in the mockups.
        float textWidth = Painter.Measure(TextStyle.Body, text).X + 4f;
        Widgets.Label(context.Painter, new Rect(b.X + size + 10f, b.Y, textWidth, Widgets.RowHeight), text, hovered ? PitTheme.Orange : PitTheme.Paper);
    }
}

// ---------------------------------------------------------------------------------------------------------------
// Buttons: one to four GUILayout.Buttons in a row; a danger button can ask for a second click.

/// <summary>
/// <c>[Buttons("Unlock all charms", Command.UnlockAllCharms, "Equip corpse pieces", Command.EquipCorpsePieces)]</c>:
/// pairs of label and command. Fill spreads them over the row; Primary is the index of the orange one.
/// </summary>
public sealed class ButtonsAttribute(
    string label1,
    string command1,
    string? label2 = null,
    string? command2 = null,
    string? label3 = null,
    string? command3 = null,
    string? label4 = null,
    string? command4 = null,
    [CallerLineNumber] int line = 0,
    [CallerFilePath] string file = "") : ControlAttribute(line, file)
{
    private readonly string[] labelsAndCommands = new[] { label1, command1, label2, command2, label3, command3, label4, command4 }
        .TakeWhile(item => item != null)
        .Select(item => item!)
        .ToArray();

    /// <summary>Spread the buttons over the whole width.</summary>
    public bool Fill { get; set; }

    /// <summary>The orange button, or -1.</summary>
    public int Primary { get; set; } = -1;

    /// <summary>Red buttons that need a second click; the label while armed.</summary>
    public string? ArmedText { get; set; }

    /// <summary>A warning on the left; the (single) button sits on the right of it.</summary>
    public string? Note { get; set; }

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        if (labelsAndCommands.Length == 0 || labelsAndCommands.Length % 2 != 0)
        {
            throw new ArgumentException("Buttons takes pairs of label and command.");
        }

        return new ButtonsControl(labelsAndCommands, Fill, Primary, ArmedText, Note);
    }
}

public sealed class ButtonsControl(string[] pairs, bool fill, int primary, string? armedText, string? note) : ViewControl
{
    private const float Gap = 5f;
    private List<string> noteLines = [];
    private float wrappedAt = -1f;

    public override float Height(Laniakea.Theme theme) =>
        MathF.Max(Widgets.RowHeight, note == null ? 0f : noteLines.Count * Widgets.LineHeight);

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        int count = pairs.Length / 2;
        float x = b.X;
        float right = b.Right;
        if (note != null)
        {
            // Danger row: the warning on the left, the button right-aligned and as wide as it needs.
            string label = Label(0);
            float width = Widgets.ButtonFor(label) + 8f;
            float noteWidth = b.W - width - 16f;
            if (Math.Abs(noteWidth - wrappedAt) > 0.5f)
            {
                wrappedAt = noteWidth;
                noteLines = PitPaint.Wrap(note, noteWidth);
            }

            PitPaint.Lines(context.Painter, b, noteLines, PitTheme.Error, Widgets.LineHeight);
            Rect area = new(right - width, b.Y + (Height(context.Theme) - Widgets.RowHeight) / 2f, width, Widgets.RowHeight);
            if (Widgets.Button(context, area, label, "b0", Kind(0)))
            {
                Commands.Press(pairs[1]);
            }

            return;
        }

        float each = (b.W - Gap * (count - 1)) / count;
        float natural = Enumerable.Range(0, count).Sum(i => Widgets.ButtonFor(Label(i))) + Gap * (count - 1);
        float shrink = natural > b.W ? (b.W - Gap * (count - 1)) / (natural - Gap * (count - 1)) : 1f;
        for (int i = 0; i < count; i++)
        {
            string label = Label(i);
            float width = fill ? each : MathF.Floor(Widgets.ButtonFor(label) * shrink);
            Rect area = new(x, b.Y, MathF.Min(width, right - x), Widgets.RowHeight);
            if (Widgets.Button(context, area, label, "b" + i, Kind(i)))
            {
                Commands.Press(pairs[i * 2 + 1]);
            }

            x += width + Gap;
        }
    }

    private string Label(int i) =>
        armedText != null && Commands.Armed(pairs[i * 2 + 1]) ? armedText : pairs[i * 2];

    private ButtonKind Kind(int i) => i == primary ? ButtonKind.Primary : armedText != null ? ButtonKind.Danger : ButtonKind.Normal;
}

// ---------------------------------------------------------------------------------------------------------------
// ActionRow: the IMGUI TextActionRow — label, field, one or two buttons.

/// <summary>
/// <c>[ActionRow("Amount", "Add", Command.AddCoins)] public string Coins = "1000";</c>
/// Without buttons it is a plain label-and-field row (patterns, symbol values).
/// </summary>
public sealed class ActionRowAttribute(
    string label,
    string? button = null,
    string? command = null,
    string? secondButton = null,
    string? secondCommand = null,
    [CallerLineNumber] int line = 0,
    [CallerFilePath] string file = "") : ControlAttribute(line, file)
{
    /// <summary>The first button needs a second click within 6 seconds; its label while armed ("CONFIRM").</summary>
    public string? ArmedText { get; set; }

    /// <summary>A game picture before the label (art key).</summary>
    public string? Icon { get; set; }

    /// <summary>The first button is the orange main action (APPLY).</summary>
    public bool Primary { get; set; }

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new ActionRowControl(label, button, command, secondButton, secondCommand, ArmedText, Icon, Primary);
    }
}

public sealed class ActionRowControl(
    string label,
    string? button,
    string? command,
    string? secondButton,
    string? secondCommand,
    string? armedText,
    string? icon,
    bool primary = false) : Control<string>
{
    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => Widgets.RowHeight;

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        float x = b.X;
        if (icon != null)
        {
            PitPaint.Fit(context.Painter, icon, new Rect(x, b.Y + 2f, 21f, 21f));
            x += 28f;
        }

        Widgets.Label(context.Painter, new Rect(x, b.Y, Widgets.LabelWidth, Widgets.RowHeight), label);
        float fieldX = b.X + (icon != null ? 111f : Widgets.LabelWidth);
        float first = button != null ? Widgets.ButtonFor(armedText != null ? armedText : button) : 0f;
        float second = secondButton != null ? Widgets.ButtonFor(secondButton) : 0f;
        float buttonsWidth = (first > 0f ? first + Widgets.Gap * 2f : 0f) + (second > 0f ? second + Widgets.Gap : 0f);
        Rect field = new(fieldX, b.Y, MathF.Max(40f, b.Right - buttonsWidth - fieldX), Widgets.RowHeight);
        string text = value ?? string.Empty;
        if (Widgets.Field(context, field, ref text, "field"))
        {
            value = text;
        }

        float bx = field.Right + Widgets.Gap * 2f;
        if (button != null && command != null)
        {
            bool armed = armedText != null && Commands.Armed(command);
            if (Widgets.Button(context, new Rect(bx, b.Y, first, Widgets.RowHeight), armed ? armedText! : button, "b0", armed ? ButtonKind.Danger : primary ? ButtonKind.Primary : ButtonKind.Normal))
            {
                Commands.Press(command);
            }

            bx += first + Widgets.Gap;
        }

        if (secondButton != null && secondCommand != null &&
            Widgets.Button(context, new Rect(bx, b.Y, second, Widgets.RowHeight), secondButton, "b1"))
        {
            Commands.Press(secondCommand);
        }
    }
}
