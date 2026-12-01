using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Tests;

/// <summary>
///   Lee, 30 Nov 2026: room properties belong to the map, so they're added and marked in Map Settings, not in a theme.
/// </summary>
[TestFixture]
[Category("Unit")]
[NonParallelizable]
public class RoomMarksViewModelTests
{
    private Project? _previous;

    [SetUp]
    public void SetUp()
    {
        _previous = Project.Current;
        Project.Current = new Project();
        Settings.Reset();
    }

    [TearDown]
    public void TearDown()
    {
        Project.Current = _previous!;
        Settings.Reset();
    }

    [AvaloniaTest]
    public void RoomProperties_CanBeAddedRenamedChangedAndDeleted_AndOkPutsThemOnTheMap()
    {
        var project = Project.Current;
        var room = new Room(project) { Properties = new[] { "Underwater", "Dangerous" } };
        project.Elements.Add(room);
        var vm = new MapSettingsViewModel();
        vm.Initialize();
        var marks = vm.RoomMarks;
        var count = marks.Properties.Count;

        marks.AddProperty();
        marks.SelectedPropertyIndex.ShouldBe(count);
        marks.PropertyName = "Spores";
        marks.IsPatternMark = true;
        marks.IsStars = true;
        marks.MarkLarger();
        marks.PropertyTiles.Count.ShouldBe(count + 1);
        marks.PropertyTiles[count].IsChosen.ShouldBeTrue();

        marks.PropertyName = "dark";
        marks.HasPropertyNameError.ShouldBeTrue();
        marks.Properties[count].Name.ShouldBe("Spores");

        marks.SelectedPropertyIndex = marks.Properties.FindIndex(p => p.Name == "Underwater");
        marks.PropertyName = "Flooded";
        marks.SelectedPropertyIndex = marks.Properties.FindIndex(p => p.Name == "Dangerous");
        marks.DeleteProperty();

        // nothing changes on the map until OK
        Settings.FindRoomProperty("Spores").ShouldBeNull();
        room.Properties.ShouldBe(new[] { "Underwater", "Dangerous" });

        vm.ApplyToSettings();

        var spores = Settings.FindRoomProperty("Spores");
        spores.ShouldNotBeNull();
        spores.Mark.ShouldBe(PropertyMark.Pattern);
        spores.Pattern.ShouldBe(MarkPattern.Stars);
        spores.Key.ShouldBeNull();
        Settings.FindRoomProperty("Dangerous").ShouldBeNull();
        room.Properties.ShouldBe(new[] { "Flooded" });
    }

    [AvaloniaTest]
    public void Dark_KeepsItsName_AndItsCornerIsSizedByTheTheme()
    {
        var marks = new RoomMarksViewModel();
        marks.Initialize();
        marks.SelectedPropertyIndex = 0;

        marks.PropertyName = "Gloomy";
        marks.DeleteProperty();

        marks.Properties[0].Name.ShouldBe(RoomProperty.Dark);
        marks.CanRenameProperty.ShouldBeFalse();
        marks.IsThemeSized.ShouldBeTrue();
        marks.IsBadgeMark = true;
        marks.IsThemeSized.ShouldBeFalse();
    }
}
