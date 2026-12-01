using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Trizbort.Util;

namespace Trizbort.Setup;

/// <summary>How a room property is marked on its rooms. Always drawn on top of the room, never changing its fill or border.</summary>
public enum PropertyMark
{
  Corner,
  EdgeBand,
  Pattern,
  Badge
}

public enum MarkCorner
{
  TopLeft,
  TopRight,
  BottomLeft,
  BottomRight
}

public enum MarkEdge
{
  Top,
  Bottom,
  Left,
  Right
}

public enum EdgeBandStyle
{
  Waves,
  Solid,
  Dotted
}

public enum MarkPattern
{
  Dots,
  Hatch,
  Grid,
  Stars
}

public enum BadgeShape
{
  Circle,
  Square
}

/// <summary>
///   A property a room can have (dark, underwater, ...) and how it's marked on the map. The map keeps the list
///   (<see cref="Settings.RoomProperties" />) and rooms tick the ones they have; a theme carries how each is marked, by
///   name. <see cref="Dark" /> is built in: it's <c>Room.IsDark</c>, can't be renamed or deleted, and its corner's size is
///   the map's dark-corner size. Lee, 29 Nov 2026.
/// </summary>
public sealed class RoomProperty
{
  public const string Dark = "Dark";

  public string Name { get; set; } = string.Empty;
  public PropertyMark Mark { get; set; } = PropertyMark.Badge;
  public MarkCorner Corner { get; set; } = MarkCorner.TopRight;
  public MarkEdge Edge { get; set; } = MarkEdge.Bottom;
  public EdgeBandStyle Band { get; set; } = EdgeBandStyle.Waves;
  public MarkPattern Pattern { get; set; } = MarkPattern.Dots;

  /// <summary>The corner's or badge's size, the band's thickness, or the pattern's spacing, in map units.</summary>
  public float Size { get; set; } = 16;

  /// <summary>The letter or symbol on a badge.</summary>
  public string BadgeText { get; set; } = "?";

  public BadgeShape BadgeShape { get; set; } = BadgeShape.Circle;

  /// <summary>
  ///   The theme designer's note of which property this was when it opened (its name then), so a rename or delete can
  ///   be carried to the rooms. Not saved in maps; left out of theme files.
  /// </summary>
  [JsonProperty(NullValueHandling = NullValueHandling.Ignore, Required = Required.Default)]
  public string Key { get; set; }

  /// <summary>The mark's colour as #rrggbb, or empty for the map's border colour.</summary>
  public string Color { get; set; } = string.Empty;

  [JsonIgnore]
  public bool IsDark => string.Equals(Name, Dark, StringComparison.OrdinalIgnoreCase);

  public RoomProperty Clone() => (RoomProperty)MemberwiseClone();

  /// <summary>The mark's colour, or <paramref name="border" /> when it has none of its own.</summary>
  public Color ColorOr(Color border)
  {
    if (string.IsNullOrWhiteSpace(Color)) return border;
    try
    {
      return ColorTranslator.FromHtml(Color);
    }
    catch (Exception)
    {
      return border;
    }
  }

  public bool SameLook(RoomProperty other)
  {
    return JsonConvert.SerializeObject(this) == JsonConvert.SerializeObject(other);
  }

  internal void Save(XmlScribe scribe)
  {
    scribe.StartElement("property");
    scribe.Attribute("name", Name);
    scribe.Attribute("mark", Mark.ToString());
    switch (Mark)
    {
      case PropertyMark.Corner: scribe.Attribute("corner", Corner.ToString()); break;
      case PropertyMark.EdgeBand:
        scribe.Attribute("edge", Edge.ToString());
        scribe.Attribute("band", Band.ToString());
        break;
      case PropertyMark.Pattern: scribe.Attribute("pattern", Pattern.ToString()); break;
      case PropertyMark.Badge:
        scribe.Attribute("text", BadgeText ?? string.Empty);
        scribe.Attribute("shape", BadgeShape.ToString());
        scribe.Attribute("corner", Corner.ToString());
        break;
    }

    scribe.Attribute("size", Size);
    if (!string.IsNullOrEmpty(Color)) scribe.Attribute("color", Color);
    scribe.EndElement();
  }

  internal static RoomProperty Load(XmlElementReader element)
  {
    T Parse<T>(string name, T fallback) where T : struct, Enum =>
      Enum.TryParse<T>(element.Attribute(name).Text, true, out var value) ? value : fallback;

    var property = new RoomProperty {
      Name = element.Attribute("name").Text?.Trim() ?? string.Empty,
      Mark = Parse("mark", PropertyMark.Badge),
      Corner = Parse("corner", MarkCorner.TopRight),
      Edge = Parse("edge", MarkEdge.Bottom),
      Band = Parse("band", EdgeBandStyle.Waves),
      Pattern = Parse("pattern", MarkPattern.Dots),
      BadgeShape = Parse("shape", BadgeShape.Circle),
      Size = element.Attribute("size").ToFloat(16),
      Color = element.Attribute("color").Text ?? string.Empty
    };
    if (element.Attribute("text").Text is { Length: > 0 } text) property.BadgeText = text;
    return property;
  }
}

