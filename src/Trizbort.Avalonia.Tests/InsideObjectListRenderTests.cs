using Avalonia;
using Avalonia.Headless.NUnit;
using Avalonia.Media.Imaging;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Drawing;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Setup;
using CompassPoint = Trizbort.Domain.Misc.CompassPoint;
using CoreVector = Trizbort.Domain.Misc.Vector;

namespace Trizbort.Avalonia.Tests;

/// <summary>An object list inside a room, drawn: under the name, clear of the room's marks.</summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class InsideObjectListRenderTests
{
    private Project? _previousProject;

    [SetUp]
    public void SetUp()
    {
        _previousProject = Project.Current;
        Project.Current = new Project();
        Settings.Reset();
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
        Settings.Reset();
    }

    private static void Render()
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(400, 300), new Vector(96, 96));
        using var ctx = bitmap.CreateDrawingContext();
        MapCanvasControl.RenderMap(ctx, Project.Current, new CoreVector(0, 0), 1.0, 400, 300);
    }

    private static Room Dangerous(bool grows, string objects = "sword\nshield")
    {
        // Dangerous is a badge in the bottom right corner unless the map says otherwise
        var badge = Settings.FindRoomProperty("Dangerous")!;
        badge.Mark = PropertyMark.Badge;
        badge.Corner = MarkCorner.BottomRight;
        var room = new Room(Project.Current)
        {
            Name = "Guardroom", Objects = objects, Properties = new[] { "Dangerous" },
            ObjectsPlaced = true, ObjectsInside = true, ObjectsPosition = CompassPoint.SouthSouthEast,
            ObjectsGrowRoom = grows
        };
        room.Position = new CoreVector(20, 20);
        room.Size = new CoreVector(128, 80);
        Project.Current.Elements.Add(room);
        return room;
    }

    /// <summary>
    ///   Lee, 30 Nov 2026: a badge in the corner the object list is in sat over the list. The list goes above it, and a
    ///   room that grows to fit its objects grows by that much more.
    /// </summary>
    [AvaloniaTest]
    public void AListInTheCornerOfABadge_GoesAboveIt()
    {
        var room = Dangerous(grows: false);

        Render();

        var badge = RoomPropertyMarks.Footprint(Settings.FindRoomProperty("Dangerous")!, room.InnerBounds,
            Settings.DarknessStripeSize, Settings.MarkProminence)!.Value;
        var list = room.ObjectListBounds!.Value;
        (list.Bottom <= badge.Top).ShouldBeTrue($"the list ({list}) clears the badge ({badge})");
    }

    /// <summary>
    ///   Lee, 30 Nov 2026 (In Anteroom, Colossal Cave): one object, shorter than the badge, so the badge started above
    ///   the list and wasn't counted.
    /// </summary>
    [AvaloniaTest]
    public void AOneLineList_ShorterThanTheBadge_GoesAboveItToo()
    {
        var room = Dangerous(grows: false, objects: "magazine");

        Render();

        var badge = RoomPropertyMarks.Footprint(Settings.FindRoomProperty("Dangerous")!, room.InnerBounds,
            Settings.DarknessStripeSize, Settings.MarkProminence)!.Value;
        var list = room.ObjectListBounds!.Value;
        (list.Bottom <= badge.Top).ShouldBeTrue($"the list ({list}) clears the badge ({badge})");
    }

    [AvaloniaTest]
    public void ARoomThatGrows_GrowsClearOfTheBadge()
    {
        var room = Dangerous(grows: true);
        room.Size = new CoreVector(128, 40);

        Render();

        var list = room.ObjectListBounds!.Value;
        // the room was drawn taller: the list and the badge under it both inside
        var size = Settings.FindRoomProperty("Dangerous")!.Size;
        (list.Top > room.InnerBounds.Top).ShouldBeTrue();
        (list.Bottom + size).ShouldBeGreaterThan(room.InnerBounds.Bottom);
    }
}
