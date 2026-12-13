using System.Numerics;
using System.Reflection;
using CloverMod.Menu.Art;
using ImGuiNET;
using Laniakea.Rendering;

namespace CloverMod.Menu.Look;

/// <summary>
/// Drawing helpers for the CloverPit look. Pictures only come from <see cref="GameArt"/>; what is not a game
/// picture is a flat colour or a 2 px line. Every helper returns false when its picture is missing, so the caller
/// can fall back to text.
/// </summary>
public static class PitPaint
{
    private static readonly FieldInfo? ListField = typeof(Painter).GetField("_list", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>A flat colour.</summary>
    public static void Fill(Painter painter, Rect area, Vector4 colour) => painter.Fill(Snap(area), colour);

    /// <summary>A 2 px outline, inside <paramref name="area"/>.</summary>
    public static void Outline(Painter painter, Rect area, Vector4 colour, float thickness = 2f)
    {
        Rect r = Snap(area);
        painter.Fill(new Rect(r.X, r.Y, r.W, thickness), colour);
        painter.Fill(new Rect(r.X, r.Bottom - thickness, r.W, thickness), colour);
        painter.Fill(new Rect(r.X, r.Y, thickness, r.H), colour);
        painter.Fill(new Rect(r.Right - thickness, r.Y, thickness, r.H), colour);
    }

    /// <summary>A rust rule from <paramref name="x1"/> to <paramref name="x2"/>.</summary>
    public static void Rule(Painter painter, float x1, float x2, float y, Vector4? colour = null) =>
        painter.Fill(Snap(new Rect(x1, y, x2 - x1, 2f)), colour ?? PitTheme.Rust);

    /// <summary>A game picture filling <paramref name="area"/> pixel for pixel (resampled once, nearest neighbour).</summary>
    public static bool Sprite(Painter painter, string key, Rect area, float opacity = 1f)
    {
        Rect r = Snap(area);
        if (!GameArt.TrySized(key, (int)r.W, (int)r.H, out nint texture, out Vector2 size))
        {
            return false;
        }

        painter.Image(r, texture, size, 0f, opacity);
        return true;
    }

    /// <summary>A game picture as large as fits in <paramref name="box"/>, keeping its shape, centred.</summary>
    public static bool Fit(Painter painter, string key, Rect box, float opacity = 1f)
    {
        if (!GameArt.TryNativeSize(key, out int w, out int h))
        {
            return false;
        }

        float scale = MathF.Min(box.W / w, box.H / h);
        if (scale >= 1f)
        {
            scale = MathF.Floor(scale); // whole multiples stay crisp
        }

        float width = MathF.Max(1f, MathF.Round(w * scale));
        float height = MathF.Max(1f, MathF.Round(h * scale));
        return Sprite(painter, key, new Rect(box.X + (box.W - width) / 2f, box.Y + (box.H - height) / 2f, width, height), opacity);
    }

    /// <summary>A game picture stretched over <paramref name="area"/>, tinted.</summary>
    public static bool Stretch(Painter painter, string key, Rect area, Vector4 tint)
    {
        if (!GameArt.TryNative(key, out nint texture, out _) || !TryList(painter, out ImDrawListPtr list))
        {
            return false;
        }

        list.AddImage(texture, area.Min, area.Max, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(tint));
        return true;
    }

    /// <summary>A game picture repeated at its own size over <paramref name="area"/>.</summary>
    public static bool Tile(Painter painter, string key, Rect area, Vector4 tint)
    {
        if (!GameArt.TryNative(key, out nint texture, out Vector2 size) || size.X <= 0f || size.Y <= 0f ||
            !TryList(painter, out ImDrawListPtr list))
        {
            return false;
        }

        Rect r = Snap(area);
        list.AddImage(texture, r.Min, r.Max, Vector2.Zero, new Vector2(r.W / size.X, r.H / size.Y), ImGui.ColorConvertFloat4ToU32(tint));
        return true;
    }

    /// <summary>
    /// A game picture as a 9-slice frame: the corners at their own size, the edges and middle stretched.
    /// The slice is a third of the picture's shorter side.
    /// </summary>
    public static bool Frame9(Painter painter, string key, Rect area, Vector4 tint, float slice = 0f, float corner = 0f)
    {
        if (!GameArt.TryNative(key, out nint texture, out Vector2 size) || size.X < 3f || size.Y < 3f ||
            !TryList(painter, out ImDrawListPtr list))
        {
            return false;
        }

        Rect r = Snap(area);
        if (slice <= 0f)
        {
            slice = MathF.Floor(MathF.Min(size.X, size.Y) / 3f);
        }

        corner = MathF.Min(corner > 0f ? corner : slice, MathF.Floor(MathF.Min(r.W, r.H) / 2f));
        float u = slice / size.X;
        float v = slice / size.Y;
        float[] xs = [r.X, r.X + corner, r.Right - corner, r.Right];
        float[] ys = [r.Y, r.Y + corner, r.Bottom - corner, r.Bottom];
        float[] us = [0f, u, 1f - u, 1f];
        float[] vs = [0f, v, 1f - v, 1f];
        uint colour = ImGui.ColorConvertFloat4ToU32(tint);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                if (xs[column + 1] <= xs[column] || ys[row + 1] <= ys[row])
                {
                    continue;
                }

                list.AddImage(
                    texture,
                    new Vector2(xs[column], ys[row]),
                    new Vector2(xs[column + 1], ys[row + 1]),
                    new Vector2(us[column], vs[row]),
                    new Vector2(us[column + 1], vs[row + 1]),
                    colour);
            }
        }

        return true;
    }

    /// <summary>Breaks <paramref name="text"/> into lines no wider than <paramref name="width"/>.</summary>
    public static List<string> Wrap(string text, float width, TextStyle style = TextStyle.Body)
    {
        List<string> lines = [];
        foreach (string paragraph in (text ?? string.Empty).Replace("\r", string.Empty).Split('\n'))
        {
            string line = string.Empty;
            foreach (string word in paragraph.Split(' '))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Painter.Measure(style, candidate).X > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    /// <summary>Lines of text from the top of <paramref name="area"/>.</summary>
    public static void Lines(Painter painter, Rect area, IEnumerable<string> lines, Vector4 colour, float lineHeight = 20f)
    {
        float y = area.Y;
        foreach (string line in lines)
        {
            painter.Text(TextStyle.Body, new Rect(area.X, y, area.W, lineHeight), line, colour);
            y += lineHeight;
        }
    }

    /// <summary>Whole pixels, so 1:1 pictures and 2 px lines stay sharp.</summary>
    public static Rect Snap(Rect r) => new(MathF.Round(r.X), MathF.Round(r.Y), MathF.Round(r.W), MathF.Round(r.H));

    private static bool TryList(Painter painter, out ImDrawListPtr list)
    {
        list = default;
        if (ListField == null)
        {
            return false;
        }

        object? boxed = ListField.GetValue(painter);
        if (boxed is not ImDrawListPtr ptr)
        {
            return false;
        }

        list = ptr;
        return true;
    }
}
