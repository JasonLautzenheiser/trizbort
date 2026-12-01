using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>Where a room's object list goes: placed by hand, or automatic and out of the way.</summary>
[TestFixture]
[Category("Unit")]
public class ObjectListPlacementTests : IsolatedProjectTests
{
  private static Rect RoomBounds => new(0, 0, 96, 64);

  [Test]
  public void AClearDefault_IsKept()
  {
    var spot = ObjectListPlacement.Choose(RoomBounds, 40, 20, new ObjectListSpot(CompassPoint.South, false),
      new List<LineSegment>(), new List<Rect>());

    spot.ShouldBe(new ObjectListSpot(CompassPoint.South, false));
  }

  [Test]
  public void AJoinAcrossTheDefault_MovesTheListToTheFirstClearSide()
  {
    // a join out of the bottom of the room runs down through where the list would go
    var down = new LineSegment(new Vector(80, 64), new Vector(80, 300));

    var spot = ObjectListPlacement.Choose(RoomBounds, 120, 20, new ObjectListSpot(CompassPoint.South, false),
      new List<LineSegment> { down }, new List<Rect>());

    spot.ShouldBe(new ObjectListSpot(CompassPoint.North, false));
  }

  [Test]
  public void InsideTheRoom_SitsAtTheBottom()
  {
    var bounds = ObjectListPlacement.Bounds(RoomBounds, new ObjectListSpot(CompassPoint.SouthSouthWest, true), 40, 20);

    bounds.Left.ShouldBeGreaterThan(RoomBounds.Left);
    bounds.Bottom.ShouldBeLessThanOrEqualTo(RoomBounds.Bottom);
  }

  /// <summary>
  ///   Lee, 30 Nov 2026: each place lines the list up with the room: above and below by its left edge, middle or right
  ///   edge; either side by its top, middle or bottom; inside along the bottom, left, middle or right.
  /// </summary>
  [TestCase(CompassPoint.NorthNorthWest, false, 0, -24)]
  [TestCase(CompassPoint.North, false, 28, -24)]
  [TestCase(CompassPoint.NorthNorthEast, false, 56, -24)]
  [TestCase(CompassPoint.EastNorthEast, false, 100, 0)]
  [TestCase(CompassPoint.East, false, 100, 22)]
  [TestCase(CompassPoint.EastSouthEast, false, 100, 44)]
  [TestCase(CompassPoint.SouthSouthEast, false, 56, 68)]
  [TestCase(CompassPoint.South, false, 28, 68)]
  [TestCase(CompassPoint.SouthSouthWest, false, 0, 68)]
  [TestCase(CompassPoint.WestSouthWest, false, -44, 44)]
  [TestCase(CompassPoint.West, false, -44, 22)]
  [TestCase(CompassPoint.WestNorthWest, false, -44, 0)]
  [TestCase(CompassPoint.SouthSouthWest, true, 4, 40)]
  [TestCase(CompassPoint.South, true, 28, 40)]
  [TestCase(CompassPoint.SouthSouthEast, true, 52, 40)]
  // the old corners: the nearest place
  [TestCase(CompassPoint.SouthEast, false, 56, 68)]
  [TestCase(CompassPoint.NorthWest, false, 0, -24)]
  public void EachPlace_LinesTheListUpWithTheRoom(CompassPoint side, bool inside, float x, float y)
  {
    var bounds = ObjectListPlacement.Bounds(RoomBounds, new ObjectListSpot(side, inside), 40, 20, 4, 0, 0);

    bounds.X.ShouldBe(x);
    bounds.Y.ShouldBe(y);
  }

  [Test]
  public void EveryPlace_IsOneOfTwelveBesideOrThreeInside()
  {
    ObjectListPlacement.AllSpots.Count().ShouldBe(15);
    ObjectListPlacement.AllSpots.Distinct().Count().ShouldBe(15);
  }

  [Test]
  public void AnOldMapsPlaces_AreReadAsTheNearest_AndAListItPutInsideIsBottomLeft()
  {
    var corner = new Room(Project.Current) { Name = "Corner", Objects = "rope", ObjectsPlaced = true, ObjectsPosition = CompassPoint.SouthEast };
    var inside = new Room(Project.Current) { Name = "Inside", Objects = "skis", ObjectsPlaced = true, ObjectsInside = true };
    Project.Current.Elements.Add(corner);
    Project.Current.Elements.Add(inside);
    var file = Files.File("old-places.trizbort");
    new LegacyMapFileEngine(Project.Current).Save(file).ShouldBeTrue();
    // as an older version wrote it: no "spot"
    var xml = System.IO.File.ReadAllText(file);
    xml = System.Text.RegularExpressions.Regex.Replace(xml, " spot=\"[^\"]*\"", "");
    xml = xml.Replace("<objects at=\"s\"", "<objects at=\"se\"");
    xml.ShouldContain("<objects at=\"se\"");
    System.IO.File.WriteAllText(file, xml);

    using var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, file);