/// <summary>The map's room properties: the built-in ones and any the user adds.</summary>
public static class RoomProperties
{
  /// <summary>Characters a property's name can't have, as they separate names in a room's list in the file.</summary>
  public const char Separator = '|';

  /// <summary>The properties a new map starts with, marked in the usual ways.</summary>
  public static List<RoomProperty> Defaults()
  {
    return new List<RoomProperty> {
      new() { Name = RoomProperty.Dark, Mark = PropertyMark.Corner, Corner = MarkCorner.TopRight, Size = 24 },
      new() {
        Name = "Underwater", Mark = PropertyMark.EdgeBand, Edge = MarkEdge.Bottom, Band = EdgeBandStyle.Waves, Size = 10,
        Color = "#2F7FD8"
      },
      new() {
        Name = "Light source", Mark = PropertyMark.Badge, BadgeText = "*", Corner = MarkCorner.BottomLeft, Size = 14,
        Color = "#E0A100"
      },
      new() {
        Name = "Dangerous", Mark = PropertyMark.Badge, BadgeText = "!", Corner = MarkCorner.BottomRight, Size = 14,
        Color = "#B3261E"
      }
    };
  }

  /// <summary>A name a property can have: not empty, no <see cref="Separator" />, and not taken (ignoring case).</summary>
  public static UiText NameProblem(string name, IEnumerable<string> others)
  {
    if (string.IsNullOrWhiteSpace(name)) return new UiText("roomProperty.error.noName");
    if (name.Contains(Separator)) return new UiText("roomProperty.error.separator", Separator);
    if (others.Any(other => string.Equals(other, name.Trim(), StringComparison.OrdinalIgnoreCase)))
      return new UiText("roomProperty.error.taken");
    return null;
  }

  /// <summary>
  ///   Makes <paramref name="list" /> the map's properties, from the theme designer: a property whose
  ///   <see cref="RoomProperty.Key" /> differs from its name was renamed, so its rooms follow; one of the map's that
  ///   isn't in the list was deleted, so its rooms lose it. Dark stays, first.
  /// </summary>
  public static void UseList(Domain.Application.Project project, IReadOnlyList<RoomProperty> list)
  {
    var rooms = project?.Elements.OfType<Domain.Elements.Room>().ToList() ?? new List<Domain.Elements.Room>();
    var kept = list.Where(p => p.Key != null).Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
    foreach (var gone in Settings.RoomProperties.Where(p => !p.IsDark && !kept.Contains(p.Name)).Select(p => p.Name).ToList())
      foreach (var room in rooms.Where(r => r.HasProperty(gone)))
        room.SetProperty(gone, false);

    foreach (var renamed in list.Where(p => p.Key != null && !p.IsDark && !string.Equals(p.Key, p.Name, StringComparison.Ordinal)))
      foreach (var room in rooms.Where(r => r.HasProperty(renamed.Key)))
        room.Properties = room.Properties.Select(n => string.Equals(n, renamed.Key, StringComparison.OrdinalIgnoreCase) ? renamed.Name : n).ToList();

    var result = list.Select(p =>
    {
      var copy = p.Clone();
      copy.Key = null;
      return copy;
    }).ToList();
    var dark = result.FirstOrDefault(p => p.IsDark) ?? Defaults()[0];
    result.Remove(dark);
    dark.Name = RoomProperty.Dark;
    result.Insert(0, dark);
    Settings.RoomProperties = result;
  }

  internal static void Save(XmlScribe scribe, IEnumerable<RoomProperty> properties)
  {
    scribe.StartElement("roomProperties");
    foreach (var property in properties) property.Save(scribe);
    scribe.EndElement();
  }

  /// <summary>
  ///   The map's list from its file. A map from before room properties gets the defaults; Dark is always there, first.
  /// </summary>
  internal static List<RoomProperty> Load(XmlElementReader element)
  {
    var list = element.Element == null
      ? Defaults()
      : element.Children.Where(child => child.HasName("property")).Select(RoomProperty.Load)
        .Where(property => property.Name.Length > 0).ToList();
    var unique = new List<RoomProperty>();
    foreach (var property in list)
      if (!unique.Any(p => string.Equals(p.Name, property.Name, StringComparison.OrdinalIgnoreCase)))
        unique.Add(property);
    var dark = unique.FirstOrDefault(p => p.IsDark) ?? Defaults()[0];
    unique.Remove(dark);
    dark.Name = RoomProperty.Dark;
    unique.Insert(0, dark);
    return unique;
  }

  /// <summary>A room's other properties (not Dark), as saved in its file.</summary>
  public static string Join(IEnumerable<string> names) => string.Join(Separator.ToString(CultureInfo.InvariantCulture), names);

  public static List<string> Split(string text)
  {
    return string.IsNullOrWhiteSpace(text)
      ? new List<string>()
      : text.Split(Separator).Select(name => name.Trim()).Where(name => name.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  }
}
