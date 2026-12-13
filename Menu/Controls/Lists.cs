using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using CloverMod.Bridge;
using CloverMod.Menu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Controls;

// ---------------------------------------------------------------------------------------------------------------
// CharmList: the IMGUI charm browser — search, owned only, refresh, the list (60 at most) and the selection.

/// <summary><c>[CharmList] public string Selected = "";</c> — the selected charm's id.</summary>
public sealed class CharmListAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<CharmListControl>(line, file);

public sealed class CharmListControl : Control<string>
{
    private const int MaxShown = 400;
    private const float RowHeight = 26f;
    private const float RowGap = 4f;
    private const float SearchHeight = Widgets.RowHeight + 5f;

    /// <summary>Rows in view at once: the list scrolls inside this box, so its buttons stay right below it.</summary>
    private const int VisibleRows = 9;

    private const float ListHeight = VisibleRows * (RowHeight + RowGap) - RowGap;
    private const float BarRoom = 12f;

    /// <summary>
    /// The list box of the last frame. PitLayout hands the mouse wheel to the list (not the page) while the mouse
    /// is over it, before Laniakea's page scrolling sees it.
    /// </summary>
    public static Rect WheelArea { get; private set; }

    /// <summary>Wheel notches taken for the list by PitLayout this frame.</summary>
    public static float PendingWheel { get; set; }

