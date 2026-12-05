using System;
using System.IO;

namespace CloverMod.Tests
{
    internal static class ProjectConsistencyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("8.1 version numbers stay in sync", VersionSync);
            runner.Add("8.2 required project documents exist", DocumentsExist);
        }

        private static string ProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                ".."));
        }

        private static void VersionSync()
        {
            string root = ProjectRoot();
            string csproj = File.ReadAllText(Path.Combine(root, "CloverMod.csproj"));
            string manifest = File.ReadAllText(Path.Combine(root, "manifest.json"));
            string readme = File.ReadAllText(Path.Combine(root, "README.md"));

            Assert.Equal("2.1.0", Plugin.PluginVersion);
            Assert.Contains("<Version>2.1.0</Version>", csproj);
            Assert.Contains("<AssemblyVersion>2.1.0.0</AssemblyVersion>", csproj);
            Assert.Contains("\"version_number\": \"2.1.0\"", manifest);
            Assert.Contains("Clover Mod v2.1.0 loaded", readme);
        }

        private static void DocumentsExist()
        {
            string root = ProjectRoot();
            string[] required =
            {
                "CloverMod.csproj",
                "CloverMod.sln",
                "manifest.json",
                "README.md",
                "CHANGELOG.md",
                "LICENSE",
                Path.Combine("Tests", "CloverMod.Tests.csproj"),
                Path.Combine("Tests", "README.md"),
            };

            foreach (string relativePath in required)
            {
                string path = Path.Combine(root, relativePath);
                Assert.True(File.Exists(path), "Missing project document: " + relativePath);
            }
        }
    }
}
