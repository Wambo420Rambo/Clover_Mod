using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BigInteger = System.Numerics.BigInteger;

namespace CloverMod.Core
{
    /// <summary>
    /// Number parsing and display names shared by the Laniakea command router and the IMGUI fallback menu,
    /// so both accept exactly the same input (invariant culture first, then the player's own).
    /// </summary>
    internal static class InputParsing
    {
        public static bool TryParseBigInteger(string input, out BigInteger value)
        {
            input = input?.Trim();
            return BigInteger.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   BigInteger.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        public static bool TryParseInt(string input, out int value)
        {
            input = input?.Trim();
            return int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        public static bool TryParseLong(string input, out long value)
        {
            input = input?.Trim();
            return long.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
                   long.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value);
        }

        public static bool TryParseFloat(string input, out float value)
        {
            input = input?.Trim();
            if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                float.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                if (!float.IsNaN(value) && !float.IsInfinity(value))
                {
                    return true;
                }
            }

            value = 0f;
            return false;
        }

        public static bool TryParseDouble(string input, out double value)
        {
            input = input?.Trim();
            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                if (!double.IsNaN(value) && !double.IsInfinity(value))
                {
                    return true;
                }
            }

            value = 0d;
            return false;
        }

        public static string FormatSymbolChance(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        public static string DisplayName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        /// <summary>"Skeleton_Head" → "Skeleton Head", "CatToy" → "Cat Toy".</summary>
        public static string CharmDisplayName(string identifier)
        {
            string value = identifier.Replace('_', ' ');
            StringBuilder result = new StringBuilder(value.Length + 8);
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (index > 0 && char.IsUpper(character) && value[index - 1] != ' ' && !char.IsUpper(value[index - 1]))
                {
                    result.Append(' ');
                }

                result.Append(character);
            }

            return result.ToString();
        }

        public static string ModifierDisplayName(PowerupScript.Modifier modifier)
        {
            return modifier switch
            {
                PowerupScript.Modifier.symbolMultiplier => "Symbol mult.",
                PowerupScript.Modifier.patternMultiplier => "Pattern mult.",
                PowerupScript.Modifier.cloverTicket => "Clover ticket",
                _ => DisplayName(modifier.ToString()),
            };
        }

        public static string PatternDisplayName(PatternScript.Kind kind)
        {
            return kind switch
            {
                PatternScript.Kind.horizontal3 => "3 horizontal",
                PatternScript.Kind.horizontal4 => "4 horizontal",
                PatternScript.Kind.horizontal5 => "5 horizontal",
                PatternScript.Kind.vertical3 => "3 vertical",
                PatternScript.Kind.diagonal3 => "3 diagonal",
                PatternScript.Kind.pyramidInverted => "Pyramid inverted",
                PatternScript.Kind.triangleInverted => "Triangle inverted",
                _ => DisplayName(kind.ToString()),
            };
        }

        /// <summary>Memory-card descriptions carry TextMeshPro sprite tags; the menus show them as "[Coin Symbol]".</summary>
        public static string StripSpriteTags(string text)
        {
            return SpriteTag.Replace(text ?? string.Empty, match => "[" + SplitPascalCase(match.Groups[1].Value) + "]");
        }

        public static string SplitPascalCase(string value)
        {
            return Regex.Replace(value, "(?<!^)([A-Z])", " $1");
        }

        private static readonly Regex SpriteTag = new Regex(
            "<sprite[^>]*name=\"([^\"]+)\"[^>]*>",
            RegexOptions.IgnoreCase);
    }
}
