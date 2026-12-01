using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Views.Dialogs;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Tests;

[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class MapThemeViewModelTests
{
    private Project? _previousProject;

    [SetUp]
    public void SetUp()
    {
        _previousProject = Project.Current;
        Project.Current = new Project();
        Settings.Reset();
        _folder = Path.Combine(Path.GetTempPath(), "trizbort-themes-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
        Settings.Reset();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private string _folder = string.Empty;

    private MapThemeViewModel NewViewModel()
    {
        var vm = new MapThemeViewModel { Library = new ThemeLibrary(_folder) };
        vm.Initialize();
        return vm;
    }

    private static string Classic => MapTheme.BuiltInThemes()[0].Name;

    [AvaloniaTest]
    public void Initialize_SelectsTheThemeTheMapMatches_WithNoCustomRow()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);

        var vm = NewViewModel();

        vm.Themes.ShouldAllBe(entry => entry.Group == ThemeGroup.BuiltIn);
        vm.SelectedEntry!.Name.ShouldBe(Classic);
        vm.IsReadOnly.ShouldBeTrue();
        vm.Designer!.IsEditable.ShouldBeFalse();
        vm.Themes.Count(entry => entry.ShowsHeading).ShouldBe(1);
    }

    [AvaloniaTest]
    public void AChangedMap_IsListedFirstAsCustom_AndStaysListed()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);
        Settings.LineWidth = 7;

        var vm = NewViewModel();

        var custom = vm.Themes[0];
        custom.Group.ShouldBe(ThemeGroup.Custom);
        custom.Name.ShouldBe(MapThemeViewModel.CustomName);
        custom.ShowsHeading.ShouldBeFalse();
        vm.SelectedEntry.ShouldBeSameAs(custom);
        vm.Designer!.IsEditable.ShouldBeTrue();

        vm.SelectedEntry = vm.Themes.First(e => e.Name == "Parchment");
        vm.SelectedEntry = custom;
        vm.Themes.ShouldContain(custom);
        vm.SelectedTheme!.LineWidth.ShouldBe(7);
    }

    [AvaloniaTest]
    public void BuiltInThemes_CantBeChanged_ButADuplicateCan()
    {
        var vm = NewViewModel();
        var parchment = vm.Themes.First(e => e.Name == "Parchment");
        vm.SelectedEntry = parchment;
        var width = parchment.Theme.LineWidth;

        vm.Designer!.Thicker();
        parchment.Theme.LineWidth.ShouldBe(width);
        parchment.IsChanged.ShouldBeFalse();

        var copy = vm.Duplicate(parchment);
        copy.Name.ShouldBe("Parchment copy");
        copy.IsMine.ShouldBeTrue();
        vm.SelectedEntry.ShouldBeSameAs(copy);
        vm.Designer!.IsEditable.ShouldBeTrue();
        vm.Designer.Thicker();
        copy.Theme.LineWidth.ShouldBe(width + 0.5f);
        copy.IsChanged.ShouldBeTrue();
        vm.HasChanges.ShouldBeTrue();
    }

    [AvaloniaTest]
    public void ChangesToMyThemes_AreSavedOnlyWhenKept()
    {
        var vm = NewViewModel();
        var copy = vm.Duplicate(vm.Themes.First(e => e.Name == "Parchment"));
        copy.Name = "Coast";
        vm.Designer!.Thicker();

        NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe("Parchment copy");

        vm.SaveChangedThemes();
        var reopened = NewViewModel().Themes.Single(e => e.IsMine);
        reopened.Name.ShouldBe("Coast");
        reopened.Theme.LineWidth.ShouldBe(copy.Theme.LineWidth);
    }

    [AvaloniaTest]
    public void SameLook_IgnoresNameAndRestoresIt()
    {
        var a = MapTheme.Capture("one");
        var b = MapTheme.Capture("two");

        MapTheme.SameLook(a, b).ShouldBeTrue();
        a.Name.ShouldBe("one");
        b.Name.ShouldBe("two");
    }

    [AvaloniaTest]
    public void ImportTheme_StaysInMyThemes_OnTheNextOpening()
    {
        var file = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            MapTheme.BuiltInThemes()[1].Save(file);
            var vm = NewViewModel();

            var entry = vm.ImportTheme(file);

            entry.IsMine.ShouldBeTrue();
            vm.SelectedEntry.ShouldBeSameAs(entry);
            entry.ShowsHeading.ShouldBeTrue();
            File.Delete(file);
            NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe(MapTheme.BuiltInThemes()[1].Name);
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
        }
    }

    [AvaloniaTest]
    public void ExportAndDelete()
    {
        var vm = NewViewModel();
        var copy = vm.Duplicate(vm.Themes.First(e => e.Name == "Dark"));
        vm.Designer!.Thicker();
        var path = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            MapThemeViewModel.ExportTheme(copy, path);
            MapTheme.Load(path).LineWidth.ShouldBe(copy.Theme.LineWidth);

            vm.DeleteTheme(copy);
            vm.Themes.ShouldNotContain(copy);
            NewViewModel().Themes.ShouldNotContain(e => e.IsMine);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    /// <summary>
    ///   Lee, 29 Nov 2026: the objects' toolbar sat on top of the objects, so he couldn't see them change. Whatever part
    ///   of the sample is chosen, its toolbar is put where it doesn't cover it.
    /// </summary>
    [AvaloniaTest]
    public void TheToolbar_DoesntCoverThePartItEdits()
    {
        var vm = NewViewModel();
        vm.SelectedEntry = vm.Duplicate(vm.Themes.First(entry => entry.Name == Classic));
        UseFluentTheme();
        var dialog = new MapThemeDialog { DataContext = vm, Width = 1120, Height = 740 };
        dialog.Show();
        try
        {
            var sample = dialog.FindControl<MapThemePreview>("Sample")!;
            var toolbar = dialog.FindControl<Border>("Toolbar")!;
            var overlay = dialog.FindControl<Canvas>("Overlay")!;
            foreach (var part in new[]
                     {
                         ThemeSampleElement.Objects, ThemeSampleElement.RoomName, ThemeSampleElement.Subtitle,
                         ThemeSampleElement.Room, ThemeSampleElement.Join, ThemeSampleElement.DarkCorner
                     })
            {
                vm.Designer!.Selected = part;
                for (var i = 0; i < 3; i++)
                {
                    Dispatcher.UIThread.RunJobs();
                    dialog.UpdateLayout();
                    // drawn, so the parts' places are known
                    dialog.CaptureRenderedFrame()?.Dispose();
                }

                sample.PartsOf(part).ShouldNotBeEmpty($"{part} is drawn");

                var origin = sample.TranslatePoint(new Point(0, 0), overlay) ?? default;
                var at = new Rect(Canvas.GetLeft(toolbar), Canvas.GetTop(toolbar), toolbar.Bounds.Width, toolbar.Bounds.Height);
                foreach (var drawn in sample.PartsOf(part))
                {
                    var bounds = drawn.Translate(new Vector(origin.X, origin.Y));
                    at.Intersects(bounds).ShouldBeFalse($"{part}: the toolbar at {at} covers it at {bounds}");
                }
            }
        }
        finally
        {
            dialog.Close();
        }
    }

    /// <summary>
    ///   Lee, 29 Nov 2026: dragging the object list jumped about, a list left of the Lighthouse was cut off, and he
    ///   couldn't put it below the bottom right corner. Each spot is shown whole, and holding the list where a spot
    ///   puts it chooses that spot.
    /// </summary>
    [AvaloniaTest]
    public void EverySpotForTheObjectList_IsShownWhole_AndChosenByHoldingTheListThere()
    {
        var vm = NewViewModel();
        vm.SelectedEntry = vm.Duplicate(vm.Themes.First(entry => entry.Name == Classic));
        UseFluentTheme();
        var dialog = new MapThemeDialog { DataContext = vm, Width = 1120, Height = 740 };
        dialog.Show();
        try
        {
            var sample = dialog.FindControl<MapThemePreview>("Sample")!;
            // the twelve beside the room and three inside (Lee, 30 Nov 2026)
            var spots = Trizbort.Domain.Elements.ObjectListPlacement.AllSpots.ToList();
            spots.Count.ShouldBe(15);
            foreach (var spot in spots)
            {
                vm.Designer!.PlaceObjects(spot.Side, spot.Inside, 8);
                for (var i = 0; i < 2; i++)
                {
                    Dispatcher.UIThread.RunJobs();
                    dialog.UpdateLayout();
                    dialog.CaptureRenderedFrame()?.Dispose();
                }

                var list = sample.PartsOf(ThemeSampleElement.Objects).Single();
                new Rect(sample.Bounds.Size).Contains(list).ShouldBeTrue($"{spot}: the list at {list} is cut off");
                sample.ObjectSpotFor(list).ShouldBe(spot);
            }
        }
        finally
        {
            dialog.Close();
        }
    }

    /// <summary>Lee, 30 Nov 2026: your themes come first, then the built-in ones.</summary>
    [AvaloniaTest]
    public void MyThemes_ComeBeforeTheBuiltInOnes()
    {
        var vm = NewViewModel();
        vm.Duplicate(vm.Themes.First(entry => entry.Name == Classic));
        vm.Duplicate(vm.Themes.First(entry => entry.Name == Classic));

        var groups = vm.Themes.Where(entry => !entry.IsCustom).Select(entry => entry.IsMine).ToList();
        groups.ShouldBe(groups.OrderByDescending(mine => mine).ToList());
        vm.Themes.Count(entry => entry.IsMine).ShouldBe(2);

        var reopened = NewViewModel();
        var order = reopened.Themes.Where(entry => !entry.IsCustom).Select(entry => entry.IsMine).ToList();
        order.ShouldBe(order.OrderByDescending(mine => mine).ToList());
    }

    /// <summary>
    ///   Lee, 30 Nov 2026: on a Linux tiling desktop the window was a quarter of the screen and its buttons were out of
    ///   reach. At its smallest the dialog still shows Apply Theme and Cancel.
    /// </summary>
    [AvaloniaTest]
    public void AtItsSmallest_TheButtonsAreInReach()
    {
        var vm = NewViewModel();
        UseFluentTheme();
        var dialog = new MapThemeDialog { DataContext = vm };
        dialog.Width = dialog.MinWidth;
        dialog.Height = dialog.MinHeight;
        dialog.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            dialog.UpdateLayout();
            var buttons = global::Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(dialog).OfType<Button>()
                .Where(b => b.Content is string text && (text.Contains("Apply Theme") || text.Contains("Cancel"))).ToList();
            buttons.Count.ShouldBe(2);
            foreach (var button in buttons)
            {
                var at = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), dialog)!.Value;
                at.X.ShouldBeLessThanOrEqualTo(dialog.Width, $"{button.Content} is off the right");
                at.Y.ShouldBeLessThanOrEqualTo(dialog.Height, $"{button.Content} is off the bottom");
            }
        }
        finally
        {
            dialog.Close();
        }
    }

    /// <summary>
    ///   Lee, 29 Nov 2026: the room's name and border are every room's, so the Cellar's choose them as the Lighthouse's
    ///   do, and both are outlined.
    /// </summary>
    [AvaloniaTest]
    public void TheCellarsNameAndBorder_ChooseTheRoomsNameAndBorder()
    {
        var vm = NewViewModel();
        vm.SelectedEntry = vm.Themes.First(entry => entry.Name == Classic);
        UseFluentTheme();
        var dialog = new MapThemeDialog { DataContext = vm, Width = 1120, Height = 740 };
        dialog.Show();
        try
        {
            for (var i = 0; i < 3; i++)
            {
                Dispatcher.UIThread.RunJobs();
                dialog.UpdateLayout();
                dialog.CaptureRenderedFrame()?.Dispose();
            }

            var sample = dialog.FindControl<MapThemePreview>("Sample")!;
            foreach (var part in new[] { ThemeSampleElement.RoomName, ThemeSampleElement.Room })
            {
                var drawn = sample.PartsOf(part);
                drawn.Count.ShouldBe(2, $"{part}: the Lighthouse's and the Cellar's");
                // the middle of the Cellar's name; for the border, its left edge, clear of the name and the dark corner
                var cellar = drawn[1];
                var point = part == ThemeSampleElement.Room ? new Point(cellar.X + 4, cellar.Bottom - 6) : cellar.Center;
                sample.HitTest(point).ShouldBe(part);
            }

            // Lee, 30 Nov 2026: a key says what the Cellar's marks mean, and clicking it chooses the marks
            var marks = sample.PartsOf(ThemeSampleElement.DarkCorner);
            marks.Count.ShouldBe(2, "the dark corner and the key");
            sample.HitTest(marks[1].Center).ShouldBe(ThemeSampleElement.DarkCorner);
        }
        finally
        {
            dialog.Close();
        }
    }

    /// <summary>The app's look, so the dialog's tabs show their pages.</summary>
    private static void UseFluentTheme()
    {
        var app = Application.Current!;
        if (!app.Styles.OfType<global::Avalonia.Themes.Fluent.FluentTheme>().Any())
            app.Styles.Add(new global::Avalonia.Themes.Fluent.FluentTheme());
    }
}
