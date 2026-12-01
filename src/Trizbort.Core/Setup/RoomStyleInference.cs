using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Region = Trizbort.Domain.Misc.Region;
using MapColors = Trizbort.Domain.Misc.Colors;

namespace Trizbort.Setup;

/// <summary>
///   Finds room styling shared by a strong majority of rooms, promotes it to the map defaults
///   and removes the per-room overrides that become redundant.
/// </summary>
public sealed class RoomStyleInference
{
  public const double DefaultThreshold = 0.75;
  public const int MinimumRooms = 3;
  private readonly List<UiText> _changes = new();
  private readonly Dictionary<int, Color> _colorUpdates = new();
  private readonly Dictionary<Region, Color> _fillUpdates = new();

  private readonly Project _project;
  private readonly Dictionary<Region, Color> _textUpdates = new();

  private RoomStyleInference(Project project)
  {
    _project = project;
  }

  public RoomShape? InferredShape { get; private set; }
  public IReadOnlyList<UiText> Changes => _changes;
  public int RedundantOverrides { get; private set; }
  public int RoomsSimplified { get; private set; }

  public bool HasChanges => InferredShape.HasValue || _colorUpdates.Count > 0 || _fillUpdates.Count > 0 ||
                            _textUpdates.Count > 0 || RedundantOverrides > 0;

  public static RoomStyleInference Analyze(Project project, double threshold = DefaultThreshold)
  {
    var inference = new RoomStyleInference(project);
    var rooms = project.Elements.OfType<Room>().ToList();

    var shape = Majority(rooms, room => room.Shape, threshold);
    if (shape.HasValue && shape.Value != Settings.DefaultRoomShape)
    {
      inference.InferredShape = shape.Value;
      inference._changes.Add(new UiText("infer.shape", ShapeName(Settings.DefaultRoomShape), ShapeName(shape.Value)));
    }

    foreach (var group in rooms.GroupBy(RegionOf))
    {
      var region = group.Key;
      var label = region.RegionName == Region.DefaultRegion ? new UiText("infer.noRegion") : new UiText("infer.region", region.RegionName);
      inference.InferColor(
        group.ToList(),
        room => room.RoomFillColor,
        region.RColor,
        threshold,
        color => inference._fillUpdates[region] = color,
        new UiText("infer.fill", label));
      inference.InferColor(
        group.ToList(),
        room => room.RoomNameColor,
        region.TextColor,
        threshold,
        color => inference._textUpdates[region] = color,
        new UiText("infer.nameText", label));
    }

    inference.InferGlobal(rooms, room => room.RoomBorderColor, MapColors.Border, threshold, new UiText("infer.border"));
    inference.InferGlobal(rooms, room => room.RoomSubtitleColor, MapColors.Subtitle, threshold, new UiText("infer.subtitle"));
    inference.InferGlobal(
      rooms,
      room => room.RoomObjectTextColor,
      MapColors.SmallText,
      threshold,
      new UiText("infer.objectText"));

    inference.CountRedundantOverrides(rooms);
    return inference;
  }

  /// <summary>
  ///   Makes the shared styling the map default. <paramref name="whileLoading" />: done as a map opens, so the map isn't
  ///   marked changed (it looks the same either way).
  /// </summary>
  public void Apply(bool whileLoading = false)
  {
    if (!HasChanges) return;
    if (InferredShape.HasValue) Settings.DefaultRoomShape = InferredShape.Value;
    foreach (var pair in _colorUpdates) Settings.Color[pair.Key] = pair.Value;
    foreach (var pair in _fillUpdates) pair.Key.RColor = pair.Value;
    foreach (var pair in _textUpdates) pair.Key.TextColor = pair.Value;

    foreach (var room in _project.Elements.OfType<Room>())
    {
      var region = RegionOf(room);
      if (SameColor(room.RoomFillColor, region.RColor)) room.RoomFillColor = Color.Transparent;
      if (SameColor(room.RoomNameColor, region.TextColor)) room.RoomNameColor = Color.Transparent;
      if (SameColor(room.RoomBorderColor, Settings.Color[MapColors.Border])) room.RoomBorderColor = Color.Transparent;
      if (SameColor(room.RoomSubtitleColor, Settings.Color[MapColors.Subtitle]))
        room.RoomSubtitleColor = Color.Transparent;
      if (SameColor(room.RoomObjectTextColor, Settings.Color[MapColors.SmallText]))
        room.RoomObjectTextColor = Color.Transparent;
    }

    if (whileLoading) return;
    _project.IsDirty = true;
    Settings.NotifyThemeApplied();
  }

