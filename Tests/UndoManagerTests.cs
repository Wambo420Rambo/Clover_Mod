using System;
using BepInEx.Logging;
using CloverMod.Core;

namespace CloverMod.Tests
{
    internal static class UndoManagerTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Add("4.1 empty undo reports failure", EmptyUndo);
            runner.Add("4.2 recorded action runs once", RecordedAction);
            runner.Add("4.3 newest action replaces older action", LatestAction);
            runner.Add("4.4 failing undo keeps the action available", FailingUndo);
        }

        private static UndoManager Create()
        {
            return new UndoManager(new ManualLogSource("CloverMod.Tests"));
        }

        private static void EmptyUndo()
        {
            UndoManager undo = Create();
            Assert.False(undo.CanUndo);
            Assert.Equal(string.Empty, undo.Description);
            Assert.False(undo.Undo().Succeeded);
        }

        private static void RecordedAction()
        {
            UndoManager undo = Create();
            int calls = 0;
            undo.Record("increment", () => calls++);
            Assert.True(undo.CanUndo);
            Assert.Equal("increment", undo.Description);

            Assert.True(undo.Undo().Succeeded);
            Assert.Equal(1, calls);
            Assert.False(undo.CanUndo);
            Assert.False(undo.Undo().Succeeded);
        }

        private static void LatestAction()
        {
            UndoManager undo = Create();
            int first = 0;
            int second = 0;
            undo.Record("first", () => first++);
            undo.Record("second", () => second++);

            Assert.True(undo.Undo().Succeeded);
            Assert.Equal(0, first);
            Assert.Equal(1, second);
        }

        private static void FailingUndo()
        {
            UndoManager undo = Create();
            undo.Record("throws", () => throw new InvalidOperationException("expected failure"));

            Assert.False(undo.Undo().Succeeded);
            Assert.True(undo.CanUndo);
            Assert.Equal("throws", undo.Description);
        }
    }
}