    private string search = string.Empty;
    private bool ownedOnly = true;
    private readonly List<CharmEntry> shown = [];
    private int matched;
    private float scroll;
    private float dragGrab = -1f;
    private string lastSearch = string.Empty;
    private bool lastOwnedOnly = true;

    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme)
    {
        float message = matched == 0 || matched > shown.Count ? Widgets.LineHeight + 4f : 0f;
        return SearchHeight + ListHeight + 6f + message;
    }

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        Painter painter = context.Painter;
        Filter();
        if (search != lastSearch || ownedOnly != lastOwnedOnly)
        {
            // A new filter starts at the top.
            scroll = 0f;
            lastSearch = search;
            lastOwnedOnly = ownedOnly;
        }

        // Search row: label, field, Owned only, Refresh.
        Widgets.Label(painter, new Rect(b.X, b.Y, Widgets.LabelWidth, Widgets.RowHeight), "Search");
        float refreshX = b.Right - Widgets.ButtonWidth;
        float ownedWidth = Widgets.CheckSize + 8f + Painter.Measure(TextStyle.Body, "Owned only").X;
        float ownedX = refreshX - 8f - ownedWidth;
        Rect field = new(b.X + Widgets.LabelWidth, b.Y, ownedX - 8f - (b.X + Widgets.LabelWidth), Widgets.RowHeight);
        Widgets.Field(context, field, ref search, "search", "search charms");
        Rect owned = new(ownedX, b.Y, ownedWidth, Widgets.RowHeight);
        if (context.Clicked(owned, out bool ownedHover, "owned"))
        {
            ownedOnly = !ownedOnly;
        }

        float checkY = b.Y + (Widgets.RowHeight - Widgets.CheckSize) / 2f;
        Widgets.PaintCheck(painter, new Rect(ownedX, checkY, Widgets.CheckSize, Widgets.CheckSize), ownedOnly, ownedHover);
        Widgets.Label(painter, new Rect(ownedX + Widgets.CheckSize + 8f, b.Y, ownedWidth, Widgets.RowHeight), "Owned only", ownedHover ? PitTheme.Orange : PitTheme.Paper);
        if (Widgets.Button(context, new Rect(refreshX, b.Y, Widgets.ButtonWidth, Widgets.RowHeight), "Refresh", "refresh"))
        {
            Commands.Press(BridgeContract.Command.RefreshCharms);
        }

        // The list box: its own scroll position, wheel and bar.
        Rect box = new(b.X, b.Y + SearchHeight, b.W, ListHeight);
        WheelArea = box;
        float content = shown.Count * (RowHeight + RowGap) - (shown.Count > 0 ? RowGap : 0f);
        float max = MathF.Max(0f, content - box.H);
        if (PendingWheel != 0f)
        {
            scroll -= PendingWheel * (RowHeight + RowGap) * 2f;
            PendingWheel = 0f;
        }

        Rect track = new(box.Right - 6f, box.Y, 6f, box.H);
        if (max > 0f)
        {
            float thumbHeight = MathF.Max(28f, track.H * box.H / content);
            float travel = track.H - thumbHeight;
            float mouseY = context.Mouse.Y;
            Rect grip = track with { X = track.X - 4f, W = track.W + 8f };
            if (context.Clicked(grip, out bool barHover, "bar"))
            {
                float thumbY = track.Y + travel * Math.Clamp(scroll / max, 0f, 1f);
                dragGrab = mouseY >= thumbY && mouseY <= thumbY + thumbHeight ? mouseY - thumbY : thumbHeight / 2f;
            }

            if (dragGrab >= 0f)
            {
                if (!ImGuiNET.ImGui.IsMouseDown(ImGuiNET.ImGuiMouseButton.Left))
                {
                    dragGrab = -1f;
                }
                else if (travel > 0f)
                {
                    scroll = (mouseY - dragGrab - track.Y) / travel * max;
                }
            }

            scroll = Math.Clamp(MathF.Round(scroll), 0f, max);
            float shownThumbY = track.Y + travel * (scroll / max);
            PitPaint.Fill(painter, track, PitTheme.Groove);
            PitPaint.Fill(
                painter,
                new Rect(track.X, shownThumbY, track.W, thumbHeight),
                dragGrab >= 0f || barHover ? Laniakea.Theme.Rgb(0xFFB35C) : PitTheme.Orange);
        }
        else
        {
            scroll = 0f;
            dragGrab = -1f;
        }

        float rowWidth = max > 0f ? b.W - BarRoom : b.W;
        painter.PushClip(box);
        float y = box.Y - scroll;
        for (int i = 0; i < shown.Count; i++, y += RowHeight + RowGap)
        {
            if (y + RowHeight < box.Y || y > box.Bottom)
            {
                continue;
            }

            CharmEntry charm = shown[i];
            Rect row = new(b.X, y, rowWidth, RowHeight);
            Rect clickable = row.Intersect(box);
            bool selected = charm.Id == value;
            if (clickable.H > 4f && context.Clicked(clickable, out bool hovered, "row" + charm.Id))
            {
                value = charm.Id;
            }
            else
            {
                hovered = clickable.H > 4f && clickable.Contains(context.Mouse);
            }

            PaintRow(painter, row, charm, selected, hovered);
        }

        painter.PopClip();

        float messageY = box.Bottom + 6f;
        if (matched == 0)
        {
            string text = ownedOnly ? "No owned charm matches the search." : "No charm matches the search.";
            painter.Text(TextStyle.Body, new Rect(b.X, messageY, b.W, Widgets.LineHeight), text, PitTheme.Ash);
        }
        else if (matched > shown.Count)
        {
            painter.Text(
                TextStyle.Body,
                new Rect(b.X, messageY, b.W, Widgets.LineHeight),
                $"Showing the first {shown.Count} of {matched} matches. Refine the search to narrow the list.",
                PitTheme.Amber);
        }
    }

    private void Filter()
    {
        shown.Clear();
        matched = 0;
        foreach (CharmEntry charm in Live.Charms)
        {
            if (ownedOnly && !charm.Owned)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(search) &&
                charm.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 &&
                charm.Id.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            matched++;
            if (shown.Count < MaxShown)
            {
                shown.Add(charm);
            }
        }
    }

    private static void PaintRow(Painter painter, Rect row, CharmEntry charm, bool selected, bool hovered)
    {
        PitPaint.Fill(painter, row, selected ? Laniakea.Theme.Rgb(0x2A1606) : PitTheme.Black);
        PitPaint.Outline(painter, row, selected ? PitTheme.Orange : hovered ? PitTheme.AccentLine : PitTheme.Frame);
        Widgets.Label(painter, new Rect(row.X + 10f, row.Y + 0.5f, row.W * 0.6f, row.H), charm.Name);

        // [STATE] | modifier (charges), in fixed columns as in the mockup.
        float stateX = row.X + MathF.Round(row.W * 0.657f);
        float barX = row.X + MathF.Round(row.W * 0.79f);
        bool locked = charm.State == "LOCKED";
        if (locked)
        {
            PitPaint.Fit(painter, BridgeContract.Art.Lock, new Rect(stateX - 19f, row.Y + 5f, 15f, 15f));
        }

        Widgets.Label(
            painter,
            new Rect(stateX, row.Y + 0.5f, barX - stateX, row.H),
            "[" + charm.State + "]",
            charm.Equipped || charm.Drawer ? PitTheme.Orange : locked ? PitTheme.DarkAsh : PitTheme.Paper);
        Widgets.Label(painter, new Rect(barX, row.Y + 0.5f, 10f, row.H), "|", PitTheme.Paper);
        float x = barX + 11f;
        bool none = charm.Mod == "none";
        if (!none && PitPaint.Fit(painter, BridgeContract.Art.ModifierPrefix + charm.Mod, new Rect(x, row.Y + 5f, 15f, 15f)))
        {
            x += 19f;
        }

        string charges = charm.ChargesMax > 0
            ? $" | charges {Math.Max(0, charm.ChargesMax - charm.ChargesUsed)}/{charm.ChargesMax}"
            : string.Empty;
        string name = none ? charm.ModName : charm.ModName.ToUpperInvariant();
        Widgets.Label(painter, new Rect(x, row.Y + 0.5f, row.Right - x - 6f, row.H), name + charges, none ? PitTheme.Paper : PitTheme.Ash);
    }
}

