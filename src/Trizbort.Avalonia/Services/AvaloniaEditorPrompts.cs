using Trizbort.Avalonia.Localisation;
using Avalonia.Controls;
using Avalonia.Threading;
using Trizbort.Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Trizbort.Automap;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Avalonia.Views.Dialogs;
using Trizbort.Domain.Elements;
using Trizbort.Editor;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Services;

/// <summary>
///     Interactive <see cref="IEditorPrompts" /> that asks the user with modal dialogs. Without an owner
///     window it behaves like <see cref="NonInteractiveEditorPrompts" />.
/// </summary>
public sealed class AvaloniaEditorPrompts(Func<Window?> getOwner, IDialogService? dialogService = null) : IEditorPrompts
{
    private readonly Func<Window?> _getOwner = getOwner;
    private readonly IDialogService? _dialogService = dialogService;

    /// <summary>
    ///     A way already seen leading to one room now leads to another: asks which it is (both are right, the room left
    ///     moves, or it was another room with its name). Automap waits for the answer. Without an owner window, both
    ///     are kept.
    /// </summary>
    public Task<AutomapSameDirectionResult> ChooseSameWayAsync(
        Room from,
        UiText way,
        Room existing,
        string newRoomName,
        CancellationToken token = default)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowSameWayAsync(from, way, existing, newRoomName);
        }

        return Dispatcher.UIThread.InvokeAsync(() => ShowSameWayAsync(from, way, existing, newRoomName));
    }

    private async Task<AutomapSameDirectionResult> ShowSameWayAsync(Room? from, UiText way, Room? existing,
        string newRoomName)
    {
        var owner = _getOwner();
        if (owner == null)
        {
            return AutomapSameDirectionResult.SamePlace;
        }

        var viewModel = new AutomapSameWayViewModel(from?.Name, Strings.Format(way), existing?.Name, newRoomName);
        var dialog = new AutomapSameWayDialog { DataContext = viewModel };
        await dialog.ShowDialog(owner);
        return viewModel.Result;
    }

    /// <summary>Opens the properties dialog for the element (room, label or connection). Returns true when accepted.</summary>
    public Task<bool> EditElementAsync(Element element, CancellationToken token = default)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowElementPropertiesAsync(element);
        }

        return Dispatcher.UIThread.InvokeAsync(() => ShowElementPropertiesAsync(element));
    }

    public Task<bool> EditRoomsAsync(IReadOnlyList<Room> rooms, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            var service = _dialogService ?? App.Services?.GetService<IDialogService>();
            return owner != null && service != null && await service.ShowRoomsPropertiesAsync(owner, rooms);
        });
    }

    private async Task<bool> ShowElementPropertiesAsync(Element element)
    {
        var owner = _getOwner();
        var service = _dialogService ?? App.Services?.GetService<IDialogService>();
        if (owner == null || service == null)
        {
            return false;
        }

        return await service.ShowElementPropertiesAsync(owner, element);
    }

    /// <summary>Shows a message box and completes when it is dismissed.</summary>
    public Task ShowMessageAsync(UiText title, UiText message, CancellationToken token = default)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowMessageCoreAsync(Strings.Format(title), Strings.Format(message));
        }

        return Dispatcher.UIThread.InvokeAsync(() => ShowMessageCoreAsync(Strings.Format(title), Strings.Format(message)));
    }

    private async Task ShowMessageCoreAsync(string title, string message)
    {
        var service = _dialogService ?? App.Services?.GetService<IDialogService>();
        if (service == null)
        {
            return;
        }

        await service.ShowMessageAsync(_getOwner(), title, message);
    }

    public Task<RoomDisambiguation> DisambiguateRoomAsync(
        string transcriptLine,
        string roomDescription,
        IReadOnlyList<Room> candidates,
        CancellationToken token = default)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowDisambiguationAsync(transcriptLine, roomDescription, candidates);
        }

        return Dispatcher.UIThread.InvokeAsync(
            () => ShowDisambiguationAsync(transcriptLine, roomDescription, candidates));
    }

    private async Task<RoomDisambiguation> ShowDisambiguationAsync(
        string transcriptLine,
        string roomDescription,
        IReadOnlyList<Room> candidates)
    {
        var owner = _getOwner();
        if (owner == null)
        {
            return await NonInteractiveEditorPrompts.Instance.DisambiguateRoomAsync(
                transcriptLine, roomDescription, candidates);
        }

        var trackingOnly = global::Trizbort.Automap.Automap.Instance.Suspended;
        var viewModel = new DisambiguateRoomsViewModel(transcriptLine, roomDescription, candidates, trackingOnly);
        var pickedOnMap = false;
        Action<Room>? onMapPick = null;
        // the room picked is shown on the map behind the dialog, with the rooms around it; the view and selection
        // go back as they were afterwards
        var session = App.Services?.GetService<ICommandService>()?.Session;
        var origin = session?.Viewport.TargetOrigin;
        var selection = session?.Selection.Items.ToList();
        if (session != null)
        {
            var newRoomName = candidates.FirstOrDefault()?.Name ?? transcriptLine;
            // a room clicked on the map behind the dialog is picked in the list too (the map is only for looking at,
            // so the click doesn't select it there itself)
            onMapPick = picked =>
            {
                if (viewModel.Selected?.Room == picked) return;
                pickedOnMap = true;
                try
                {
                    viewModel.PickFromMap(picked);
                }
                finally
                {
                    pickedOnMap = false;
                }
            };
            viewModel.Preview = room =>
            {
                // picked on the map: it's in view already; it's selected, as one picked in the list is
                if (pickedOnMap)
                {
                    MapCanvasControl.GhostRoom = null;
                    if (room != null && session.Project.Elements.Contains(room))
                        session.Selection.Set(new List<Element> { room });
                    session.Invalidate(EditorChange.Adorners);
                    return;
                }
                Trizbort.Domain.Misc.Vector centre;
                if (room == null)
                {
                    // a new room: shown faintly where automap would put it (else the room the player came from).
                    // Tracking only, nothing is added, so there's no outline
                    Trizbort.Domain.Misc.Rect? where = null;
                    try
                    {
                        if (!trackingOnly) where = global::Trizbort.Automap.Automap.Instance.NewRoomPreview();
                    }
                    catch (Exception)
                    {
                        // no preview, but the question still works
                    }

                    MapCanvasControl.GhostRoom = where is { } ghost ? (ghost, newRoomName) : null;
                    session.Selection.Set(new List<Element>());
                    var from = global::Trizbort.Automap.Automap.Instance.CurrentRoom;
                    if (where == null && (from == null || !session.Project.Elements.Contains(from)))
                    {
                        session.Invalidate(EditorChange.Adorners);
                        return;
                    }

                    centre = where?.Center ?? from!.InnerBounds.Center;
                }
                else
                {
                    MapCanvasControl.GhostRoom = null;
                    if (!session.Project.Elements.Contains(room)) return;
                    session.Selection.Set(new List<Element> { room });
                    centre = room.InnerBounds.Center;
                }

                // left of the middle, clear of the dialog on the right
                var visible = session.Viewport.VisibleWorldBounds;
                session.Viewport.GlideTo(new Trizbort.Domain.Misc.Vector(centre.X + visible.Width / 5, centre.Y));
                session.Invalidate(EditorChange.Adorners);
            };
            // nothing picked yet (several rooms): nothing shown until one is
            if (viewModel.Selected != null) viewModel.Preview(viewModel.Selected.Room);
        }

        var dialog = new DisambiguateRoomsDialog { DataContext = viewModel };
        if (session != null)
        {
            // on the right of the window, so the map shows the room picked
            var scale = owner.RenderScaling;
            dialog.WindowStartupLocation = WindowStartupLocation.Manual;
            dialog.Position = new global::Avalonia.PixelPoint(
                owner.Position.X + Math.Max(0, (int)((owner.Bounds.Width - dialog.Width - 24) * scale)),
                owner.Position.Y + (int)(80 * scale));
        }
        Action? unlock = null;
        try
        {
            if (session != null)
            {
                // not modal: the map behind can be looked around while deciding (but not changed); the menus,
                // toolbar, automap panel and shortcuts are off until the question is answered
                MapCanvasControl.ViewOnly = true;
                unlock = LockAllButTheMap(owner);
                if (onMapPick != null) MapCanvasControl.RoomPicked += onMapPick;
                var closed = new TaskCompletionSource();
                dialog.Closed += (_, _) => closed.TrySetResult();
                dialog.Show(owner);
                await closed.Task;
            }
            else
            {
                await dialog.ShowDialog(owner);
            }
        }
        finally
        {
            unlock?.Invoke();
            if (onMapPick != null) MapCanvasControl.RoomPicked -= onMapPick;
            MapCanvasControl.ViewOnly = false;
            MapCanvasControl.GhostRoom = null;
            // the outline of a new room goes as the dialog does, not at the next click on the map
            session?.Invalidate(EditorChange.Adorners);
            if (session != null && origin != null)
            {
                session.Selection.Set(selection!.Where(element => session.Project.Elements.Contains(element)).ToList());
                // the room the user said they're in: the view stays on it, and automap goes there (where you are moves
                // to it as the answer is mapped); cancelled, the view goes back as it was
                var chosen = viewModel.Result.Chosen;
                if (chosen != null && session.Project.Elements.Contains(chosen))
                    session.KeepInMiddle(chosen);
                else if (!viewModel.Result.NewRoom)
                    session.Viewport.GlideTo(origin.Value);
            }
        }

        return viewModel.Result;
    }

    /// <summary>
    ///     Turns off everything in <paramref name="owner" /> but the map: the menu, the toolbar, the automap panel
    ///     (unless <paramref name="keepAutomapPanel" />: while playing to the end, its Pause still works) and the
    ///     window's shortcuts. Returns how to turn them back on as they were.
    /// </summary>
    internal static Action LockAllButTheMap(Window owner, bool keepAutomapPanel = false)
    {
        var controls = new List<Control>();
        if (owner.FindControl<Control>("MainMenu") is { } menu) controls.Add(menu);
        if (owner.FindControl<Control>("Toolbar") is { } toolbar) controls.Add(toolbar);
        if (!keepAutomapPanel)
            controls.AddRange(global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(owner).OfType<AutomapPanel>());
        var wasEnabled = controls.Select(control => control.IsEnabled).ToList();
        foreach (var control in controls) control.IsEnabled = false;
        var keys = owner.KeyBindings.ToList();
        owner.KeyBindings.Clear();
        return () =>
        {
            for (var index = 0; index < controls.Count; index++) controls[index].IsEnabled = wasEnabled[index];
            foreach (var binding in keys) owner.KeyBindings.Add(binding);
        };
    }

    /// <summary>Split Room...: which joins go to the new room, and where the player is. Without a window, the suggestion.</summary>
    public Task<RoomSplitChoice> ChooseRoomSplitAsync(Room room, string newName, IReadOnlyList<Connection> joins,
        IReadOnlyCollection<Connection> ticked, RoomSplitWhere? where, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return new RoomSplitChoice(ticked.ToList(), where ?? RoomSplitWhere.Neither);
            }

            var viewModel = new SplitRoomViewModel(room, newName, joins, ticked, where);
            var dialog = new SplitRoomDialog { DataContext = viewModel };
            await dialog.ShowDialog(owner);
            return viewModel.Result!;
        });
    }

    /// <summary>
    ///     Move to a New Area: which branches of the map go too. The rooms that would move are highlighted on the map
    ///     behind the dialog, zoomed out to show them all; the map can be looked around but not changed meanwhile. The
    ///     view and selection go back as they were afterwards. Without a window, all of them.
    /// </summary>
    public Task<IReadOnlyList<AreaBranch>> ChooseAreaBranchesAsync(UiText title, IReadOnlyList<Room> moving,
        IReadOnlyList<AreaBranch> branches, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null) return branches;

            var viewModel = new AreaBranchesViewModel(Strings.Format(title), moving, branches);
            var dialog = new AreaBranchesDialog { DataContext = viewModel };
            var session = App.Services?.GetService<ICommandService>()?.Session;
            if (session == null)
            {
                await dialog.ShowDialog(owner);
                return viewModel.Result!;
            }

            var origin = session.Viewport.TargetOrigin;
            var zoom = session.Viewport.ZoomFactor;
            var selection = session.Selection.Items.ToList();
            viewModel.Preview = rooms =>
            {
                var shown = rooms.Where(session.Project.Elements.Contains).Cast<Element>().ToList();
                session.Selection.Set(shown);
                if (shown.Count > 0)
                {
                    // zoomed out (never in) to show them all, left of the dialog on the right
                    session.Viewport.FitToMap(shown);
                    var fitted = Math.Min(session.Viewport.ZoomFactor, zoom);
                    var centre = session.Viewport.Origin;
                    session.Viewport.SetView(centre, fitted);
                    var visible = session.Viewport.VisibleWorldBounds;
                    session.Viewport.SetView(new Trizbort.Domain.Misc.Vector(centre.X + visible.Width / 6, centre.Y), fitted);
                }

                session.Invalidate(EditorChange.Adorners);
            };
            viewModel.Preview(viewModel.RoomsToMove());

            var scale = owner.RenderScaling;
            dialog.WindowStartupLocation = WindowStartupLocation.Manual;
            dialog.Position = new global::Avalonia.PixelPoint(
                owner.Position.X + Math.Max(0, (int)((owner.Bounds.Width - dialog.Width - 24) * scale)),
                owner.Position.Y + (int)(80 * scale));

            MapCanvasControl.ViewOnly = true;
            var unlock = LockAllButTheMap(owner);
            try
            {
                var closed = new TaskCompletionSource();
                dialog.Closed += (_, _) => closed.TrySetResult();
                dialog.Show(owner);
                await closed.Task;
            }
            finally
            {
                unlock();
                MapCanvasControl.ViewOnly = false;
                session.Selection.Set(selection.Where(element => session.Project.Elements.Contains(element)).ToList());
                session.Viewport.SetView(origin, zoom);
            }

            return viewModel.Result!;
        });
    }

    /// <summary>What moved it?: which command moved a room that moves. Without a window, the suggestion.</summary>
    public Task<WhatMovedItChoice> ChooseWhatMovedItAsync(Room room, string comeOutIn, IReadOnlyList<DoneInRoom> done,
        int suggested, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return suggested >= 0 && suggested < done.Count
                    ? new WhatMovedItChoice(done[suggested].Label)
                    : WhatMovedItChoice.Itself;
            }

            var viewModel = new WhatMovedItViewModel(room.Name, comeOutIn, done, suggested);
            var dialog = new WhatMovedItDialog { DataContext = viewModel };
            await dialog.ShowDialog(owner);
            return viewModel.Result!;
        });
    }

    /// <summary>Tidy Map...: asks which rooms and which way. Without an owner window, takes the suggestion.</summary>
    public Task<TidyChoice?> ChooseTidyAsync(TidyChoice suggested, int selectedRooms, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return (TidyChoice?)suggested;
            }

            var dialog = new TidyMapDialog();
            dialog.Configure(suggested, selectedRooms);
            return await dialog.ShowDialog<TidyChoice?>(owner);
        });
    }

    /// <summary>
    ///     Runs the work on a background thread. If it takes more than a moment, shows a progress dialog whose Cancel
    ///     cancels it; the app stays responsive (repaints, the dialog moves) while it runs.
    /// </summary>
    public Task<T> RunWithProgressAsync<T>(
        UiText title, UiText message, int expectedMs, Func<CancellationToken, T> work, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            var task = Task.Run(() => work(cancel.Token), CancellationToken.None);
            var owner = _getOwner();
            // quick work finishes without a dialog flashing up
            if (owner == null || await Task.WhenAny(task, Task.Delay(ProgressDelayMs)) == task)
            {
                return await task;
            }

            var dialog = new ProgressDialog();
            dialog.Configure(Strings.Format(title), Strings.Format(message), expectedMs);
            dialog.Cancelled += (_, _) => cancel.Cancel();
            var shown = dialog.ShowDialog(owner);
            T result;
            try
            {
                result = await task;
            }
            finally
            {
                if (!cancel.IsCancellationRequested)
                {
                    dialog.Finish();
                }

                await shown;
            }

            return cancel.IsCancellationRequested ? default! : result;
        });
    }

    /// <summary>How long work may take before the progress dialog appears.</summary>
    public const int ProgressDelayMs = 250;

    public Task<string?> QuickFindAsync(IReadOnlyList<string> suggestions, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return null;
            }

            var dialog = new QuickFindDialog();
            dialog.SetSuggestions(suggestions);
            return await dialog.ShowDialog<string?>(owner);
        });
    }

    public Task<string?> PromptUrlAsync(UiText title, UiText label, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return null;
            }

            var dialog = new OpenUrlDialog { Title = Strings.Format(title) };
            return await dialog.ShowDialog<string?>(owner);
        });
    }

    public Task<bool> ConfirmAsync(UiText message, UiText title, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var service = _dialogService ?? App.Services?.GetService<IDialogService>();
            return service != null && await service.ShowConfirmationAsync(_getOwner(), Strings.Format(title), Strings.Format(message));
        });
    }

    public Task ShowTextReportAsync(UiText title, string text, CancellationToken token = default)
    {
        return OnUiThreadAsync<object?>(async () =>
        {
            var owner = _getOwner();
            if (owner != null)
            {
                var window = new MapStatisticsWindow { Title = Strings.Format(title), ReportText = text };
                await window.ShowDialog(owner);
            }

            return null;
        });
    }

    public Task<string?> PickSaveFileAsync(UiText title, string suggestedPath, string extension, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            var owner = _getOwner();
            if (owner == null)
            {
                return null;
            }

            var options = new global::Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = Strings.Format(title),
                DefaultExtension = extension.TrimStart('.'),
                SuggestedFileName = Path.GetFileName(suggestedPath),
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new global::Avalonia.Platform.Storage.FilePickerFileType(Strings.Get("prompts.logFiles", "Log files")) { Patterns = ["*" + extension] },
                    global::Avalonia.Platform.Storage.FilePickerFileTypes.All
                ]
            };
            var folder = Path.GetDirectoryName(suggestedPath);
            if (!string.IsNullOrEmpty(folder))
            {
                options.SuggestedStartLocation = await owner.StorageProvider.TryGetFolderFromPathAsync(new Uri(Path.GetFullPath(folder)));
            }

            var file = await owner.StorageProvider.SaveFilePickerAsync(options);
            if (file == null)
            {
                return null;
            }

            var chosen = file.Path.LocalPath;
            var guardService = _dialogService ?? App.Services?.GetService<IDialogService>();
            return await OverwriteGuard.ConfirmAsync(guardService, owner, chosen) ? chosen : null;
        });
    }

    public Task MessageAsync(UiText message, UiText title, CancellationToken token = default)
    {
        return OnUiThreadAsync<object?>(async () =>
        {
            var service = _dialogService ?? App.Services?.GetService<IDialogService>();
            if (service != null)
            {
                await service.ShowMessageAsync(_getOwner(), Strings.Format(title), Strings.Format(message));
            }

            return null;
        });
    }

    public Task<bool> OpenUriAsync(string uri, CancellationToken token = default)
    {
        return OnUiThreadAsync(async () =>
        {
            try
            {
                var launcher = _getOwner()?.Launcher;
                return launcher != null && await launcher.LaunchUriAsync(new Uri(uri));
            }
            catch (Exception)
            {
                return false;
            }
        });
    }

    private static Task<T> OnUiThreadAsync<T>(Func<Task<T>> action)
    {
        return Dispatcher.UIThread.CheckAccess() ? action() : Dispatcher.UIThread.InvokeAsync(action);
    }

    public Task<string?> ChooseRegionAsync(
        IReadOnlyList<string> regions,
        string current,
        CancellationToken token = default)
    {
        var owner = _getOwner();
        if (owner == null)
        {
            return Task.FromResult<string?>(null);
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            return ShowRegionPickerAsync(owner, regions, current);
        }

        return Dispatcher.UIThread.InvokeAsync(() => ShowRegionPickerAsync(owner, regions, current));
    }

    public Task<NewRegionChoice?> AddRegionAsync(CancellationToken token = default)
    {
        var owner = _getOwner();
        if (owner == null || _dialogService == null)
        {
            return Task.FromResult<NewRegionChoice?>(null);
        }

        return OnUiThreadAsync(() => _dialogService.ShowNewRegionAsync(owner));
    }

    private static async Task<string?> ShowRegionPickerAsync(Window owner, IReadOnlyList<string> regions, string current)
    {
        // shown as people know them ("No Region"); chosen by the name in the file
        var names = regions.ToList();
        var shown = names.Select(name => Strings.Format(Region.DisplayName(name))).ToList();
        var at = names.FindIndex(n => string.Equals(n, string.IsNullOrEmpty(current) ? Region.DefaultRegion : current,
            StringComparison.OrdinalIgnoreCase));
        var list = new ListBox { ItemsSource = shown, SelectedIndex = at, MinHeight = 160 };
        var ok = new Button { Content = "_OK", IsDefault = true, MinWidth = 80 };
        var cancel = new Button { Content = "_Cancel", IsCancel = true, MinWidth = 80 };
        // Lee, 24 Nov 2026: a new region for these rooms, made in Map Settings
        var add = new Button { Content = Strings.Get("prompts.newRegion", "_New Region..."), Name = "NewRegionButton" };
        var buttons = new DockPanel { Children = { add } };
        var right = new StackPanel
        {
            Orientation = global::Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 8,
            Children = { ok, cancel }
        };
        buttons.Children.Add(right);
        var panel = new DockPanel { Margin = new global::Avalonia.Thickness(12), LastChildFill = true };
        DockPanel.SetDock(buttons, global::Avalonia.Controls.Dock.Bottom);
        buttons.Margin = new global::Avalonia.Thickness(0, 12, 0, 0);
        panel.Children.Add(buttons);
        panel.Children.Add(list);

        var dialog = new Window
        {
            Title = Strings.Get("prompts.changeRegion", "Change Region"),
            Width = 320,
            Height = 320,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        };
        DialogFocus.Prepare(dialog);
        string? Chosen() => list.SelectedIndex >= 0 ? names[list.SelectedIndex] : null;
        ok.Click += (_, _) => dialog.Close(Chosen());
        cancel.Click += (_, _) => dialog.Close(null);
        add.Click += (_, _) => dialog.Close(NewRegionChoice.Chosen);
        list.DoubleTapped += (_, _) =>
        {
            if (Chosen() is { } name)
            {
                dialog.Close(name);
            }
        };
        return await dialog.ShowDialog<string?>(owner);
    }
}
