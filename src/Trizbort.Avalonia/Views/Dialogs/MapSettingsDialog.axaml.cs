using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

public partial class MapSettingsDialog : Window
{
    public MapSettingsDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MapSettingsViewModel vm && !vm.Validate())
        {
            if (vm.HasRegionErrors)
            {
                // Show the Regions tab and focus the offending name, as the reference does.
                var regionTabs = this.FindControl<TabControl>("Tabs");
                if (regionTabs != null) regionTabs.SelectedIndex = MapSettingsViewModel.RegionsTab;
                var nameBox = this.FindControl<TextBox>("RegionNameBox");
                nameBox?.Focus();
                nameBox?.SelectAll();
                return;
            }

            // Show the tab holding the default room text (Rooms & Editing) and focus the field, as the reference does.
            var tabs = this.FindControl<TabControl>("Tabs");
            if (tabs != null) tabs.SelectedIndex = 2;
            var box = this.FindControl<TextBox>("DefaultRoomNameBox");
            box?.Focus();
            box?.SelectAll();
            return;
        }

        SaveLastTab();
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        SaveLastTab();
        Close(false);
    }

    // ---- the Room properties tab

    private RoomMarksViewModel? Marks => (DataContext as MapSettingsViewModel)?.RoomMarks;

    private void OnPropertyTileClick(object? sender, RoutedEventArgs e)
    {
        if (Marks is { } marks && sender is Control { Tag: int index }) marks.SelectedPropertyIndex = index;
    }

    private void OnAddPropertyClick(object? sender, RoutedEventArgs e)
    {
        if (Marks is not { } marks) return;
        marks.AddProperty();
        Dispatcher.UIThread.Post(() =>
        {
            PropertyNameBox.Focus();
            PropertyNameBox.SelectAll();
        }, DispatcherPriority.Background);
    }

    private void OnDeletePropertyClick(object? sender, RoutedEventArgs e) => Marks?.DeleteProperty();
    private void OnMarkSmallerClick(object? sender, RoutedEventArgs e) => Marks?.MarkSmaller();
    private void OnMarkLargerClick(object? sender, RoutedEventArgs e) => Marks?.MarkLarger();

    private void SaveLastTab()
    {
        if (DataContext is MapSettingsViewModel vm) vm.SaveLastTab();
    }
}
