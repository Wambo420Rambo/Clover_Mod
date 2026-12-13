using System.Numerics;
using CloverMod.Bridge;
using CloverMod.Menu.Art;
using CloverMod.Menu.Controls;
using CloverMod.Menu.Look;
using ImGuiNET;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Layout;

/// <summary>
/// The whole CloverMod window (LaniakeaOptions.DrawLayout), placed as in the mockups (960 x 720, the mockups are
/// drawn at 2x): the header with the game logo, "MOD", the version lines and the key caps; the nine tabs with
/// the game's icons and the terminal arrow; the status box on top of the content; Extras' sub-tabs as chips;
/// then the page. The CRT border lies over the whole window, the scanlines over everything.
/// </summary>
public static class PitLayout
{
    private const float TabTop = 103f;
    private const float TabStep = 39f;
    private const float StatusTop = 98f;
    private const float StatusHeight = 46f;
    private const float ChipsTop = 152f;
    private const float ChipsHeight = 24f;
    private const float Bottom = 24f;

    /// <summary>Laniakea's page footer under the left column ("Saved settings.json / Reset"): covered.</summary>
    private const float FooterHeight = 39f;

    private const string LaniakeaUrl = "https://github.com/Wambo420Rambo/Laniakea_Framework";
    private const string AuthorUrl = "https://github.com/Wambo420Rambo";

    private static bool footerResetOff;
    private static float dragGrab = -1f;

    /// <summary>Preview only: scroll the current page here once (pixels), as a drag would.</summary>
    public static float PreviewScroll { get; set; } = -1f;

    private static readonly HashSet<string> TwoColumnPages = new(StringComparer.Ordinal) { "Symbols", "Extras" };

    private static float arrowY = -1f;

    public static void Draw(MenuShell shell)
    {
        Rect w = shell.Window;
        Painter painter = shell.Painter;

        PitPaint.Fill(painter, w, PitTheme.PitBlack);

        DrawHeader(shell, painter, w);
        PitPaint.Rule(painter, w.X + 30f, w.X + 930f, w.Y + 82f);

        DrawTabs(shell, painter, w);
        PitPaint.Fill(painter, new Rect(w.X + PitTheme.NavLine - 1f, w.Y + 89f, 2f, w.H - 89f - Bottom), PitTheme.Rust);

        float left = w.X + PitTheme.ContentLeft;
        DrawStatus(shell, painter, new Rect(left, w.Y + StatusTop, PitTheme.ContentWidth, StatusHeight));

        float pageTop = w.Y + ChipsTop;
        if (shell.Page.Tabs.Count > 0)
        {
            DrawChips(shell, painter, new Rect(left, pageTop, PitTheme.ContentWidth, ChipsHeight));
            pageTop += ChipsHeight + 12f;
        }
        else
        {
            pageTop += 4f;
        }

        // The page gets the scroll bar's room on the right, outside the content column. Laniakea puts its
        // "Saved settings.json / Reset" footer under the left column; the mockups have none, so that strip is
        // painted over (its Reset is switched off) and holds the "Powered by Laniakea" link instead.
        if (!footerResetOff)
        {
            footerResetOff = true;
            PageScroll.DisableFooterReset(App.Menu);
        }

        Rect page = new(left, pageTop, PitTheme.ContentWidth + 12f, w.Bottom - Bottom - pageTop);
        if (EnsureTheme(shell))
        {
            // Over the charm list the wheel scrolls the list, not the page.
            ImGuiIOPtr io = ImGui.GetIO();
            if (io.MouseWheel != 0f && shell.Page.Name == "Charms" && CharmListControl.WheelArea.Contains(io.MousePos))
            {
                CharmListControl.PendingWheel += io.MouseWheel;
                io.MouseWheel = 0f;
            }

            painter.PushClip(page);
            shell.DrawPage(page);
            painter.PopClip();
            Rect footer = new(left, page.Bottom - FooterHeight, shell.Theme.LeftColumnWidth, FooterHeight);
            PitPaint.Fill(painter, footer, PitTheme.PitBlack);
            DrawScrollBar(shell, painter, page);
        }

        PitPaint.Stretch(painter, BridgeContract.Art.CrtBorder, w, Vector4.One);
        PitPaint.Tile(painter, BridgeContract.Art.Scanlines, w, new Vector4(1f, 1f, 1f, 0.10f));
    }

