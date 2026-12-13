using System.Numerics;
using Laniakea;

namespace CloverMod.Menu.Look;

/// <summary>
/// CloverPit's screen as a Laniakea theme: logo orange on pit black, paper ink, the game's 8x16 DOS font.
/// Cards are invisible (the page is one black screen); every heading, field and button is drawn by the
/// CloverMod controls. <see cref="For"/> gives the one-column or the two-column version of a page.
/// </summary>
public static class PitTheme
{
    public static readonly Vector4 PitBlack = Laniakea.Theme.Rgb(0x0B0B0B);
    public static readonly Vector4 Black = Laniakea.Theme.Rgb(0x000000);
    public static readonly Vector4 Orange = Laniakea.Theme.Rgb(0xFF8A1E);
    public static readonly Vector4 Rust = Laniakea.Theme.Rgb(0x7A3F08);
    public static readonly Vector4 Danger = Laniakea.Theme.Rgb(0xD02A1E);
    public static readonly Vector4 Ok = Laniakea.Theme.Rgb(0xC8E01E);
    public static readonly Vector4 Paper = Laniakea.Theme.Rgb(0xF2E6D0);
    public static readonly Vector4 Ash = Laniakea.Theme.Rgb(0xA89A86);
    public static readonly Vector4 DarkAsh = Laniakea.Theme.Rgb(0x5E554A);

    public static readonly Vector4 Line2 = Laniakea.Theme.Rgb(0x3A332B);
    public static readonly Vector4 AccentLine = Laniakea.Theme.Rgb(0xFF8A1E, 0.6f);
    public static readonly Vector4 Surface3Ink = Laniakea.Theme.Rgb(0x2A2622);

    /// <summary>Amber for warnings, as the IMGUI menu's warning style.</summary>
    public static readonly Vector4 Amber = Laniakea.Theme.Rgb(0xFF8A1E);

    /// <summary>The Fusion DLC tag.</summary>
    public static readonly Vector4 Dlc = Laniakea.Theme.Rgb(0x2E9BFF);

    // The mockups are 960 x 720 at 2x: every position below is in the menu's own pixels (Laniakea scales the
    // whole window to the screen).
    public const float WindowWidth = 960f;
    public const float WindowHeight = 720f;
    public const float NavLine = 184f;
    public const float ContentLeft = 201f;
    public const float ContentRight = 915f;
    public const float ContentWidth = ContentRight - ContentLeft;
    public const float ColumnGap = 16f;
    public const float BodySize = 13f;
    public const float HeadingSize = 16f;

    /// <summary>Borders of fields, chips and list rows.</summary>
    public static readonly Vector4 Frame = Laniakea.Theme.Rgb(0x3A332B);

    /// <summary>The status box border and the slider track.</summary>
    public static readonly Vector4 Groove = Laniakea.Theme.Rgb(0x2A2622);

    /// <summary>Inactive tab labels.</summary>
    public static readonly Vector4 Dim = Laniakea.Theme.Rgb(0x8A7F70);

    /// <summary>Error messages in the status box.</summary>
    public static readonly Vector4 Error = Laniakea.Theme.Rgb(0xFF6A5A);

    private static Laniakea.Theme? single;
    private static Laniakea.Theme? split;
    private static Laniakea.Theme Single => single ??= Base with { LeftColumnWidth = ContentWidth };
    private static Laniakea.Theme Split => split ??= Base with { LeftColumnWidth = MathF.Floor((ContentWidth - ColumnGap) / 2f) };

    /// <summary>The theme for a page with one or two columns. Fixed widths: the window never grows with it.</summary>
    public static Laniakea.Theme For(bool twoColumns) => twoColumns ? Split : Single;

    /// <summary>The theme with nothing page-specific (window size, colours, fonts).</summary>
    public static Laniakea.Theme Base { get; } = new Laniakea.Theme
    {
        Base = PitBlack,
        Sidebar = PitBlack,
        SidebarTop = PitBlack,
        SidebarBottom = PitBlack,
        Surface = PitBlack,
        Surface2 = Black,
        Surface3 = Black,
        Popup = Black,
        Scrim = Laniakea.Theme.Rgb(0x000000, 0.6f),
        Ink = Paper,
        Ink2 = Ash,
        Ink3 = DarkAsh,
        Accent = Orange,
        Accent2 = Rust,
        AccentTint = Laniakea.Theme.Rgb(0xFF8A1E, 0.14f),
        AccentTintStrong = Laniakea.Theme.Rgb(0xFF8A1E, 0.28f),
        AccentLine = Laniakea.Theme.Rgb(0xFF8A1E, 0.6f),
        AccentGlow = Laniakea.Theme.Rgb(0xFF8A1E, 0.1f),
        Accent2Line = Laniakea.Theme.Rgb(0x7A3F08, 0.6f),
        Mint = Ok,
        Danger = Danger,
        Line = Laniakea.Theme.Rgb(0x5E554A, 0.0f),
        Line2 = Laniakea.Theme.Rgb(0x5E554A, 0.6f),
        Hover = Laniakea.Theme.Rgb(0x000000, 0f),
        HoverStrong = Laniakea.Theme.Rgb(0xFF8A1E, 0.12f),
        CardHighlight = Laniakea.Theme.Rgb(0x000000, 0f),
        Rail = Laniakea.Theme.Rgb(0x7A3F08, 0.5f),
        RailHover = Laniakea.Theme.Rgb(0xFF8A1E, 0.6f),
        FrameHighlight = Laniakea.Theme.Rgb(0x000000, 0f),
        WindowRadius = 0f,
        CardRadius = 0f,
        FrameRadius = 0f,
        BadgeRadius = 0f,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        // Only Laniakea's minimum-size rule reads this with a DrawLayout: sidebar + column + gap + 80 must fit the
        // window, or the window grows every frame.
        SidebarWidth = 150f,
        WorkspacePaddingX = 0f,
        WorkspacePaddingTop = 0f,
        WorkspacePaddingBottom = 0f,
        ColumnGap = ColumnGap,
        SectionGap = 10f,
        CardPaddingX = 0f,
        CardPaddingBottom = 0f,
        CardHeaderHeight = 0f,
        RowHeight = 25f,
        RowGap = 5f,
        ControlWidth = 220f,
        ButtonHeight = 24f,
        TitleFontSize = 32f,
        BodyFontSize = BodySize,
        CaptionFontSize = BodySize,
        ScrollBarWidth = 0f, // PitLayout draws its own, draggable bar.
        ScrollStep = 48f,
        AnimationSpeed = 14f,
    };
}