// ---------------------------------------------------------------------------------------------------------------
// ChipSelect: the IMGUI modifier SelectionGrid — eight chips with the game's modifier icons.

/// <summary><c>[ModifierChips] public string Modifier = "none";</c> — a click sets the selected charm's modifier.</summary>
public sealed class ModifierChipsAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<ModifierChipsControl>(line, file);

public sealed class ModifierChipsControl : Control<string>
{
    private const float ChipHeight = 20f;
    private const float Gap = 5f;
    private const float Icon = 14f;
    private float lastWidth = PitTheme.ContentWidth;

    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme) => Layout(lastWidth).Rows * (ChipHeight + Gap) - Gap;

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        lastWidth = b.W;
        CharmEntry? charm = Names.SelectedCharm;
        string current = charm?.Mod ?? "none";
        (List<Rect> chips, _) = Layout(b.W);
        for (int i = 0; i < BridgeContract.ModifierKeys.Length; i++)
        {
            string key = BridgeContract.ModifierKeys[i];
            Rect chip = chips[i].Offset(b.X, b.Y);
            bool clicked = context.Clicked(chip, out bool hovered, "chip" + key);
            bool active = key == current;
            PitPaint.Fill(context.Painter, chip, active ? PitTheme.Orange : PitTheme.Black);
            if (!active)
            {
                PitPaint.Outline(context.Painter, chip, hovered ? PitTheme.Orange : PitTheme.Frame);
            }

            float x = chip.X + 8f;
            if (key != "none" && PitPaint.Fit(context.Painter, BridgeContract.Art.ModifierPrefix + key, new Rect(x, chip.Y + 3f, Icon, Icon)))
            {
                x += Icon + 5f;
            }

            Widgets.Label(
                context.Painter,
                new Rect(x, chip.Y - 2.5f, chip.Right - x - 4f, Widgets.RowHeight),
                Names.Modifier(key).ToUpperInvariant(),
                active ? PitTheme.Black : hovered ? PitTheme.Orange : PitTheme.Paper);
            if (clicked && charm != null && !active)
            {
                value = key;
                Commands.Press(BridgeContract.Command.SetCharmModifier);
            }
        }
    }

    private static (List<Rect> Chips, int Rows) Layout(float width)
    {
        List<Rect> chips = [];
        float x = 0f;
        float y = 0f;
        int rows = 1;
        foreach (string key in BridgeContract.ModifierKeys)
        {
            float w = Painter.Measure(TextStyle.Body, Names.Modifier(key).ToUpperInvariant()).X + (key == "none" ? 34f : 16f + Icon + 5f);
            if (x > 0f && x + w > width)
            {
                x = 0f;
                y += ChipHeight + Gap;
                rows++;
            }

            chips.Add(new Rect(x, y, w, ChipHeight));
            x += w + Gap;
        }

        return (chips, rows);
    }
}

// ---------------------------------------------------------------------------------------------------------------
// CardList: the IMGUI memory-card list — search, the cards with PRIMARY / ON / OFF and FUSION DLC, the selection.

/// <summary><c>[CardList] public string Selected = "";</c> — the selected card's id; a click on ON/OFF toggles it.</summary>
public sealed class CardListAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<CardListControl>(line, file);

public sealed class CardListControl : Control<string>
{
    private const float RowHeight = 28f;
    private const float RowGap = 5f;
    private const float PictureWidth = 60f;
    private const float PictureHeight = 92f;
    private const float SearchHeight = Widgets.RowHeight + 5f;

    private static readonly Regex Tags = new("<[^>]+>", RegexOptions.Compiled);

    private string search = string.Empty;
    private readonly List<CardEntry> shown = [];
    private List<string> description = [];
    private string describedId = string.Empty;
    private string describedText = string.Empty;
    private string selectedId = string.Empty;

    public override bool Wide => true;

    public override float Height(Laniakea.Theme theme)
    {
        float height = SearchHeight + shown.Count * (RowHeight + RowGap);
        if (shown.Count == 0)
        {
            height += Widgets.LineHeight + 4f;
        }

        if (Selected(out _))
        {
            height += 4f + MathF.Max(PictureHeight, 20f + description.Count * Widgets.LineHeight + 20f);
        }

        return height;
    }

