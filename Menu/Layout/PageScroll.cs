using System.Collections;
using System.Reflection;
using Laniakea;
using Laniakea.Rendering;

namespace CloverMod.Menu.Layout;

/// <summary>
/// Reaches Laniakea's own scroll state of the current page (PageView keeps one ScrollArea per page and tab), so the
/// CloverMod scroll bar can show and move it. Laniakea 1.3 scrolls only with the wheel; everything here is read by
/// reflection and simply does nothing if a later Laniakea version changes those internals.
/// </summary>
internal static class PageScroll
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static bool failed;
    private static object? pageView;
    private static IDictionary? scrolls;
    private static IList? cards;
    private static MethodInfo? columnHeight;

    /// <summary>The current page's scroll position and its maximum, after <see cref="MenuShell.DrawPage"/>.</summary>
    public static bool TryGet(MenuShell shell, Rect page, out object area, out float offset, out float max)
    {
        area = null!;
        offset = 0f;
        max = 0f;
        if (!Bind(shell) || scrolls == null || cards == null || columnHeight == null)
        {
            return false;
        }

        try
        {
            object? found = null;
            foreach (DictionaryEntry entry in scrolls)
            {
                object key = entry.Key;
                FieldInfo? first = key.GetType().GetField("Item1");
                FieldInfo? second = key.GetType().GetField("Item2");
                object? pageModel = first?.GetValue(key);
                object? handle = pageModel?.GetType().GetProperty("Handle", Any)?.GetValue(pageModel);
                if (ReferenceEquals(handle, shell.Page) && Equals(second?.GetValue(key) as string, shell.Tab))
                {
                    found = entry.Value;
                    break;
                }
            }

            if (found == null)
            {
                return false;
            }

            // PageView: the left column ends above its (hidden) footer, the right one uses the whole height.
            float left = (float)columnHeight.Invoke(pageView, new object[] { cards, 0 })!;
            float right = (float)columnHeight.Invoke(pageView, new object[] { cards, 1 })!;
            float leftHeight = Math.Max(0f, page.H - 39f - shell.Theme.SectionGap);
            max = Math.Max(0f, Math.Max(left - leftHeight, right - page.H));
            offset = (float)found.GetType().GetProperty("Offset", Any)!.GetValue(found)!;
            area = found;
            return true;
        }
        catch
        {
            failed = true;
            return false;
        }
    }

    /// <summary>Moves the page; Laniakea keeps it in range on its next frame.</summary>
    public static void Set(object area, float offset)
    {
        try
        {
            area.GetType().GetMethod("ScrollTo", Any)?.Invoke(area, new object[] { MathF.Round(offset) });
        }
        catch
        {
            failed = true;
        }
    }

    private static bool Bind(MenuShell shell)
    {
        if (failed)
        {
            return false;
        }

        if (pageView != null)
        {
            return true;
        }

        try
        {
            object? window = typeof(MenuShell).GetField("_window", Any)?.GetValue(shell);
            pageView = window?.GetType().GetField("_pageView", Any)?.GetValue(window);
            if (pageView == null)
            {
                failed = true;
                return false;
            }

            Type type = pageView.GetType();
            scrolls = type.GetField("_scroll", Any)?.GetValue(pageView) as IDictionary;
            cards = type.GetField("_cards", Any)?.GetValue(pageView) as IList;
            columnHeight = type.GetMethod("ColumnHeight", Any);
            failed = scrolls == null || cards == null || columnHeight == null;
            return !failed;
        }
        catch
        {
            failed = true;
            return false;
        }
    }

    /// <summary>
    /// Turns off Laniakea's "Reset" in the page footer (the footer is covered, so its Reset must not stay
    /// clickable underneath): SettingsFile.CanReset is false without the defaults factory.
    /// </summary>
    public static void DisableFooterReset(object? app)
    {
        if (app == null)
        {
            return;
        }

        try
        {
            object? file = null;
            for (Type? type = app.GetType(); type != null && file == null; type = type.BaseType)
            {
                file = type.GetField("_file", Any)?.GetValue(app);
            }

            FieldInfo? defaults = file?.GetType()
                .GetFields(Any)
                .FirstOrDefault(field => field.Name.Contains("createDefaults", StringComparison.Ordinal));
            defaults?.SetValue(file, null);
        }
        catch
        {
            // Without it the footer's Reset still needs two clicks within 3 s on a covered strip.
        }
    }
}
