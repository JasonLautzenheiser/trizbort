using Trizbort.Avalonia.Localisation;
using Avalonia.Controls;
using Avalonia.Threading;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Domain.Watchers;
using Trizbort.Editor;

namespace Trizbort.Avalonia.Services;

/// <summary>
///   Connects Core's <see cref="TrizbortFileWatcher" /> to the Avalonia UI: prompts when the open map
///   changes on disk and reloads it (issue I-003).
/// </summary>
public static class FileWatcherWiring
{
    public static string ReloadMessage => Strings.Get("fileWatcher.reload", "The map was modified by another program. Reload it?");
    public static string ReloadDirtyMessage => Strings.Get("fileWatcher.reloadLosingChanges", "The map was modified by another program. Reload it? Unsaved changes will be lost.");

    public static void Wire(IDialogService dialogService, Func<Window?> getOwner, Action? afterReload = null,
        EditorSession? session = null)
    {
        TrizbortFileWatcher.UIThreadInvoker = action => Dispatcher.UIThread.Post(action);
        TrizbortFileWatcher.ConfirmReloadPromptAsync = dirty =>
            dialogService.ShowConfirmationAsync(getOwner(), AppInfo.ProductName, dirty ? ReloadDirtyMessage : ReloadMessage);
        Project.MapReloader = path =>
        {
            Reload(path, dialogService, getOwner, session);
            afterReload?.Invoke();
        };
    }

    /// <summary>Loads <paramref name="path" /> without the unsaved-changes prompt and makes it the current project.</summary>
    internal static bool Reload(string path, IDialogService dialogService, Func<Window?> getOwner,
        EditorSession? session = null)
    {
        try
        {
            var project = new Project();
            var loader = new MapLoader(project);
            if (!loader.LoadMap(path)) return false;
            project.FileName = path;
            Project.Current = project;
            session?.OnMapLoaded();
            return true;
        }
        catch (Exception ex)
        {
            _ = dialogService.ShowMessageAsync(getOwner(), Strings.Get("fileWatcher.reloadMapError", "Reload Map Error"),
                Strings.Text("fileWatcher.errorReloadingMapFile", "Error reloading map file '{0}':\n{1}", Path.GetFileName(path), ex.Message));
            return false;
        }
    }
}