  private void InferColor(
    List<Room> rooms,
    Func<Room, Color> overrideOf,
    Color current,
    double threshold,
    Action<Color> update,
    UiText description)
  {
    var argb = Majority(rooms, room => Effective(overrideOf(room), current).ToArgb(), threshold);
    if (!argb.HasValue || argb.Value == current.ToArgb()) return;
    var color = Color.FromArgb(argb.Value);
    update(color);
    _changes.Add(new UiText("infer.change", description, ColorTranslator.ToHtml(current), ColorTranslator.ToHtml(color)));
  }

  private void InferGlobal(
    List<Room> rooms,
    Func<Room, Color> overrideOf,
    int index,
    double threshold,
    UiText description)
  {
    InferColor(rooms, overrideOf, Settings.Color[index], threshold, color => _colorUpdates[index] = color, description);
  }

  private void CountRedundantOverrides(IEnumerable<Room> rooms)
  {
    var border = _colorUpdates.TryGetValue(MapColors.Border, out var b) ? b : Settings.Color[MapColors.Border];
    var subtitle = _colorUpdates.TryGetValue(MapColors.Subtitle, out var s) ? s : Settings.Color[MapColors.Subtitle];
    var smallText = _colorUpdates.TryGetValue(MapColors.SmallText, out var t) ? t : Settings.Color[MapColors.SmallText];
    foreach (var room in rooms)
    {
      var region = RegionOf(room);
      var fill = _fillUpdates.TryGetValue(region, out var f) ? f : region.RColor;
      var text = _textUpdates.TryGetValue(region, out var n) ? n : region.TextColor;
      var count = new[] {
        SameColor(room.RoomFillColor, fill), SameColor(room.RoomNameColor, text),
        SameColor(room.RoomBorderColor, border),
        SameColor(room.RoomSubtitleColor, subtitle), SameColor(room.RoomObjectTextColor, smallText)
      }.Count(redundant => redundant);
      RedundantOverrides += count;
      if (count > 0) RoomsSimplified++;
    }
  }

  private static T? Majority<T>(IReadOnlyCollection<Room> rooms, Func<Room, T> selector, double threshold)
    where T : struct
  {
    if (rooms.Count < MinimumRooms) return null;
    var best = rooms.GroupBy(selector).OrderByDescending(group => group.Count()).First();
    return best.Count() >= Math.Ceiling(rooms.Count * threshold) ? best.Key : null;
  }

  private static Region RegionOf(Room room)
  {
    return Settings.Regions.FirstOrDefault(p => p.RegionName.Equals(
             room.Region ?? string.Empty,
             StringComparison.OrdinalIgnoreCase)) ??
           Settings.Regions.First(p => p.RegionName.Equals(Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
  }

  private static Color Effective(Color roomOverride, Color fallback)
  {
    return roomOverride != Color.Transparent ? roomOverride : fallback;
  }

  private static bool SameColor(Color roomOverride, Color fallback)
  {
    return roomOverride != Color.Transparent && roomOverride.ToArgb() == fallback.ToArgb();
  }

  /// <summary>A room shape's name, for the user.</summary>
  public static UiText ShapeName(RoomShape shape) =>
    new("shape." + char.ToLowerInvariant(shape.ToString()[0]) + shape.ToString().Substring(1));
}
