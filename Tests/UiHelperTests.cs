using System;
using System.Numerics;
using System.Reflection;
using CloverMod.UI;

namespace CloverMod.Tests
{
    internal static class UiHelperTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("7.1 float and double parsing rejects non-finite values", FloatParsing);
            runner.Add("7.2 integer and BigInteger parsing", IntegerParsing);
            runner.Add("7.3 symbol chance formatting", SymbolFormatting);
            runner.Add("7.4 display-name helpers", DisplayNames);
        }

        private static void FloatParsing()
        {
            MethodInfo parseFloat = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "TryParseFloat",
                typeof(string),
                typeof(float).MakeByRefType());
            MethodInfo parseDouble = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "TryParseDouble",
                typeof(string),
                typeof(double).MakeByRefType());

            object[] args = { "7.5", 0f };
            Assert.True((bool)parseFloat.Invoke(null, args));
            Assert.NearlyEqual(7.5f, (float)args[1]);

            args = new object[] { "1e3", 0f };
            Assert.True((bool)parseFloat.Invoke(null, args));
            Assert.NearlyEqual(1000f, (float)args[1]);

            args = new object[] { "NaN", 0f };
            Assert.False((bool)parseFloat.Invoke(null, args));
            args = new object[] { "Infinity", 0f };
            Assert.False((bool)parseFloat.Invoke(null, args));
            args = new object[] { "not-a-number", 0f };
            Assert.False((bool)parseFloat.Invoke(null, args));

            object[] doubleArgs = { "NaN", 0d };
            Assert.False((bool)parseDouble.Invoke(null, doubleArgs));
            doubleArgs = new object[] { "1.25", 0d };
            Assert.True((bool)parseDouble.Invoke(null, doubleArgs));
            Assert.True(Math.Abs((double)doubleArgs[1] - 1.25d) < 0.0001d);
        }

        private static void IntegerParsing()
        {
            MethodInfo parseInt = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "TryParseInt",
                typeof(string),
                typeof(int).MakeByRefType());
            MethodInfo parseLong = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "TryParseLong",
                typeof(string),
                typeof(long).MakeByRefType());
            MethodInfo parseBig = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "TryParseBigInteger",
                typeof(string),
                typeof(BigInteger).MakeByRefType());

            object[] args = { "1,000", 0 };
            Assert.True((bool)parseInt.Invoke(null, args));
            Assert.Equal(1000, (int)args[1]);

            args = new object[] { "-42", 0L };
            Assert.True((bool)parseLong.Invoke(null, args));
            Assert.Equal(-42L, (long)args[1]);

            object[] bigArgs = { "1,000", BigInteger.Zero };
            Assert.True((bool)parseBig.Invoke(null, bigArgs));
            Assert.Equal(new BigInteger(1000), (BigInteger)bigArgs[1]);

            bigArgs = new object[] { "nope", BigInteger.Zero };
            Assert.False((bool)parseBig.Invoke(null, bigArgs));
        }

        private static void SymbolFormatting()
        {
            MethodInfo format = Reflection.PrivateStatic(typeof(CloverMenu), "FormatSymbolChance", typeof(float));
            Assert.Equal("33.3333", (string)format.Invoke(null, new object[] { 33.33333f }));
            Assert.Equal("0", (string)format.Invoke(null, new object[] { 0f }));
            Assert.Equal("100", (string)format.Invoke(null, new object[] { 100f }));
        }

        private static void DisplayNames()
        {
            MethodInfo display = Reflection.PrivateStatic(typeof(CloverMenu), "DisplayName", typeof(string));
            MethodInfo split = Reflection.PrivateStatic(typeof(CloverMenu), "SplitPascalCase", typeof(string));
            MethodInfo charm = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "CharmDisplayName",
                typeof(PowerupScript.Identifier));
            MethodInfo modifier = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "ModifierDisplayName",
                typeof(PowerupScript.Modifier));
            MethodInfo pattern = Reflection.PrivateStatic(
                typeof(CloverMenu),
                "PatternDisplayName",
                typeof(PatternScript.Kind));

            Assert.Equal("Lemon", (string)display.Invoke(null, new object[] { "lemon" }));
            Assert.Equal("Golden Pepper", (string)split.Invoke(null, new object[] { "GoldenPepper" }));
            Assert.Equal("Skeleton Head", (string)charm.Invoke(
                null,
                new object[] { PowerupScript.Identifier.Skeleton_Head }));
            Assert.Equal("Symbol mult.", (string)modifier.Invoke(
                null,
                new object[] { PowerupScript.Modifier.symbolMultiplier }));
            Assert.Equal("3 horizontal", (string)pattern.Invoke(
                null,
                new object[] { PatternScript.Kind.horizontal3 }));
        }
    }
}
