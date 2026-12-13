using CloverMod.Bridge;
using CloverMod.Menu;
using CloverMod.Menu.Art;
using CloverMod.Menu.Layout;
using CloverMod.Menu.Look;
using CloverMod.Menu.Pages;
using Laniakea;

// The CloverMod overlay. The plugin inside CloverPit connects to the same Laniakea.Bridge name ("CloverPit"),
// reads these settings and runs the buttons. Started by the plugin with the game ("--with-game"): it closes
// together with CloverPit. Started by hand: it stays open across game restarts.
bool withGame = args.Contains("--with-game");

// --preview: a developer check without the game. The menu shows on the main screen, walks through every page
// and tab once a second and writes its log to preview.log next to the exe.
bool preview = args.Contains("--preview");

int artArgument = Array.IndexOf(args, "--art");
GameArt.Start(artArgument >= 0 && artArgument + 1 < args.Length ? args[artArgument + 1] : null);
string? font = GameArt.FontPath;
bool startedWithFont = font != null;

Settings settings = new();
using LaniakeaApp<Settings> menu = LaniakeaMenu.Create(settings, new LaniakeaOptions
{
    Title = "CloverMod",
    MenuKey = Key.M,
    PanicKey = Key.End,
    Target = preview ? null : BridgeContract.TargetExe,
    StartHidden = !preview,
    CloseWhenTargetExits = withGame,
    AutoSave = true,
    ConfigsPage = false,
    ThemePage = false,
    // CloverPit's own DOS font, exported by the plugin from the game's assets; Laniakea's default until then.
    Fonts = font == null ? null : new FontFiles { Regular = font, Medium = font, SemiBold = font },
    Theme = PitTheme.For(false),
    DrawLayout = PitLayout.Draw,
});

App.Menu = menu;
LaniakeaBridge bridge = menu.OpenBridge(BridgeContract.BridgeName);
Live.Bridge = bridge;
bridge.GameConnected += () => menu.Log.Info("CloverPit connected.");
bridge.GameDisconnected += () => menu.Log.Warn("CloverPit left; the menu waits for it.");
menu.ExclusiveFullscreen += exclusive =>
{
    if (exclusive)
    {
        menu.Log.Warn("CloverPit runs in exclusive fullscreen: the overlay cannot show over it. Use borderless or windowed mode.");
    }
};

// Commands the menu answers itself: the symbol shares and locks live only in the menu until APPLY.
Commands.Local(LocalCommand.ShareEqually, () =>
{
    // Between frames like any other change, so it is saved and reaches the game.
    menu.Set(s =>
    {
        (string message, bool ok) = s.Symbols.ShareEqually();
        Live.Say(message, ok, LocalCommand.ShareEqually);
    });
});
Commands.Local(LocalCommand.UnlockChances, () =>
{
    menu.Set(s => s.Symbols.UnlockAll());
    Live.Say("Cleared all symbol chance locks.", true, LocalCommand.UnlockChances);
});

// The second menu key (Insert), as the IMGUI menu's fallback key.
KeyWatcher fallback = new(Key.Insert);
bool restartForFont = false;
GameArt.Updated += () =>
{
    if (!startedWithFont && GameArt.FontPath != null)
    {
        restartForFont = true;
    }
};

menu.Hidden += Commands.Disarm;
menu.Frame += () =>
{
    Live.Tick();
    GameArt.Tick();
    Commands.Tick();
    CloverMod.Menu.Platform.CaptureGuard.Tick(menu.Settings.Extras.HideFromCapture);
    if (fallback.Pressed())
    {
        menu.Visible = !menu.Visible;
    }

    // The game font arrived after the start: ImGui loads fonts once, so start again while nobody looks.
    if (restartForFont && !menu.Visible)
    {
        restartForFont = false;
        Restart(menu);
    }
};

menu.Loaded += () => menu.Log.Info("CloverMod loaded; press M (or Insert) in CloverPit.");
if (preview)
{
    Preview.Start(menu);
}

menu.Run();

/// <summary>Starts a fresh menu a moment after this one has closed (only one may run), then closes this one.</summary>
static void Restart(LaniakeaApp<Settings> menu)
{
    string? exe = Environment.ProcessPath;
    if (exe is null)
    {
        return;
    }

    string arguments = string.Join(" ", Environment.GetCommandLineArgs().Skip(1));
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
    {
        FileName = "cmd.exe",
        Arguments = $"/c ping -n 3 127.0.0.1 >nul & start \"\" \"{exe}\" {arguments}",
        CreateNoWindow = true,
        UseShellExecute = false,
    });
    menu.Stop();
}