    private bool Selected(out CardEntry card)
    {
        card = Live.Cards.FirstOrDefault(c => c.Id == selectedId)!;
        return card != null;
    }

    public override void Draw(ControlContext context, ref string value)
    {
        Rect b = context.Bounds;
        Painter painter = context.Painter;
        selectedId = value ?? string.Empty;

        Widgets.Label(painter, new Rect(b.X, b.Y, Widgets.LabelWidth, Widgets.RowHeight), "Search");
        Widgets.Field(context, new Rect(b.X + Widgets.LabelWidth, b.Y, b.W - Widgets.LabelWidth, Widgets.RowHeight), ref search, "search", "search cards");

        shown.Clear();
        foreach (CardEntry card in Live.Cards)
        {
            if (string.IsNullOrWhiteSpace(search) ||
                card.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                card.Id.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                shown.Add(card);
            }
        }

        float y = b.Y + SearchHeight;
        foreach (CardEntry card in shown)
        {
            Rect row = new(b.X, y, b.W, RowHeight);
            if (context.Clicked(row, out bool hovered, "row" + card.Id))
            {
                value = card.Id;
                selectedId = card.Id;
                if (!card.Primary)
                {
                    Commands.Press(BridgeContract.Command.ToggleCard);
                }
            }

            PaintRow(painter, row, card, hovered);
            y += RowHeight + RowGap;
        }

        if (shown.Count == 0)
        {
            painter.Text(TextStyle.Body, new Rect(b.X, y, b.W, Widgets.LineHeight), "No memory card matches the search.", PitTheme.Ash);
            y += Widgets.LineHeight + 4f;
        }

        if (!Selected(out CardEntry selected))
        {
            return;
        }

        float textX = b.X;
        if (PitPaint.Fit(painter, BridgeContract.Art.CardPrefix + selected.Id, new Rect(b.X, y, PictureWidth, PictureHeight)))
        {
            textX = b.X + PictureWidth + 14f;
        }

        Widgets.Label(painter, new Rect(textX, y - 4f, b.Right - textX, Widgets.RowHeight), "Selected card: " + selected.Name, PitTheme.Orange);
        string text = Tags.Replace(selected.Desc, string.Empty);
        float boxWidth = b.Right - textX;
        if (selected.Id != describedId || text != describedText)
        {
            describedId = selected.Id;
            describedText = text;
            description = PitPaint.Wrap(text, boxWidth - 20f);
        }

        Rect box = new(textX, y + 18f, boxWidth, description.Count * Widgets.LineHeight + 16f);
        PitPaint.Fill(painter, box, PitTheme.Black);
        PitPaint.Outline(painter, box, PitTheme.Groove);
        PitPaint.Lines(painter, new Rect(box.X + 10f, box.Y + 8f, box.W - 20f, box.H), description, PitTheme.Paper, Widgets.LineHeight);
    }

    private static void PaintRow(Painter painter, Rect r, CardEntry card, bool hovered)
    {
        System.Numerics.Vector4 fill = card.Primary ? Laniakea.Theme.Rgb(0x2A0806) : card.On ? Laniakea.Theme.Rgb(0x2A1606) : PitTheme.Black;
        System.Numerics.Vector4 frame = card.Primary ? PitTheme.Danger : card.On ? PitTheme.Orange : hovered ? PitTheme.AccentLine : PitTheme.Frame;
        PitPaint.Fill(painter, r, fill);
        PitPaint.Outline(painter, r, frame);
        PitPaint.Fit(painter, BridgeContract.Art.CardPrefix + card.Id, new Rect(r.X + 10f, r.Y + 2f, 16f, 24f));

        float tagX = r.X + 35f;
        string tag = card.Primary ? "[PRIMARY - LOCKED]" : card.On ? "[ON]" : "[OFF]";
        System.Numerics.Vector4 tagInk = card.Primary ? PitTheme.Error : card.On ? PitTheme.Ok : PitTheme.DarkAsh;
        Widgets.Label(painter, new Rect(tagX, r.Y + 1.5f, 160f, r.H), tag, tagInk);
        float nameX = r.X + 194f;
        if (card.Primary)
        {
            PitPaint.Fit(painter, BridgeContract.Art.Lock, new Rect(nameX - 3f, r.Y + 6f, 15f, 15f));
            nameX += 25f;
        }

        Widgets.Label(painter, new Rect(nameX, r.Y + 1.5f, r.Right - nameX - 100f, r.H), card.Name, PitTheme.Paper);
        if (card.Dlc)
        {
            painter.Text(TextStyle.Body, new Rect(r.Right - 110f, r.Y + 1.5f, 100f, r.H), "| FUSION DLC", PitTheme.Dlc, Align.Right);
        }
    }
}
