using CloverMod.Menu.Controls;
using Laniakea;
using Cmd = CloverMod.Bridge.BridgeContract.Command;

namespace CloverMod.Menu.Pages;

/// <summary>The Run tab, 1:1 from CloverMenu.DrawRunTools.</summary>
public sealed class RunPage
{
    [Section("")]
    [SectionHeader("Current run")] public string RunHeader => "";

    [Note("Live values from the active run.")] public string LiveNote => "";

    [Note(Tone.Ok, MinLines = 4, Framed = true)]
    public string Details => Live.Connected && Live.RunDetails.Length > 0 ? Live.RunDetails : "No active run.";

    [Buttons("Refresh run data", Cmd.RefreshRun, "Copy seed", Cmd.CopySeed)] public string RunButtons => "";

    [SectionHeader("Luck editor")] public string LuckHeader => "";

    [ActionRow("Activation luck", "Set", Cmd.SetActivationLuck)] public string ActivationLuck = "0";

    [Note("Multiplies the chance that a charm activates. 1.0 is normal; 2.0 is about twice as likely.")] public string ActivationNote => "";

    [ActionRow("Charm luck mult.", "Set", Cmd.SetCharmLuck)] public string CharmLuck = "0";

    [Note("Multiplies temporary slot luck added by charm effects. It does not raise charm activation chance.")] public string CharmNote => "";

    [ActionRow("Store luck", "Set", Cmd.SetStoreLuck)] public string StoreLuck = "0";

    [Note("Improves lucky reroll checks in the store. Higher is better.")] public string StoreNote => "";

    [ActionRow("Slot luck bonus", "Apply", Cmd.ApplySlotLuck, "Reset", Cmd.ResetSlotLuck, Primary = true)] public string SlotLuck = "0";

    [Note("Adds matching symbols directly to each spin. 1 point = 1 matching cell; 15 fills the 3x5 board. Applies on the next spin and is not saved.")]
    public string SlotNote => "";

    [Buttons("Reload luck values", Cmd.ReloadLuck, "Clear timed luck", Cmd.ClearTimedLuck)] public string LuckButtons => "";

    [Note(Tone.Warning)]
    public string Ranges =>
        $"Ranges: activation, charm, and store luck 0.5-100,000 (normal 1.0); slot luck bonus 0-{Live.LuckMaximum}. Values outside these ranges are rejected.";

    [SectionHeader("Run value editor")] public string EditorHeader => "";

    [ActionRow("Deadline level", "Set", Cmd.SetDeadline, ArmedText = "CONFIRM")] public string Deadline = "0";

    [ActionRow("Deposit", "Set", Cmd.SetDeposit, ArmedText = "CONFIRM")] public string Deposit = "0";

    [Note("Deadline level chooses the debt-progression step; it does not change the current round. These fields rewrite the active run. Click Set, then CONFIRM within 6 seconds.", Tone.Warning)]
    public string EditorNote => "";
}