    /// <summary>
    /// A game-style scroll bar at the page's right edge (dark track, orange thumb): drag the thumb, or click the
    /// track to jump there. The wheel keeps working through Laniakea.
    /// </summary>
    private static void DrawScrollBar(MenuShell shell, Painter painter, Rect page)
    {
        if (!PageScroll.TryGet(shell, page, out object area, out float offset, out float max) || max < 1f)
        {
            dragGrab = -1f;
            return;
        }

        if (PreviewScroll >= 0f)
        {
            PageScroll.Set(area, Math.Min(PreviewScroll, max));
            PreviewScroll = -1f;
        }

        Rect track = new(page.Right - 8f, page.Y, 6f, page.H - 22f);
        float thumbHeight = MathF.Max(28f, track.H * track.H / (track.H + max));
        float travel = track.H - thumbHeight;
        float thumbY = track.Y + travel * Math.Clamp(offset / max, 0f, 1f);
        Rect thumb = new(track.X, thumbY, track.W, thumbHeight);

        bool pressed = shell.Clicked(track with { X = track.X - 4f, W = track.W + 8f }, "scrollbar", out bool hovered);
        float mouseY = ImGui.GetIO().MousePos.Y;
        if (pressed)
        {
            // On the thumb: hold it where it was grabbed. On the track: centre the thumb under the mouse.
            dragGrab = mouseY >= thumb.Y && mouseY <= thumb.Bottom ? mouseY - thumb.Y : thumbHeight / 2f;
        }

        if (dragGrab >= 0f)
        {
            if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                dragGrab = -1f;
            }
            else if (travel > 0f)
            {
                float wanted = (mouseY - dragGrab - track.Y) / travel * max;
                PageScroll.Set(area, Math.Clamp(wanted, 0f, max));
            }
        }

