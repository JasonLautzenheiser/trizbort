using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using Trizbort.Domain.Elements;
using Trizbort.Setup;

namespace Trizbort.Domain.Application;

/// <summary>Map dimensions (with and without export margins) supplied by the UI, which owns the bounds code.</summary>
public readonly record struct MapDimensions(
  float WithMarginsWidth,
  float WithMarginsHeight,
  float WithoutMarginsWidth,
  float WithoutMarginsHeight);

/// <summary>Builds the Map Statistics report text (ticket 087). Reads <see cref="Project.Current" />.</summary>
public static class MapStatisticsReport
{
  /// <summary>The report, a line at a time (null for a blank line); the app words it.</summary>
  public static IReadOnlyList<UiText> Build(MapDimensions dimensions)
  {
    var lines = new List<UiText>();
    if (MapStatistics.NumberOfRooms == 0)
    {
      lines.Add(new UiText("stats.noRooms"));
      return lines;
    }

    void Line(string key = null, params object[] values) => lines.Add(key == null ? null : new UiText(key, values));
    // "1 door", "2 doors"
    void Count(string key, string one, int count, params object[] more) =>
      Line(count == 1 ? one : key, new object[] { count }.Concat(more).ToArray());

    Line("stats.rooms", MapStatistics.NumberOfRooms);
    Line("stats.darkRooms", MapStatistics.NumberOfDarkRooms);
    Line("stats.unconnectedRooms", MapStatistics.NumberOfFloatingRooms);
    Line();

    if (MapStatistics.NumberOfStartRooms == 1) Line("stats.startRoom", MapStatistics.StartRoomName);
    else if (MapStatistics.NumberOfStartRooms > 1) Line("stats.manyStartRooms");
    else Line("stats.noStartRoom");

    if (MapStatistics.NumberOfEndRooms == 1) Line("stats.endRoom", MapStatistics.EndRoomName);
    else if (MapStatistics.NumberOfEndRooms > 1) Line("stats.endRooms", MapStatistics.EndRoomName);
    else Line("stats.noEndRoom");

    Line();
    Line("stats.withMargins", Num(dimensions.WithMarginsHeight), Num(dimensions.WithMarginsWidth));
    Line("stats.withoutMargins", Num(dimensions.WithoutMarginsHeight), Num(dimensions.WithoutMarginsWidth));

    Line();
    Line("stats.connections", MapStatistics.NumberOfConnections, MapStatistics.UnlabeledConnections,
      MapStatistics.NumberOfOneWayConnections, MapStatistics.NumberOfDottedConnections, MapStatistics.UpDown,
      MapStatistics.InOut);
    Line("stats.danglingConnections", MapStatistics.NumberOfDanglingConnections);
    Line("stats.loopingConnections", MapStatistics.NumberOfLoopingConnections);
    Line("stats.deadEnds", MapStatistics.NumberOfDeadEnds);

    Line();
    Count("stats.doors", "stats.doorsOne", MapStatistics.NumberOfDoors, MapStatistics.NumberOfLockedDoors, MapStatistics.NumberOfLockableDoors,
      MapStatistics.NumberOfOpenDoors, MapStatistics.NumberOfOpenableDoors);

    var regions = Settings.Regions.OrderBy(p => p.RegionName)
                          .Where(p => p.RegionName != Misc.Region.DefaultRegion).ToList();

    Line();
    Line("stats.regions", MapStatistics.NumberOfRegions);
    Line("stats.roomsWithoutRegion", MapStatistics.NumberOfRoomsWithoutRegion());
    if (MapStatistics.NumberOfRegions > 0)
    {
      Line("stats.regionsHeading");
      foreach (var region in regions)
      {
        var count = MapStatistics.NumberOfRoomsInRegion(region.RegionName);
        Line(count == 1 ? "stats.regionRoomsOne" : "stats.regionRooms", region.RegionName, count);
      }
    }

    Line();
    Line("stats.objects", MapStatistics.NumberOfTotalObjectsInRooms);
    Line("stats.roomsWithObjects", MapStatistics.NumberOfRoomsWithObjects, MapStatistics.NumberOfRoomsWithXObjects(1, false),
      MapStatistics.NumberOfRoomsWithXObjects(2, false), MapStatistics.NumberOfRoomsWithXObjects(3, true));

    Line();
    Line("stats.subtitles", MapStatistics.NumberOfRoomsWithSubtitles);
    Line("stats.descriptions", MapStatistics.NumberOfDescribedRooms);

    Line();
    Line("stats.oddStuff");

    Line();
    var duplicates = MapStatistics.DuplicateNamedRooms;
    if (duplicates.Length == 0) Line("stats.noDuplicateRooms");
    else Line("stats.duplicateRooms", duplicates);

    Line();
    Line("stats.shapes", MapStatistics.NumberOfRectangularRooms, MapStatistics.NumberOfEllipticalRooms,
      MapStatistics.NumberOfRoundCornerRooms, MapStatistics.NumberOfOctagonalRooms);

    Line();
    if (MapStatistics.NumberOfRegions > 0)
    {
      foreach (var region in regions)
      {
        var count = MapStatistics.NumberOfRoomsInRegion(region.RegionName);
        var names = string.Join(
          ", ",
          Project.Current.Elements.OfType<Room>().OrderBy(p => p.Name).Where(p => p.Region == region.RegionName)
                 .Select(p => p.Name));
        if (count == 0) Line("stats.regionEmpty", region.RegionName);
        else if (count == 1) Line("stats.regionOnlyRoom", region.RegionName, names);
        else Line("stats.regionRoomList", region.RegionName, names);
      }
      Line();
    }

    var bent = MapStatistics.BentConnections(true);
    Count("stats.upDown", "stats.upDownOne", MapStatistics.UpDown);
    Count("stats.inOut", "stats.inOutOne", MapStatistics.InOut);
    Count("stats.custom", "stats.customOne", MapStatistics.CustomConnections);
    Count("stats.diagonal2", "stats.diagonal2One", MapStatistics.DiagonalConnections(2));
    Count("stats.diagonal1", "stats.diagonal1One", MapStatistics.DiagonalConnections(1));
    Count("stats.middleText", "stats.middleTextOne", MapStatistics.HasMiddleText);
    Count("stats.bent", "stats.bentOne", bent, MapStatistics.BentConnections(false));
    Line();

    foreach (var exit in new[] { "in", "out", "up", "down" }) lines.Add(MapStatistics.DupConnectionList(exit));

    return lines;
  }

  /// <summary>The report in the app's language (<see cref="UiText.Words" />), as shown and saved.</summary>
  public static string Text(MapDimensions dimensions)
  {
    var lines = Build(dimensions);
    if (lines.Count == 1) return lines[0].InWords();
    return string.Concat(lines.Select(line => (line?.InWords() ?? string.Empty) + "\n"));
  }

  private static string Num(float value)
  {
    return value.ToString(CultureInfo.InvariantCulture);
  }
}
