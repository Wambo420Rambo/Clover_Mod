using System;

namespace CloverMod.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            GamePaths.InstallResolver();

            if (!GamePaths.Validate(out string error))
            {
                Console.Error.WriteLine("TEST SETUP FAILED: " + error);
                return 2;
            }

            TestRunner runner = new TestRunner();
            PatchTargetTests.Register(runner);
            LuckModifierTests.Register(runner);
            GameActionsTests.Register(runner);
            UndoManagerTests.Register(runner);
            ConfigTests.Register(runner);
            MultipleMemoryCardTests.Register(runner);
            UiHelperTests.Register(runner);
            ProjectConsistencyTests.Register(runner);
            TwitchPingTests.Register(runner);
            return runner.Run();
        }
    }
}
