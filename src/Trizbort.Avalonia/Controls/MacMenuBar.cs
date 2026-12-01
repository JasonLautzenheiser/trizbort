using Trizbort.Avalonia.Localisation;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   On a Mac, Recast's menus go in the menu bar at the top of the screen, as every Mac app's do (Lee, 29 Nov 2026,
///   after the Mac test). They mirror the window's own menus, which stay the one place menus are built (hidden on a
///   Mac): each menu is copied afresh as it opens, so it's never out of date. About, Settings and Quit move to the
///   app menu, and there's a Window menu (Minimize, Zoom).
/// </summary>
/// <remarks>
///   A Mac menu's shortcuts are live keys, taken before the window or a text box sees them. So only Cmd (or Control)
///   shortcuts and function keys go on the menus: R, Delete, the arrows and the like keep working through the map,
///   where they always have, without taking those keys from text boxes. Cut, copy, paste, select all, undo and redo
///   act on a text box when one has the focus, and no map command runs while a dialog is in front.
/// </remarks>
public static class MacMenuBar
{
    /// <summary>Commands that move to the app menu, as on every Mac.</summary>
    private static readonly HashSet<string> _appMenuIds = new() { "help.about", "edit.appSettings", "file.exit" };

    /// <summary>
    ///   Puts <paramref name="menu" />'s menus in the Mac menu bar for <paramref name="window" />, adds the app menu
    ///   and the Window menu, and hides the menus in the window.
    /// </summary>
    public static NativeMenu Install(Window window, Menu menu)
    {
        var bar = Build(window, menu.Items.OfType<MenuItem>().ToList());
        NativeMenu.SetMenu(window, bar);
        if (Application.Current is { } app) NativeMenu.SetMenu(app, BuildAppMenu(window, menu.Items.OfType<MenuItem>().ToList()));
        menu.IsVisible = false;
        return bar;
    }

    /// <summary>The menu bar: the window's menus, with a Window menu before Help.</summary>
    public static NativeMenu Build(Window window, IReadOnlyList<MenuItem> tops)
    {
        var bar = new NativeMenu();
        foreach (var top in tops)
        {
            var header = Plain(top.Header);
            if (header == Strings.Get("menu.help")) bar.Items.Add(WindowMenu(window));
            bar.Items.Add(new NativeMenuItem { Header = header, Menu = MirrorMenu(window, top) });
        }

        if (!tops.Any(t => Plain(t.Header) == Strings.Get("menu.help"))) bar.Items.Add(WindowMenu(window));
        return bar;
    }

    /// <summary>The app menu's own items: About Trizbort Recast, then Settings... (the Mac adds Hide and Quit).</summary>
    public static NativeMenu BuildAppMenu(Window window, IReadOnlyList<MenuItem> tops)
    {
        var appMenu = new NativeMenu();
        var about = Find(tops, "help.about");
        var settings = Find(tops, "edit.appSettings");
        if (about != null)
            appMenu.Items.Add(new NativeMenuItem { Header = Strings.Get("macMenu.about", "About Trizbort Recast"), Command = Guarded(window, about) });
        if (settings != null)
        {
            appMenu.Items.Add(new NativeMenuItemSeparator());
            appMenu.Items.Add(new NativeMenuItem
            {
                Header = Strings.Get("macMenu.settings", "Settings..."),
                Command = Guarded(window, settings),
                Gesture = new KeyGesture(Key.OemComma, KeyModifiers.Meta)
            });
        }

        return appMenu;
    }

    private static NativeMenuItem WindowMenu(Window window)
    {
        var menu = new NativeMenu();
        menu.Items.Add(new NativeMenuItem
        {
            Header = Strings.Get("macMenu.minimize", "Minimize"),
            Gesture = new KeyGesture(Key.M, KeyModifiers.Meta),
            Command = new Run(() => window.WindowState = WindowState.Minimized)
        });
        menu.Items.Add(new NativeMenuItem
        {
            Header = Strings.Get("macMenu.zoom", "Zoom"),
            Command = new Run(() => window.WindowState =
                window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized)
        });
        return new NativeMenuItem { Header = Strings.Get("macMenu.window", "Window"), Menu = menu };
    }

    /// <summary>A copy of <paramref name="source" />'s submenu, copied again each time it opens.</summary>
    private static NativeMenu MirrorMenu(Window window, MenuItem source)
    {
        var native = new NativeMenu();
        Fill(window, native, source);
        native.Opening += (_, _) => Fill(window, native, source);
        return native;
    }

    private static void Fill(Window window, NativeMenu native, MenuItem source)
    {
        // as if the window's menu opened: menus that fill themselves then (recent maps, regions) are up to date
        source.RaiseEvent(new RoutedEventArgs(MenuItem.SubmenuOpenedEvent, source));

        native.Items.Clear();
        foreach (var child in source.Items)
        {
            if (child is Separator)
            {
                // none at the top, and never two in a row (left where an app-menu command was taken out)
                if (native.Items.Count > 0 && native.Items[^1] is not NativeMenuItemSeparator)
                    native.Items.Add(new NativeMenuItemSeparator());
                continue;
            }

            if (child is not MenuItem item || !item.IsVisible) continue;
            if (item.Tag is string id && _appMenuIds.Contains(id)) continue;
            native.Items.Add(Mirror(window, item));
        }

        if (native.Items.Count > 0 && native.Items[^1] is NativeMenuItemSeparator) native.Items.RemoveAt(native.Items.Count - 1);
    }

    private static NativeMenuItem Mirror(Window window, MenuItem item)
    {
        var native = new NativeMenuItem { Header = Plain(item.Header), IsEnabled = item.IsEnabled };
        // a submenu: one with items, or a command's list that fills itself as it opens (no command of its own)
        if (item.ItemCount > 0 || (item.Command == null && item.Tag is string))
        {
            native.Menu = MirrorMenu(window, item);
            return native;
        }

        native.Command = Guarded(window, item);
        if (item.InputGesture is { } gesture && OnMenu(gesture)) native.Gesture = gesture;
        if (item.ToggleType == MenuItemToggleType.CheckBox)
        {
            native.ToggleType = NativeMenuItemToggleType.CheckBox;
            native.IsChecked = item.IsChecked;
        }

        return native;
    }

    /// <summary>
    ///   Shortcuts the Mac menu can take: those with Cmd or Control, and function keys. Anything else stays with the
    ///   map, so a text box still gets its letters, Delete and arrows.
    /// </summary>
    public static bool OnMenu(KeyGesture gesture)
    {
        if ((gesture.KeyModifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0) return true;
        return gesture.Key is >= Key.F1 and <= Key.F12;
    }

    /// <summary>
    ///   Runs a menu item's command, or its click, from the Mac menu: for cut, copy, paste, select all, undo and redo,
    ///   on the focused text box when there is one; and only when Recast's own window is in front, not a dialog.
    /// </summary>
    private static ICommand Guarded(Window window, MenuItem item)
    {
        var id = item.Tag as string;
        return new Run(() =>
        {
            var active = ActiveWindow() ?? window;
            if (active.FocusManager?.GetFocusedElement() is TextBox box && TextAction(box, id)) return;
            if (!ReferenceEquals(active, window)) return;

            if (item.Command is { } command)
            {
                if (command.CanExecute(item.CommandParameter)) command.Execute(item.CommandParameter);
            }
            else
            {
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
            }
        }, () => item.IsEnabled);
    }

    /// <summary>The text box's own cut, copy, paste and so on, for those commands; false for any other.</summary>
    internal static bool TextAction(TextBox box, string? id)
    {
        switch (id)
        {
            case "edit.copy": box.Copy(); return true;
            case "edit.cut": box.Cut(); return true;
            case "edit.paste": box.Paste(); return true;
            case "edit.selectAll": box.SelectAll(); return true;
            case "edit.undo": box.Undo(); return true;
            case "edit.redo": box.Redo(); return true;
            default: return false;
        }
    }

    private static Window? ActiveWindow() =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows.FirstOrDefault(w => w.IsActive);

    private static MenuItem? Find(IEnumerable<MenuItem> items, string id)
    {
        foreach (var item in items)
        {
            if (item.Tag as string == id) return item;
            if (Find(item.Items.OfType<MenuItem>(), id) is { } found) return found;
        }

        return null;
    }

    /// <summary>A menu header without its access-key underscores ("Save _As..." is "Save As...", "__" is "_").</summary>
    internal static string Plain(object? header)
    {
        var text = header?.ToString() ?? string.Empty;
        return text.Replace("__", "\u0001").Replace("_", string.Empty).Replace("\u0001", "_");
    }

    private sealed class Run : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public Run(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();
    }
}
