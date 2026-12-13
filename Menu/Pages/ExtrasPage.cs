using CloverMod.Menu.Controls;
using Laniakea;
using Cmd = CloverMod.Bridge.BridgeContract.Command;

namespace CloverMod.Menu.Pages;

/// <summary>
/// The Extras tab, 1:1 from CloverMenu.DrawExtras and DrawQualityOfLife, split into two sub-tabs as in the
/// mockups: "General" (presets, quick actions, slot machine | rounds and spins, hotkeys, achievements) and
/// "Speed &amp; QoL" (the speeds and pause | quality of life and phase speeds).
/// </summary>
public sealed class ExtrasPage
{
    // ----------------------------------------------------------------------------------------- General, left

    [Tab("General")]
    [Section("")]
    [SectionHeader("Presets")] public string PresetsHeader => "";

    [Buttons("Normal", Cmd.PresetNormal, "Lucky", Cmd.PresetLucky, Primary = 1)] public string PresetButtons => "";

    [Buttons("Load custom preset", Cmd.PresetLoadCustom, Fill = true)] public string LoadPreset => "";

    [Buttons("Save current settings as custom preset", Cmd.PresetSaveCustom, Fill = true)] public string SavePreset => "";

    [Note(
        "Normal: 1x speed, normal animations, Auto off.\n" +
        "Lucky: Seven 40%, all other symbols 10%, activation luck 10.\n" +
        "Custom: restores your saved speed, slot settings, symbol chances, and locks.",
        Tone.Box)]
    public string PresetNote => "";

    [Note("Undo only reverses the latest reversible number change. Unlocks, achievements, charm discard, and other irreversible actions are not stored.")]
    public string UndoNote => "";

    [SectionHeader("Quick actions")] public string QuickHeader => "";

    [Buttons("Phone transform", Cmd.PhoneTransform, "Ring phone", Cmd.RingPhone)] public string PhoneButtons => "";

    [Buttons("Equip corpse pieces", Cmd.EquipCorpsePieces)] public string CorpseButton => "";

    [SectionHeader("Slot machine")] public string SlotHeader => "";

    [CheckBox("Auto mode (start the next spin automatically)")] public bool AutoMode;

    [Note("Auto starts the next spin when the machine is idle. It is off by default and keeps the game's normal animations.")]
    public string AutoNote => "";

    // ---------------------------------------------------------------------------------------- General, right

    [Section("", Column = 1)]
    [SectionHeader("Rounds and spins")] public string RoundsHeader => "";

    [Note("Adds rounds to the current deadline or spins to the current round.")] public string RoundsNote => "";

    [ActionRow("Extra rounds", "Add", Cmd.AddRounds)] public string Rounds = "2";

    [ActionRow("Extra spins", "Add", Cmd.AddSpins)] public string Spins = "2";

    [SectionHeader("Hotkeys")] public string HotkeysHeader => "";

    [KeyRow("Menu")] public string MenuKey = "M";

    [KeyRow("Fallback menu")] public string FallbackKey = "Insert";

    [Note("Press a key now. Escape cancels.", Tone.Warning, ShowIf = "Rebinding")] public string RebindNote => "";

    [SectionHeader("Streaming")] public string StreamingHeader => "";

    /// <summary>Only the overlay window; it never reaches the game or the plugin.</summary>
    [CheckBox("Hide from screen capture (OBS)")] public bool HideFromCapture = true;

    [Note("Display and window capture, screenshots and screen sharing skip this menu. Needs Windows 10 2004 or newer; older Windows shows it black.")]
    public string HideFromCaptureNote => "";

    [SectionHeader("Achievements")] public string AchievementsHeader => "";

    [Note("Requests every Steam achievement for CloverPit. This cannot be undone.")] public string AchievementsNote => "";

    [Buttons("Unlock all Steam achievements", Cmd.UnlockAchievements, Fill = true, ArmedText = "CLICK AGAIN TO UNLOCK EVERY ACHIEVEMENT")]
    public string AchievementsButton => "";

    // ------------------------------------------------------------------------------------ Speed & QoL, left

    [Tab("Speed & QoL")]
    [Section("")]
    [SectionHeader("Payout / transition animation speed")] public string TransitionHeader => "";

    [Note] public string TransitionNote => $"Current target: {TransitionSpeed}x. This controls win and charm animation speed, not overall game speed.";

    [SpeedSlider(1f, 20f, Chips = "1,2,5,10,20")] public int TransitionSpeed = 1;

    [SectionHeader("Global game speed")] public string GameSpeedHeader => "";

    [Note] public string GameSpeedNote => $"Target after closing menu: {GameSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}x. 1x is normal.";

    [SpeedSlider(0.25f, 4f, Step = 0.25f, Chips = "0.5,1,2,4")] public float GameSpeed = 1f;

    [CheckBox("Pause gameplay while this menu is open")] public bool PauseWhileOpen = true;

    // ----------------------------------------------------------------------------------- Speed & QoL, right

    [Section("", Column = 1)]
    [SectionHeader("Quality of life")] public string QolHeader => "";

    [CheckBox("Auto-skip the intro")] public bool SkipIntro;

    [CheckBox("Auto-fill missing corpse pieces")] public bool AutoCorpse;

    [CheckBox("Skip the memory-pack punch")] public bool SkipPackPunch;

    [CheckBox("Auto-flip memory-pack cards")] public bool AutoFlipCards;

    [CheckBox("Fast memory-pack flow")] public bool FastPacks;

    [CheckBox("Disable Twitch integration")] public bool DisableTwitch = true;

    [Note("All gameplay options here are off by default. Twitch integration is disabled by default. Fast packs still leave the Yes/No deal choice to you.")]
    public string QolNote => "";

    [CheckBox("Use automatic phase speeds")] public bool PhaseSpeeds;

    [SpeedSlider(1f, 4f, Caption = "Normal game", ShowIf = "PhaseSpeeds")] public int NormalSpeed = 1;

    [SpeedSlider(1f, 20f, Caption = "Gambling animation", ShowIf = "PhaseSpeeds")] public int GamblingSpeed = 4;

    [SpeedSlider(1f, 20f, Caption = "Post-jackpot animation", ShowIf = "PhaseSpeeds")] public int JackpotSpeed = 10;

    [SpeedSlider(1f, 4f, Caption = "Cutscene game", ShowIf = "PhaseSpeeds")] public int CutsceneSpeed = 3;

    [SpeedSlider(1f, 4f, Caption = "Charm-discard burst", ShowIf = "PhaseSpeeds")] public int DiscardSpeed = 4;

    /// <summary>A hotkey row waits for a key.</summary>
    public bool Rebinding => KeyRowControl.Capturing;
}
