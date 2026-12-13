using System.Globalization;
using System.Reflection;
using CloverMod.Bridge;
using CloverMod.Menu.Controls;
using Laniakea;
using Cmd = CloverMod.Bridge.BridgeContract.Command;

namespace CloverMod.Menu.Pages;

/// <summary>
/// The Symbols tab, 1:1 from CloverMenu.DrawSymbols: chances on the left, coin values on the right.
/// Changing one chance keeps it fixed and shares the rest of 100% over the unlocked symbols (AdjustSymbolChances).
/// </summary>
public sealed class SymbolsPage
{
    [Section("")]
    [SectionHeader("Symbol spawn chances")] public string ChancesHeader => "";

    [SymbolChance("Lemon")] public string ChanceLemon = "20";
    [SymbolChance("Cherry")] public string ChanceCherry = "20";
    [SymbolChance("Clover")] public string ChanceClover = "20";
    [SymbolChance("Bell")] public string ChanceBell = "10";
    [SymbolChance("Diamond")] public string ChanceDiamond = "10";
    [SymbolChance("Coins")] public string ChanceCoins = "10";
    [SymbolChance("Seven")] public string ChanceSeven = "10";

    [Saved] public bool LockLemon;
    [Saved] public bool LockCherry;
    [Saved] public bool LockClover;
    [Saved] public bool LockBell;
    [Saved] public bool LockDiamond;
    [Saved] public bool LockCoins;
    [Saved] public bool LockSeven;

    [Note(Tone.Ok, ShowIf = "TotalOk")] public string TotalText => Total();

    [Note(Tone.Warning, ShowIf = "!TotalOk")] public string TotalWarning => Total();

    [Buttons("Load current chances", Cmd.LoadSymbolChances, "Share remaining equally", LocalCommand.ShareEqually)]
    public string ChanceButtons => "";

    [Buttons("Unlock all chances", LocalCommand.UnlockChances)] public string UnlockButton => "";

    [Buttons("APPLY SYMBOL CHANCES", Cmd.ApplySymbolChances, Fill = true, Primary = 0)] public string ApplyChances => "";

    [Note("Changing one value keeps it fixed and shares the remaining 100% across unlocked symbols. Locked values never move.")]
    public string ChancesNote => "";

    [Section("", Column = 1)]
    [SectionHeader("Symbol coin values")] public string ValuesHeader => "";

    [ActionRow("Lemon", Icon = "symbol.Lemon")] public string ValueLemon = "0";
    [ActionRow("Cherry", Icon = "symbol.Cherry")] public string ValueCherry = "0";
    [ActionRow("Clover", Icon = "symbol.Clover")] public string ValueClover = "0";
    [ActionRow("Bell", Icon = "symbol.Bell")] public string ValueBell = "0";
    [ActionRow("Diamond", Icon = "symbol.Diamond")] public string ValueDiamond = "0";
    [ActionRow("Coins", Icon = "symbol.Coins")] public string ValueCoins = "0";
    [ActionRow("Seven", Icon = "symbol.Seven")] public string ValueSeven = "0";

    [Buttons("Load current values", Cmd.LoadSymbolValues, "Reset vanilla bonuses", Cmd.ResetSymbolBonuses)]
    public string ValueButtons => "";

    [Buttons("APPLY SYMBOL COIN VALUES", Cmd.ApplySymbolValues, Fill = true, Primary = 0)] public string ApplyValues => "";

    [Note("Base coin value for each symbol, before global multipliers and charm effects.")] public string ValuesNote => "";

    /// <summary>The total is valid and 100 (within 0.05).</summary>
    public bool TotalOk => TryTotal(out float total) && Math.Abs(total - 100f) <= 0.05f;

    public static bool TryChance(string text, out float value)
    {
        text = text?.Trim() ?? string.Empty;
        if ((float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
             float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)) &&
            float.IsFinite(value))
        {
            return true;
        }

