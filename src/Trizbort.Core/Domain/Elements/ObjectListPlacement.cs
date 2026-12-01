using System;
using System.Collections.Generic;
using System.Linq;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Domain.Elements;

/// <summary>
///   A place for a room's object list: beside the room, or inside it along the bottom. Each is lined up with the room
///   (Lee, 30 Nov 2026): above and below it the list's left edge, middle or right edge matches the room's
///   (NNW/N/NNE, SSW/S/SSE); either side its top, middle or bottom does (WNW/W/WSW, ENE/E/ESE). Inside it sits at the
///   bottom, to the left, middle or right (SSW/S/SSE). The old corners (NE, SE, SW, NW) are read as the nearest place.
/// </summary>
public readonly record struct ObjectListSpot(CompassPoint Side, bool Inside)
{
  public static ObjectListSpot Default => new(Settings.DefaultObjectsPosition, Settings.DefaultObjectsInside);

  /// <summary>This place as one of the twelve beside the room or three inside: the old corners moved to the nearest.</summary>
  public ObjectListSpot Normalised() => new(ObjectListPlacement.Normalise(Side, Inside), Inside);
}

/// <summary>
///   Where a room's object list is drawn. A list placed by hand is where it was put; an automatic one is at the map's
///   default place, or, when that would cross a join, a room or another room's object list, the first other place clear
///   of them all (below, above, right, left, then lined up with the edges). None clear: the default.
/// </summary>
public static class ObjectListPlacement
{
  /// <summary>The twelve places beside a room, in order of preference for an automatic list after the default.</summary>
  public static readonly IReadOnlyList<CompassPoint> Sides = new[]
  {
    CompassPoint.South, CompassPoint.North, CompassPoint.East, CompassPoint.West,
    CompassPoint.SouthSouthEast, CompassPoint.SouthSouthWest, CompassPoint.NorthNorthEast, CompassPoint.NorthNorthWest,
    CompassPoint.EastNorthEast, CompassPoint.EastSouthEast, CompassPoint.WestNorthWest, CompassPoint.WestSouthWest
  };

  /// <summary>
  ///   Where an automatic list may move to, in order of preference after the default: the middle of each side, then
  ///   lined up above and below. (The places lined up down either side are for lists placed by hand: trying them too made
  ///   drawing a busy map much slower.)
  /// </summary>
  public static readonly IReadOnlyList<CompassPoint> AutomaticSides = Sides.Take(8).ToList();

  /// <summary>The three places inside a room, along its bottom: left, middle, right.</summary>
  public static readonly IReadOnlyList<CompassPoint> InsideSides = new[]
  {
    CompassPoint.SouthSouthWest, CompassPoint.South, CompassPoint.SouthSouthEast
  };

  /// <summary>Every place: the twelve beside the room, then the three inside.</summary>
  public static IEnumerable<ObjectListSpot> AllSpots =>
    Sides.Select(side => new ObjectListSpot(side, false)).Concat(InsideSides.Select(side => new ObjectListSpot(side, true)));

  /// <summary>
  ///   <paramref name="side" /> as one of the places: beside the room, the old corners go above or below, lined up with
  ///   that edge (NE to NNE); inside, anything to the left goes bottom left, to the right bottom right, else the middle.
  /// </summary>
  public static CompassPoint Normalise(CompassPoint side, bool inside)
  {
    if (inside)
      return side switch
      {
        CompassPoint.SouthSouthWest or CompassPoint.SouthWest or CompassPoint.WestSouthWest or CompassPoint.West
          or CompassPoint.WestNorthWest or CompassPoint.NorthWest or CompassPoint.NorthNorthWest => CompassPoint.SouthSouthWest,
        CompassPoint.SouthSouthEast or CompassPoint.SouthEast or CompassPoint.EastSouthEast or CompassPoint.East
          or CompassPoint.EastNorthEast or CompassPoint.NorthEast or CompassPoint.NorthNorthEast => CompassPoint.SouthSouthEast,
        _ => CompassPoint.South
      };
    return side switch
    {
      CompassPoint.NorthEast => CompassPoint.NorthNorthEast,
      CompassPoint.SouthEast => CompassPoint.SouthSouthEast,
      CompassPoint.SouthWest => CompassPoint.SouthSouthWest,
      CompassPoint.NorthWest => CompassPoint.NorthNorthWest,
      _ => side
    };
  }

  /// <summary>The nearest of the old eight, for older versions reading a map: N, E, S or W.</summary>
  public static CompassPoint OldSide(CompassPoint side) => side switch
  {
    CompassPoint.NorthNorthWest or CompassPoint.North or CompassPoint.NorthNorthEast => CompassPoint.North,
    CompassPoint.EastNorthEast or CompassPoint.East or CompassPoint.EastSouthEast => CompassPoint.East,
    CompassPoint.WestNorthWest or CompassPoint.West or CompassPoint.WestSouthWest => CompassPoint.West,
    _ => side is CompassPoint.NorthEast or CompassPoint.NorthWest ? CompassPoint.North : CompassPoint.South
  };

  /// <summary>
  ///   How a list's lines line up at <paramref name="spot" />: -1 left, 1 right (a list left of the room, against it).
  ///   The list as a whole is lined up with the room; its lines stay left-aligned so nested objects keep their indent.
  /// </summary>
  public static int TextAlignment(ObjectListSpot spot) =>
    !spot.Inside && Normalise(spot.Side, false) is CompassPoint.WestNorthWest or CompassPoint.West or CompassPoint.WestSouthWest
      ? 1
      : -1;

