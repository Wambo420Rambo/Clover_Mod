using System.Globalization;
using System.Runtime.CompilerServices;
using CloverMod.Bridge;
using CloverMod.Menu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Controls;

/// <summary>
/// The IMGUI HorizontalSlider and its speed buttons: a flat rail with the game's coin as the knob and quick
/// chips under it (<c>Chips = "1,2,5,10,20"</c>). With a <c>Caption</c> it is the compact phase-speed row:
/// "Normal game: 1x" on the left, the rail on the right. Works on int and float members.
/// </summary>
public sealed class SpeedSliderAttribute(float min, float max, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    /// <summary>The snap step (1 for whole speeds, 0.25 for the game speed).</summary>
    public float Step { get; set; } = 1f;

    /// <summary>Quick values, comma separated.</summary>
    public string? Chips { get; set; }

    /// <summary>The compact row's caption ("Normal game").</summary>
    public string? Caption { get; set; }

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(int), typeof(float));
        float[] chips = string.IsNullOrEmpty(Chips)
            ? []
            : Chips.Split(',').Select(c => float.Parse(c, CultureInfo.InvariantCulture)).ToArray();
        SliderLook look = new(min, max, Step, chips, Caption);
        return valueType == typeof(int) ? new IntSpeedSliderControl(look) : new FloatSpeedSliderControl(look);
    }
}

public sealed record SliderLook(float Min, float Max, float Step, float[] Chips, string? Caption)
{
    private const float Knob = 17f;
    private const float ChipHeight = 20f;

    public float Height => Caption != null ? 20f : Chips.Length > 0 ? 20f + 8f + ChipHeight : 20f;

    /// <summary>Draws the slider; returns the new value.</summary>
    public float Draw(ControlContext context, float value)
    {
        Rect b = context.Bounds;
        Rect rail;
        if (Caption != null)
        {
            Widgets.Label(context.Painter, new Rect(b.X, b.Y - 2.5f, b.W * 0.64f, Widgets.RowHeight), $"{Caption}: {Format(value)}x", PitTheme.Ash);
            rail = new Rect(b.X + MathF.Round(b.W * 0.647f), b.Y, b.W - MathF.Round(b.W * 0.647f) - Knob / 2f, 20f);
        }
        else
        {
            // The coin knob stays whole at both ends.
            rail = new Rect(b.X + Knob / 2f, b.Y, b.W - Knob, 20f);
        }

        if (context.Held(new Rect(rail.X - Knob / 2f, rail.Y, rail.W + Knob, rail.H), out bool hovered, "rail") && rail.W > 0f)
        {
            float t = Math.Clamp((context.Mouse.X - rail.X) / rail.W, 0f, 1f);
            value = Snap(Min + t * (Max - Min));
        }

        float share = Max > Min ? Math.Clamp((value - Min) / (Max - Min), 0f, 1f) : 0f;
        float knobX = MathF.Round(rail.X + share * rail.W);
        float y = MathF.Round(rail.Center.Y);
        PitPaint.Fill(context.Painter, new Rect(rail.X, y - 2f, rail.W, 3f), PitTheme.Groove);
        PitPaint.Fill(context.Painter, new Rect(rail.X, y - 2f, knobX - rail.X, 3f), PitTheme.Orange);
        Rect knob = new(knobX - Knob / 2f, y - Knob / 2f, Knob, Knob);
        if (!PitPaint.Fit(context.Painter, BridgeContract.Art.Coin, knob))
        {
            PitPaint.Fill(context.Painter, knob.Inset(3f), hovered ? PitTheme.Paper : PitTheme.Orange);
        }

        if (Caption == null && Chips.Length > 0)
        {
            float x = b.X;
            float chipY = b.Y + 28f;
            for (int i = 0; i < Chips.Length; i++)
            {
                string label = Format(Chips[i]) + "X";
                float width = MathF.Max(30f, Painter.Measure(TextStyle.Body, label).X + 22f);
                Rect chip = new(x, chipY, width, ChipHeight);
                bool clicked = context.Clicked(chip, out bool over, "chip" + i);
                Widgets.PaintChip(context.Painter, chip, label, Math.Abs(Chips[i] - value) < 0.001f, over);
                if (clicked)
                {
                    value = Chips[i];
                }

                x += width + 5f;
            }
        }

        return value;
    }

    public static string Format(float value) => value.ToString(value % 1f == 0f ? "0" : "0.0#", CultureInfo.InvariantCulture);

    private float Snap(float value)
    {
        float snapped = Step > 0f ? MathF.Round(value / Step) * Step : value;
        return Math.Clamp(snapped, Min, Max);
    }
}

public sealed class IntSpeedSliderControl(SliderLook look) : Control<int>
{
    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => look.Height;

    public override void Draw(ControlContext context, ref int value)
    {
        int next = (int)MathF.Round(look.Draw(context, value));
        if (next != value)
        {
            value = next;
        }
    }

    public override void Sanitize(ref int value) => value = (int)Math.Clamp(value, look.Min, look.Max);
}

public sealed class FloatSpeedSliderControl(SliderLook look) : Control<float>
{
    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => look.Height;

    public override void Draw(ControlContext context, ref float value)
    {
        float next = look.Draw(context, value);
        if (Math.Abs(next - value) > 0.0001f)
        {
            value = next;
        }
    }

    public override void Sanitize(ref float value) => value = Math.Clamp(float.IsFinite(value) ? value : 1f, look.Min, look.Max);
}