    loaded.Elements.OfType<Room>().Single(r => r.Name == "Corner").ObjectsPosition.ShouldBe(CompassPoint.SouthSouthEast);
    loaded.Elements.OfType<Room>().Single(r => r.Name == "Inside").ObjectsPosition.ShouldBe(CompassPoint.SouthSouthWest);
  }

  [Test]
  public void TheNewPlaces_AndARoomsOwnGrowAndColumns_AreSaved()
  {
    var room = new Room(Project.Current)
    {
      Name = "Attic", Objects = "box", ObjectsPlaced = true, ObjectsInside = true, ObjectsPosition = CompassPoint.South,
      ObjectsGrowRoom = true, ObjectsInColumns = false
    };
    var beside = new Room(Project.Current) { Name = "Porch", Objects = "mat", ObjectsPlaced = true, ObjectsPosition = CompassPoint.EastSouthEast };
    Project.Current.Elements.Add(room);
    Project.Current.Elements.Add(beside);
    Settings.ObjectsGrowRooms = true;
    Settings.ObjectsInColumns = false;
    Settings.DefaultObjectsPosition = CompassPoint.NorthNorthEast;

    new LegacyMapFileEngine(Project.Current).Save(Files.File("places.trizbort")).ShouldBeTrue();
    using var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, Files.File("places.trizbort"));

    var attic = loaded.Elements.OfType<Room>().Single(r => r.Name == "Attic");
    attic.ObjectsPosition.ShouldBe(CompassPoint.South);
    attic.ObjectsInside.ShouldBeTrue();
    attic.ObjectsGrowRoom.ShouldBe(true);
    attic.ObjectsInColumns.ShouldBe(false);
    loaded.Elements.OfType<Room>().Single(r => r.Name == "Porch").ObjectsPosition.ShouldBe(CompassPoint.EastSouthEast);
    Settings.ObjectsGrowRooms.ShouldBeTrue();
    Settings.ObjectsInColumns.ShouldBeFalse();
    Settings.DefaultObjectsPosition.ShouldBe(CompassPoint.NorthNorthEast);
  }

  [Test]
  public void ALongListInside_TakesTheFewestColumnsThatFit_UpToWhatTheWidthAllows()
  {
    // 6 lines 16 tall, 40 wide: 48 high free fits 3 rows, so two columns
    ObjectListPlacement.ColumnsFor(6, 40, 16, 200, 48, true).ShouldBe(2);
    // room for only two columns across
    ObjectListPlacement.ColumnsFor(12, 40, 16, 100, 48, true).ShouldBe(2);
    // never more than three
    ObjectListPlacement.ColumnsFor(30, 20, 16, 500, 16, true).ShouldBe(3);
    // fits as one
    ObjectListPlacement.ColumnsFor(3, 40, 16, 200, 48, true).ShouldBe(1);
    // columns off
    ObjectListPlacement.ColumnsFor(6, 40, 16, 200, 48, false).ShouldBe(1);
  }

  [Test]
  public void PlacedByHand_IsSaved_AnOldMapsOwnSpotCountsAsPlaced_AndResetGoesBackToAutomatic()
  {
    var room = new Room(Project.Current) { Name = "Closet", Objects = "skis" };
    Project.Current.Elements.Add(room);
    room.ObjectsPlaced = true;
    room.ObjectsInside = true;
    room.ObjectsCustomPosition = true;
    room.ObjectsCustomPositionRight = 12;
    room.ObjectsCustomPositionDown = -3;
    var plain = new Room(Project.Current) { Name = "Hall", Objects = "lamp" };
    Project.Current.Elements.Add(plain);

    new LegacyMapFileEngine(Project.Current).Save(Files.File("objects.trizbort")).ShouldBeTrue();
    using var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, Files.File("objects.trizbort"));

    var again = loaded.Elements.OfType<Room>().Single(r => r.Name == "Closet");
    again.ObjectsPlaced.ShouldBeTrue();
    again.ObjectsInside.ShouldBeTrue();
    again.ObjectsCustomPositionRight.ShouldBe(12);
    again.ObjectsCustomPositionDown.ShouldBe(-3);
    loaded.Elements.OfType<Room>().Single(r => r.Name == "Hall").ObjectsPlaced.ShouldBeFalse();

    again.ResetObjectListPosition();
    again.ObjectsPlaced.ShouldBeFalse();
    again.ObjectsInside.ShouldBeFalse();
    again.ObjectsCustomPosition.ShouldBeFalse();
  }

  [Test]
  public void TheDefaultSpot_IsAMapSetting_SavedWithTheMap()
  {
    Settings.DefaultObjectsPosition = CompassPoint.East;
    Settings.DefaultObjectsInside = false;
    new LegacyMapFileEngine(Project.Current).Save(Files.File("default-objects.trizbort")).ShouldBeTrue();
    Settings.Reset();
    Settings.DefaultObjectsPosition.ShouldBe(CompassPoint.South);

    using var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, Files.File("default-objects.trizbort"));

    Settings.DefaultObjectsPosition.ShouldBe(CompassPoint.East);
    Settings.Reset();
  }
}