  /// <summary>Whether the list is above the room (for joins keeping their labels clear of it).</summary>
  public static bool IsAbove(ObjectListSpot spot) =>
    !spot.Inside && Normalise(spot.Side, false) is CompassPoint.NorthNorthWest or CompassPoint.North or CompassPoint.NorthNorthEast;

  /// <summary>Whether the list is below the room.</summary>
  public static bool IsBelow(ObjectListSpot spot) =>
    !spot.Inside && Normalise(spot.Side, false) is CompassPoint.SouthSouthWest or CompassPoint.South or CompassPoint.SouthSouthEast;

  /// <summary>
  ///   The bounds of a <paramref name="width" /> by <paramref name="height" /> list at <paramref name="spot" /> for a
  ///   room drawn at <paramref name="room" />, nudged <paramref name="right" /> and <paramref name="down" />.
  /// </summary>
  public static Rect Bounds(Rect room, ObjectListSpot spot, float width, float height, float right = 0, float down = 0) =>
    Bounds(room, spot, width, height, Settings.ObjectListOffsetFromRoom, right, down);

  /// <summary>
  ///   As <see cref="Bounds(Rect, ObjectListSpot, float, float, float, float)" />, with a gap of its own: from the room
  ///   beside it, or in from its edges inside it.
  /// </summary>
  public static Rect Bounds(Rect room, ObjectListSpot spot, float width, float height, float offset, float right,
    float down)
  {
    var side = Normalise(spot.Side, spot.Inside);
    float x, y;
    if (spot.Inside)
    {
      y = room.Bottom - offset - height;
      x = side switch
      {
        CompassPoint.SouthSouthWest => room.Left + offset,
        CompassPoint.SouthSouthEast => room.Right - offset - width,
        _ => room.Left + (room.Width - width) / 2
      };
      return new Rect(x + right, y + down, width, height);
    }

    switch (side)
    {
      case CompassPoint.NorthNorthWest or CompassPoint.North or CompassPoint.NorthNorthEast:
      case CompassPoint.SouthSouthWest or CompassPoint.South or CompassPoint.SouthSouthEast:
        var above = side is CompassPoint.NorthNorthWest or CompassPoint.North or CompassPoint.NorthNorthEast;
        y = above ? room.Top - offset - height : room.Bottom + offset;
        x = side switch
        {
          CompassPoint.NorthNorthWest or CompassPoint.SouthSouthWest => room.Left,
          CompassPoint.NorthNorthEast or CompassPoint.SouthSouthEast => room.Right - width,
          _ => room.Left + (room.Width - width) / 2
        };
        break;
      default:
        var east = side is CompassPoint.EastNorthEast or CompassPoint.East or CompassPoint.EastSouthEast;
        x = east ? room.Right + offset : room.Left - offset - width;
        y = side switch
        {
          CompassPoint.EastNorthEast or CompassPoint.WestNorthWest => room.Top,
          CompassPoint.EastSouthEast or CompassPoint.WestSouthWest => room.Bottom - height,
          _ => room.Top + (room.Height - height) / 2
        };
        break;
    }

    return new Rect(x + right, y + down, width, height);
  }

  /// <summary>
  ///   How many columns a list of <paramref name="lines" /> lines, each up to <paramref name="columnWidth" /> wide and
  ///   <paramref name="lineHeight" /> tall, takes inside a room with <paramref name="width" /> by
  ///   <paramref name="height" /> free under its name: the fewest that fit the height, up to as many as fit the width
  ///   (at most three). Without <paramref name="columns" />, one.
  /// </summary>
  public static int ColumnsFor(int lines, double columnWidth, double lineHeight, double width, double height, bool columns)
  {
    if (!columns || lines <= 1) return 1;
    var widest = (int)Math.Floor((width + ColumnGap) / (columnWidth + ColumnGap));
    var most = Math.Clamp(Math.Min(widest, lines), 1, 3);
    for (var c = 1; c <= most; c++)
      if (Math.Ceiling(lines / (double)c) * lineHeight <= height)
        return c;
    return most;
  }

  /// <summary>The space between columns of an object list.</summary>
  public const float ColumnGap = 12;

  /// <summary>
  ///   Where an automatic list goes: <paramref name="preferred" /> if clear of <paramref name="segments" /> (joins) and
  ///   <paramref name="obstacles" /> (rooms, other lists), else the first clear side, else the one crossing least.
  /// </summary>
  public static ObjectListSpot Choose(Rect room, float width, float height, ObjectListSpot preferred,
    IReadOnlyList<LineSegment> segments, IReadOnlyList<Rect> obstacles)
  {
    var best = preferred;
    var bestCount = Crossings(Bounds(room, preferred, width, height), segments, obstacles);
    if (bestCount == 0) return preferred;
    foreach (var side in AutomaticSides)
    {
      var spot = new ObjectListSpot(side, false);
      if (spot == preferred) continue;
      var count = Crossings(Bounds(room, spot, width, height), segments, obstacles);
      if (count == 0) return spot;
      if (count < bestCount)
      {
        best = spot;
        bestCount = count;
      }
    }

    return best;
  }

  private static int Crossings(Rect bounds, IReadOnlyList<LineSegment> segments, IReadOnlyList<Rect> obstacles)
  {
    var count = 0;
    foreach (var segment in segments)
      if (segment.IntersectsWith(bounds))
        count++;
    foreach (var obstacle in obstacles)
      if (obstacle.IntersectsWith(bounds))
        count++;
    return count;
  }
}