        value = 0f;
        return false;
    }

    public static string Format(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    public bool IsLocked(string key) => (bool)(Field("Lock" + key).GetValue(this) ?? false);

    public void SetLocked(string key, bool locked) => Field("Lock" + key).SetValue(this, locked);

    public string Chance(string key) => (string?)Field("Chance" + key).GetValue(this) ?? string.Empty;

    public void SetChance(string key, string value) => Field("Chance" + key).SetValue(this, value);

    /// <summary>CloverMenu.AdjustSymbolChances: the edited symbol stays, the unlocked others share the rest.</summary>
    public void Adjust(string edited, float editedValue)
    {
        float lockedTotal = 0f;
        int adjustable = 0;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (key == edited)
            {
                continue;
            }

            if (IsLocked(key))
            {
                if (TryChance(Chance(key), out float locked))
                {
                    lockedTotal += MathF.Max(0f, locked);
                }
            }
            else
            {
                adjustable++;
            }
        }

        editedValue = Math.Clamp(editedValue, 0f, MathF.Max(0f, 100f - lockedTotal));
        if (adjustable == 0)
        {
            editedValue = MathF.Max(0f, 100f - lockedTotal);
        }

        SetChance(edited, Format(editedValue));
        float remaining = MathF.Max(0f, 100f - editedValue - lockedTotal);
        float otherTotal = 0f;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (key != edited && !IsLocked(key) && TryChance(Chance(key), out float current))
            {
                otherTotal += MathF.Max(0f, current);
            }
        }

        int adjusted = 0;
        float allocated = 0f;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (key == edited || IsLocked(key))
            {
                continue;
            }

            adjusted++;
            float next;
            if (adjusted == adjustable)
            {
                next = remaining - allocated;
            }
            else if (otherTotal <= 0f)
            {
                next = remaining / adjustable;
            }
            else
            {
                TryChance(Chance(key), out float current);
                next = MathF.Max(0f, current) / otherTotal * remaining;
            }

            SetChance(key, Format(MathF.Max(0f, next)));
            if (TryChance(Chance(key), out float shown))
            {
                allocated += shown;
            }
        }
    }

    /// <summary>CloverMenu.EqualizeSymbolChances. Returns the status message and whether it worked.</summary>
    public (string Message, bool Ok) ShareEqually()
    {
        float lockedTotal = 0f;
        int unlocked = 0;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (IsLocked(key))
            {
                if (!TryChance(Chance(key), out float locked))
                {
                    return ($"Locked chance for {key} is invalid.", false);
                }

                lockedTotal += locked;
            }
            else
            {
                unlocked++;
            }
        }

        if (unlocked == 0 || lockedTotal > 100f)
        {
            return (unlocked == 0 ? "Unlock at least one symbol first." : "Locked symbol chances already exceed 100.", false);
        }

        float remaining = 100f - lockedTotal;
        float allocated = 0f;
        int assigned = 0;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (IsLocked(key))
            {
                continue;
            }

            assigned++;
            SetChance(key, Format(assigned == unlocked ? remaining - allocated : remaining / unlocked));
            if (TryChance(Chance(key), out float shown))
            {
                allocated += shown;
            }
        }

        return ("Unlocked symbol chances distributed equally. Click Apply to save them.", true);
    }

    public void UnlockAll()
    {
        foreach (string key in BridgeContract.SymbolKeys)
        {
            SetLocked(key, false);
        }
    }

    private bool TryTotal(out float total)
    {
        total = 0f;
        foreach (string key in BridgeContract.SymbolKeys)
        {
            if (!TryChance(Chance(key), out float value) || value < 0f || value > 100f)
            {
                return false;
            }

            total += value;
        }

        return true;
    }

    private string Total() => TryTotal(out float total) ? $"Total: {Format(total)} / 100" : "Total: invalid input";

    private static FieldInfo Field(string name) =>
        typeof(SymbolsPage).GetField(name, BindingFlags.Instance | BindingFlags.Public)
        ?? throw new InvalidOperationException("No symbol field " + name);
}