        PitPaint.Fill(painter, track, PitTheme.Groove);
        PitPaint.Fill(painter, thumb, dragGrab >= 0f || hovered ? Laniakea.Theme.Rgb(0xFFB35C) : PitTheme.Orange);
    }

    /// <summary>"Powered by Laniakea Framework | Made by Wambo420Rambo" in the header; both parts open their GitHub page.</summary>
    private static void DrawPoweredBy(MenuShell shell, Painter painter, Rect area)
    {
        float x = HeaderLink(shell, painter, area.X, area, "Powered by Laniakea Framework", "laniakea", LaniakeaUrl);
        const string separator = "|";
        float sepWidth = Painter.Measure(TextStyle.Body, separator).X;
        painter.Text(TextStyle.Body, new Rect(x + 4f, area.Y, sepWidth + 2f, area.H), separator, PitTheme.Ash);
        HeaderLink(shell, painter, x + sepWidth + 12f, area, "Made by Wambo420Rambo", "author", AuthorUrl);
    }

    /// <summary>One underlined-on-hover link in the header; returns where the next element can start.</summary>
    private static float HeaderLink(MenuShell shell, Painter painter, float x, Rect area, string label, string id, string url)
    {
        float width = Painter.Measure(TextStyle.Body, label).X + 4f;
        Rect link = new(x, area.Y, width, area.H);
        bool clicked = shell.Clicked(link, id, out bool hovered);
        painter.Text(TextStyle.Body, link, label, hovered ? PitTheme.Orange : PitTheme.Ash);
        if (hovered)
        {
            PitPaint.Fill(painter, new Rect(link.X, link.Bottom - 1f, width - 4f, 1f), PitTheme.Orange);
        }

        if (clicked)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception exception)
            {
                Live.Say("Could not open the browser: " + exception.Message, false);
            }
        }

        return link.Right;
    }

    /// <summary>Symbols and Extras have two columns; the theme changes between frames, so skip one frame.</summary>
    private static bool EnsureTheme(MenuShell shell)
    {
        Laniakea.Theme wanted = PitTheme.For(TwoColumnPages.Contains(shell.Page.Name));
        if (Math.Abs(shell.Theme.LeftColumnWidth - wanted.LeftColumnWidth) < 0.5f)
        {
            return true;
        }

        if (App.Menu != null && !ReferenceEquals(App.Menu.Theme, wanted))
        {
            App.Menu.Theme = wanted;
        }

        return false;
    }

    private static void DrawHeader(MenuShell shell, Painter painter, Rect w)
    {
        if (!PitPaint.Fit(painter, BridgeContract.Art.Logo, new Rect(w.X + 31f, w.Y + 24f, 60f, 52f)))
        {
            painter.TextAt(new Vector2(w.X + 31f, w.Y + 34f), "CLOVER PIT", PitTheme.Orange, 20f, Align.Left, false);
        }

        // Logo, "Clover Mod" in the game font, and the Laniakea credit as a link.
        const string title = "Clover Mod";
        painter.TextAt(new Vector2(w.X + 106f, w.Y + 34f), title, PitTheme.Orange, 32f, Align.Left, false);
        float linkX = w.X + 106f + Painter.MeasureAt(title, 32f).X + 18f;
        DrawPoweredBy(shell, painter, new Rect(linkX, w.Y + 44f, 480f, 16f));

        float right = w.X + 929f;
        right = KeyCap(shell, painter, right, w.Y + 18f, BridgeContract.Art.KeyEnd, "END", "panic");
        right = KeyCap(shell, painter, right, w.Y + 18f, BridgeContract.Art.KeyInsert, "INSERT", "fallback");
        KeyCap(shell, painter, right, w.Y + 18f, BridgeContract.Art.KeyM, "M", "menu");
    }

    /// <summary>A key cap from the game's keyboard prompts and its meaning, ending at <paramref name="right"/>.</summary>
    private static float KeyCap(MenuShell shell, Painter painter, float right, float y, string art, string key, string meaning)
    {
        float meaningWidth = Painter.Measure(TextStyle.Body, meaning).X;
        float x = right - meaningWidth;
        Text(painter, x, y + 2f, meaning, PitTheme.Ash);
        Rect cap;
        if (GameArt.TryNativeSize(art, out int width, out int height) && height > 0)
        {
            float capWidth = MathF.Round(width * 20f / height);
            cap = new Rect(x - 6f - capWidth, y, capWidth, 20f);
            PitPaint.Sprite(painter, art, cap);
        }
        else
        {
            float capWidth = Painter.Measure(TextStyle.Body, key).X + 10f;
            cap = new Rect(x - 6f - capWidth, y, capWidth, 20f);
            PitPaint.Outline(painter, cap, PitTheme.Paper, 1f);
            painter.Text(TextStyle.Body, cap, key, PitTheme.Paper, Align.Center);
        }

        if (key == "M" && shell.Clicked(cap, "keyM", out _))
        {
            shell.Hide();
        }

        return cap.X - 12f;
    }

    private static void DrawTabs(MenuShell shell, Painter painter, Rect w)
    {
        IReadOnlyList<MenuPage> pages = shell.Pages;
        float targetY = -1f;
        for (int i = 0; i < pages.Count && i < BridgeContract.Art.Tabs.Length; i++)
        {
            MenuPage page = pages[i];
            float y = w.Y + TabTop + i * TabStep;
            Rect row = new(w.X + 48f, y, PitTheme.NavLine - 56f, 26f);
            bool active = page == shell.Page;
            bool clicked = shell.Clicked(row, "tab" + i, out bool hovered);
            if (active)
            {
                targetY = y;
            }

            PitPaint.Fit(
                painter,
                BridgeContract.Art.TabPrefix + BridgeContract.Art.Tabs[i],
                new Rect(w.X + 52f, y + 1f, 24f, 24f),
                active || hovered ? 1f : 0.45f);
            Text(
                painter,
                w.X + 83f,
                y + 5f,
                page.Name,
                active ? PitTheme.Orange : hovered ? PitTheme.Paper : PitTheme.Dim);
            if (clicked && !active)
            {
                Commands.Disarm();
                shell.Open(page);
            }
        }

        if (targetY < 0f)
        {
            return;
        }

        arrowY = arrowY < 0f ? targetY : arrowY + (targetY - arrowY) * 0.35f;
        if (Math.Abs(arrowY - targetY) < 0.5f)
        {
            arrowY = targetY;
        }

        Rect arrow = new(w.X + 33f, MathF.Round(arrowY) + 4f, 10f, 18f);
        if (!PitPaint.Fit(painter, BridgeContract.Art.Arrow, arrow))
        {
            painter.Chevron(arrow.Center, 7f, Direction.Right, PitTheme.Paper);
        }
    }

    private static void DrawChips(MenuShell shell, Painter painter, Rect area)
    {
        float x = area.X;
        IReadOnlyList<string> tabs = shell.Page.Tabs;
        for (int i = 0; i < tabs.Count; i++)
        {
            string label = tabs[i].ToUpperInvariant();
            float width = Painter.Measure(TextStyle.Body, label).X + 26f;
            Rect chip = new(x, area.Y, width, area.H);
            bool active = tabs[i] == shell.Tab;
            bool clicked = shell.Clicked(chip, "chip" + i, out bool hovered);
            Widgets.PaintChip(painter, chip, label, active, hovered);
            if (clicked && !active)
            {
                Commands.Disarm();
                shell.Open(shell.Page, tabs[i]);
            }

            x += width + 5f;
        }
    }

    private static void DrawStatus(MenuShell shell, Painter painter, Rect area)
    {
        PitPaint.Fill(painter, area, PitTheme.Black);
        PitPaint.Outline(painter, area, PitTheme.Groove);
        const float undoWidth = 120f;
        bool canUndo = Live.Connected && Live.CanUndo;
        float textRight = canUndo ? area.Right - undoWidth - 16f : area.Right - 10f;
        float x = area.X + 10f;
        float y = area.Y + 5f;

        if (!Live.Connected)
        {
            Text(painter, x, y + 2f, "CloverPit is not connected. Start the game with CloverMod.", PitTheme.Ash);
        }
        else if (!Live.InRun)
        {
            string status = Live.Status;
            Text(painter, x, y + 2f, status.Length > 0 ? status : "No active run.", PitTheme.Ash);
        }
        else
        {
            x = Stat(painter, x, y, BridgeContract.Art.Coin, "Coins:", Live.Coins, PitTheme.Ok);
            x = Stat(painter, x, y, BridgeContract.Art.Ticket, "Tickets:", Live.Tickets, PitTheme.Paper);
            Stat(painter, x, y, null, "Spins:", Live.Spins, PitTheme.Paper);
        }

        StatusMessage message = Live.Message;
        Text(painter, area.X + 10f, area.Y + 24f, Fit(message.Text, textRight - area.X - 10f), message.Ok ? PitTheme.Ok : PitTheme.Error);

        if (!canUndo)
        {
            return;
        }

        Rect undo = new(area.Right - undoWidth - 6f, area.Y + 6f, undoWidth, area.H - 12f);
        bool clicked = shell.Clicked(undo, "undo", out bool hovered);
        Widgets.PaintButton(painter, undo with { H = 18f }, "UNDO", ButtonKind.Normal, hovered, false);
        string what = Live.UndoDescription;
        if (what.Length > 0)
        {
            painter.Text(TextStyle.Body, new Rect(undo.X, undo.Y + 18f, undo.W, 16f), Fit(what, undo.W), PitTheme.Ash, Align.Center);
        }

        if (clicked)
        {
            Commands.Press(BridgeContract.Command.Undo);
        }
    }

    private static float Stat(Painter painter, float x, float y, string? icon, string label, string value, Vector4 valueInk)
    {
        if (icon != null && PitPaint.Fit(painter, icon, new Rect(x, y + 1f, 14f, 14f)))
        {
            x += 20f;
        }

        Text(painter, x, y + 2f, label, PitTheme.Paper);
        x += Painter.Measure(TextStyle.Body, label).X + 8f;
        string shown = value.Length > 0 ? value : "-";
        Text(painter, x, y + 2f, shown, valueInk);
        return x + Painter.Measure(TextStyle.Body, shown).X + 24f;
    }

    /// <summary>One line of body text with its top at <paramref name="y"/>.</summary>
    private static void Text(Painter painter, float x, float y, string text, Vector4 colour) =>
        painter.Text(TextStyle.Body, new Rect(x, y, Painter.Measure(TextStyle.Body, text).X + 4f, 16f), text, colour);

    private static string Fit(string text, float width)
    {
        if (Painter.Measure(TextStyle.Body, text).X <= width)
        {
            return text;
        }

        while (text.Length > 1 && Painter.Measure(TextStyle.Body, text + "...").X > width)
        {
            text = text[..^1];
        }

        return text + "...";
    }
}
