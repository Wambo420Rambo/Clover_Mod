using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace CloverMod.Tests
{
    internal static class GamePaths
    {
        private static bool resolverInstalled;

        internal static string GameDir
        {
            get
            {
                string configured = Environment.GetEnvironmentVariable("CLOVERPIT_DIR");
                return string.IsNullOrEmpty(configured)
                    ? @"C:\Program Files (x86)\Steam\steamapps\common\CloverPit"
                    : configured;
            }
        }

        internal static string ManagedDir => Path.Combine(GameDir, "CloverPit_Data", "Managed");

        internal static string BepInExCoreDir => Path.Combine(GameDir, "BepInEx", "core");

        internal static void InstallResolver()
        {
            if (resolverInstalled)
            {
                return;
            }

            resolverInstalled = true;
            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
        }

        internal static bool Validate(out string error)
        {
            string[] required =
            {
                Path.Combine(ManagedDir, "Assembly-CSharp.dll"),
                Path.Combine(BepInExCoreDir, "0Harmony.dll"),
                Path.Combine(BepInExCoreDir, "BepInEx.dll"),
                Path.Combine(AppContext.BaseDirectory, "CloverMod.dll"),
            };

            foreach (string path in required)
            {
                if (!File.Exists(path))
                {
                    error = "Missing required assembly: " + path;
                    return false;
                }
            }

            error = null;
            return true;
        }

        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            string simpleName = new AssemblyName(args.Name).Name;
            foreach (string directory in new[] { ManagedDir, BepInExCoreDir, AppContext.BaseDirectory })
            {
                string candidate = Path.Combine(directory, simpleName + ".dll");
                if (File.Exists(candidate))
                {
                    return Assembly.LoadFrom(candidate);
                }
            }

            return null;
        }
    }

    internal sealed class TestRunner
    {
        private readonly List<KeyValuePair<string, Action>> tests = new();

        internal void Add(string name, Action test)
        {
            tests.Add(new KeyValuePair<string, Action>(name, test));
        }

        internal int Run()
        {
            int passed = 0;
            List<string> failures = new();
            foreach (KeyValuePair<string, Action> test in tests)
            {
                try
                {
                    test.Value();
                    passed++;
                    Console.WriteLine("PASS  " + test.Key);
                }
                catch (Exception exception)
                {
                    failures.Add(test.Key + ": " + exception.Message);
                    Console.WriteLine("FAIL  " + test.Key);
                    Console.WriteLine("      " + exception.GetType().Name + ": " + exception.Message);
                }
            }

            Console.WriteLine();
            Console.WriteLine($"{passed}/{tests.Count} tests passed.");
            if (failures.Count == 0)
            {
                Console.WriteLine("ALL TESTS PASSED");
                return 0;
            }

            Console.WriteLine("FAILURES:");
            foreach (string failure in failures)
            {
                Console.WriteLine(" - " + failure);
            }
            return 1;
        }
    }

    internal static class Assert
    {
        internal static void True(bool condition, string message = "Expected true.")
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        internal static void False(bool condition, string message = "Expected false.")
        {
            if (condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        internal static void Equal<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(
                    message ?? $"Expected <{expected}>, got <{actual}>.");
            }
        }

        internal static void NotEqual<T>(T unexpected, T actual, string message = null)
        {
            if (EqualityComparer<T>.Default.Equals(unexpected, actual))
            {
                throw new InvalidOperationException(
                    message ?? $"Did not expect <{actual}>.");
            }
        }

        internal static void NearlyEqual(float expected, float actual, float tolerance = 0.0001f)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new InvalidOperationException($"Expected {expected}, got {actual}.");
            }
        }

        internal static void NotNull(object value, string message = "Expected a value.")
        {
            if (value == null)
            {
                throw new InvalidOperationException(message);
            }
        }

        internal static void Null(object value, string message = "Expected null.")
        {
            if (value != null)
            {
                throw new InvalidOperationException(message);
            }
        }

        internal static void Contains(string expected, string actual, string message = null)
        {
            if (actual == null || actual.IndexOf(expected, StringComparison.Ordinal) < 0)
            {
                throw new InvalidOperationException(
                    message ?? $"Expected <{actual}> to contain <{expected}>.");
            }
        }

        internal static T Throws<T>(Action action, string message = null) where T : Exception
        {
            try
            {
                action();
            }
            catch (T exception)
            {
                return exception;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    message ?? $"Expected {typeof(T).Name}, got {exception.GetType().Name}.");
            }

            throw new InvalidOperationException(message ?? $"Expected {typeof(T).Name}, but nothing was thrown.");
        }

        internal static void Fail(string message)
        {
            throw new InvalidOperationException(message);
        }
    }

    internal static class Reflection
    {
        internal static MethodInfo PrivateStatic(Type type, string name, params Type[] parameterTypes)
        {
            MethodInfo method = type.GetMethod(
                name,
                BindingFlags.NonPublic | BindingFlags.Static,
                binder: null,
                types: parameterTypes,
                modifiers: null);
            Assert.NotNull(method, $"Missing method {type.FullName}.{name}.");
            return method;
        }

        internal static object Invoke(MethodInfo method, params object[] arguments)
        {
            return method.Invoke(null, arguments);
        }
    }
}
