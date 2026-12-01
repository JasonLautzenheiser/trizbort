using System;
using System.Threading.Tasks;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Domain.Enums;
using Trizbort.Editor;
using Trizbort.Editor.Commands;
using Trizbort.Editor.Input;
using Trizbort.Export;

namespace Trizbort.Avalonia.Services;

/// <summary>
///   Registers the application-level commands (files, dialogs, automap) in the command catalogue. They call the
///   existing <see cref="MainWindowViewModel" /> commands so no logic is duplicated.
/// </summary>
public static class AppCommands
{
    /// <summary>The default catalogue plus the app-level commands. <paramref name="vm" /> may be null (commands then do nothing).</summary>
    public static CommandCatalogue CreateCatalogue(MainWindowViewModel? vm)
    {
        var catalogue = CommandCatalogue.CreateDefault();
        Register(catalogue, vm);
        return catalogue;
    }

    /// <summary>
    ///   Adds the app-level commands. <paramref name="vm" /> may be null, for hosts (such as a standalone canvas) that
    ///   only need the command definitions and supply their own execution.
    /// </summary>
    public static void Register(CommandCatalogue c, MainWindowViewModel? vm)
    {
        var primary = ModifierKeys.Primary;

        Func<EditorSession, Task> Run(Func<Task> action) => _ => vm == null ? Task.CompletedTask : action();

        c.Register(new EditorCommand
        {
            Id = "file.new",
            Title = "_New Map",
            MenuPath = "File",
            Group = "1-a-new",
            Gestures = new[] { new KeyGesture(InputKey.N, primary) },
            ShowInToolbar = true, ToolbarOrder = 10, ToolbarGroup = "1-file", IconKey = "IconNew",
            ExecuteAsyncFunc = Run(() => vm!.NewMapAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "file.open",
            Title = "_Open Map...",
            MenuPath = "File",
            Group = "1-b-open",
            Gestures = new[] { new KeyGesture(InputKey.O, primary) },
            ShowInToolbar = true, ToolbarOrder = 20, ToolbarGroup = "1-file", IconKey = "IconOpen",
            ExecuteAsyncFunc = Run(() => vm!.OpenMapAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "file.save",
            Title = "_Save Map",
            MenuPath = "File",
            Group = "1-c-save",
            Gestures = new[] { new KeyGesture(InputKey.S, primary) },
            ShowInToolbar = true, ToolbarOrder = 30, ToolbarGroup = "1-file", IconKey = "IconSave",
            ExecuteAsyncFunc = Run(() => vm!.SaveMapAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "file.saveAs",
            Title = "Save Map _As...",
            MenuPath = "File",
            Group = "1-c-save",
            Gestures = new[] { new KeyGesture(InputKey.S, primary | ModifierKeys.Shift) },
            ExecuteAsyncFunc = Run(() => vm!.SaveMapAsAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "file.openWeb",
            Title = "Open Map from _Web...",
            MenuPath = "File",
            Group = "1-b-open",
            Gestures = new[] { new KeyGesture(InputKey.O, primary | ModifierKeys.Shift) },
            ExecuteAsyncFunc = s => vm == null ? Task.CompletedTask : WebAndSmartSaveCommands.OpenFromWebAsync(s, vm)
        });
        c.Register(new EditorCommand
        {
            // Ctrl+W / Cmd+W closes, as everywhere (Lee, 29 Nov 2026): the map, asking to save it first, leaving
            // an empty one
            Id = "file.close",
            Title = "_Close Map",
            MenuPath = "File",
            Group = "1-b-open",
            Gestures = new[] { new KeyGesture(InputKey.W, primary) },
            ExecuteAsyncFunc = Run(() => vm!.NewMapAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "file.smartSave",
            Title = "Sma_rt Save",
            MenuPath = "File",
            Group = "1-c-save",
            Gestures = new[] { new KeyGesture(InputKey.S, primary | ModifierKeys.Alt) },
            ExecuteAsyncFunc = s => vm == null ? Task.CompletedTask : WebAndSmartSaveCommands.SmartSaveAsync(s, vm)
        });

        // Group is "<group in File menu>/<group in Export submenu>".
        RegisterExport(c, "file.export.png", "_Image...", "2-export/1-image", Run(() => vm!.ExportImageAsync()));
        RegisterExport(c, "file.export.pdf", "_PDF...", "2-export/1-image", Run(() => vm!.ExportPdfAsync()));
        ExportCommands.Register(
            c,
            language => vm == null ? Task.CompletedTask : RunFileExportAsync(vm, language),
            OperatingSystem.IsMacOS(),
            text =>
            {
                if (vm != null) vm.StatusText = text;
            },
            OperatingSystem.IsLinux());

        c.Register(new EditorCommand
        {
            // F11 on Windows and Linux, Control+Cmd+F on a Mac (Lee, 29 Nov 2026)
            Id = "view.fullScreen",
            Title = "_Full Screen",
            MenuPath = "View",
            Group = "2-display",
            Gestures = OperatingSystem.IsMacOS()
                ? new[] { new KeyGesture(InputKey.F, ModifierKeys.Control | primary) }
                : new[] { new KeyGesture(InputKey.F11, ModifierKeys.None) },
            ExecuteAsyncFunc = _ =>
            {
                vm?.ToggleFullScreen();
                return Task.CompletedTask;
            }
        });

        c.Register(new EditorCommand
        {
            Id = "file.exit",
            // Exit on Windows, Quit on Linux and Mac, as each calls it
            Title = OperatingSystem.IsWindows() ? "E_xit" : "_Quit",
            MenuPath = "File",
            Group = "3-exit",
            // Windows: Alt+F4 is handled by the OS (shown only). Linux: Primary+Q. macOS: Cmd+Q (Primary).
            Gestures = OperatingSystem.IsWindows()
                ? new[] { new KeyGesture(InputKey.F4, ModifierKeys.Alt) }
                : new[] { new KeyGesture(InputKey.Q, primary) },
            GestureDisplayOnly = OperatingSystem.IsWindows(),
            ExecuteAsyncFunc = _ =>
            {
                vm?.Exit();
                return Task.CompletedTask;
            }
        });

        c.Register(new EditorCommand
        {
            Id = "edit.mapSettings",
            Title = "_Map Settings...",
            MenuPath = "Edit",
            Group = "4-settings",
            Gestures = new[] { new KeyGesture(InputKey.OemComma, primary | ModifierKeys.Shift) },
            // right-click the empty map for these: a room's or join's menu is about the room or join
            ContextTargets = ContextTargets.Empty,
            ContextOrder = 90, ContextGroup = "9-settings",
            ShowInToolbar = true, ToolbarOrder = 120, ToolbarGroup = "4-tools", IconKey = "IconSettings",
            ExecuteAsyncFunc = Run(() => vm!.ShowMapSettingsAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "edit.mapTheme",
            Title = "Map _Theme...",
            MenuPath = "Edit",
            Group = "4-settings",
            ContextTargets = ContextTargets.Empty,
            ContextOrder = 91, ContextGroup = "9-settings",
            ExecuteAsyncFunc = Run(() => vm!.ShowMapThemeAsync())
        });

        c.Register(new EditorCommand
        {
            Id = "edit.appSettings",
            Title = "_Application Settings...",
            MenuPath = "Edit",
            Group = "4-settings",
            Gestures = new[] { new KeyGesture(InputKey.OemComma, primary) },
            // not on any right-click menu: it's about the app, not the map (Edit menu, or Ctrl+,)
            ExecuteAsyncFunc = Run(() => vm!.ShowAppSettingsAsync())
        });

        // Start and Stop are separate commands (the reference changes one menu item's label). The toolbar button is
        // Start; while a run is active the automap bar's Stop button and the Stop menu item end it.
        c.Register(new EditorCommand
        {
            Id = "project.startAutomap",
            Title = "_Start Automap...",
            MenuPath = "Project/Automap",
            Group = "2-automap/1-run",
            ShowInToolbar = true, ToolbarOrder = 110, ToolbarGroup = "4-tools", IconKey = "IconAutomap",
            CanExecuteFunc = s => !s.Automap.IsRunning,
            ExecuteAsyncFunc = Run(() => vm!.ToggleAutomapAsync())
        });
        c.Register(new EditorCommand
        {
            Id = "project.stopAutomap",
            Title = "Sto_p Automap",
            MenuPath = "Project/Automap",
            Group = "2-automap/1-run",
            CanExecuteFunc = s => s.Automap.IsRunning,
            ExecuteAsyncFunc = Run(() =>
            {
                vm!.StopAutomap();
                return Task.CompletedTask;
            })
        });

        // Quick Find (044/086) and Map Statistics (087): the dialogs come through session.Prompts.
        c.Register(new EditorCommand
        {
            Id = "edit.quickFind",
            Title = "_Quick Find...",
            MenuPath = "Edit",
            Group = "6-find",
            Gestures = new[] { new KeyGesture(InputKey.F, ModifierKeys.Primary) },
            ExecuteAsyncFunc = s => QuickFind.RunAsync(s)
        });
        c.Register(new EditorCommand
        {
            Id = "tools.mapStatistics",
            Title = "Map _Statistics...",
            MenuPath = "Project",
            Group = "3-statistics",
            ExecuteAsyncFunc = s => MapStatisticsCommands.ShowAsync(s, ComputeDimensions(s.Project))
        });
        c.Register(new EditorCommand
        {
            Id = "tools.mapStatisticsExport",
            Title = "_Export Map Statistics...",
            MenuPath = "Project",
            Group = "3-statistics",
            ExecuteAsyncFunc = s => MapStatisticsCommands.ExportAsync(s, ComputeDimensions(s.Project))
        });
        c.Register(new EditorCommand
        {
            Id = "help.online",
            Title = "Online _Help (User Guide)",
            MenuPath = "Help",
            Group = "1-help",
            Gestures = new[] { new KeyGesture(InputKey.F1, ModifierKeys.None) },
            ExecuteAsyncFunc = s => HelpLinks.OpenAsync(s, HelpLinks.UserGuide)
        });
        c.Register(new EditorCommand
        {
            Id = "help.checkUpdates",
            Title = "Check for _Updates...",
            MenuPath = "Help",
            Group = "2-about",
            ExecuteAsyncFunc = s => vm?.Updates?.CheckNowAsync() ?? Task.CompletedTask
        });
        c.Register(new EditorCommand
        {
            Id = "help.about",
            Title = "_About Trizbort...",
            MenuPath = "Help",
            Group = "2-about",
            ExecuteAsyncFunc = Run(() => vm!.ShowAboutAsync())
        });
    }

    private static MapDimensions ComputeDimensions(Project project)
    {
        var with = MinimapTransform.ComputeCanvasBounds(project.Elements, true);
        var without = MinimapTransform.ComputeCanvasBounds(project.Elements);
        return new MapDimensions(with.Width, with.Height, without.Width, without.Height);
    }

    private static Task RunFileExportAsync(MainWindowViewModel vm, ExportLanguage language)
    {
        return language switch
        {
            ExportLanguage.Alan => vm.ExportAlanAsync(),
            ExportLanguage.Adventuron => vm.ExportAdventuronAsync(),
            ExportLanguage.Hugo => vm.ExportHugoAsync(),
            ExportLanguage.Inform6 => vm.ExportInform6Async(),
            ExportLanguage.Inform7 => vm.ExportInform7Async(),
            ExportLanguage.Tads => vm.ExportTadsAsync(),
            ExportLanguage.Quest => vm.ExportQuestAsync(),
            ExportLanguage.Zil => vm.ExportZilAsync(),
            _ => Task.CompletedTask
        };
    }

    private static void RegisterExport(CommandCatalogue c, string id, string title, string group, Func<EditorSession, Task> execute)
    {
        c.Register(new EditorCommand
        {
            Id = id,
            Title = title,
            MenuPath = "File/Export",
            Group = group,
            ExecuteAsyncFunc = execute
        });
    }
}
