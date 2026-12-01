using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using CompassPoint = Trizbort.Domain.Misc.CompassPoint;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Setup;

[JsonObject(ItemRequired = Required.Always)]
public sealed class MapTheme
{
  public string Format { get; set; } = "trizbort-theme";
  public int Version { get; set; } = 1;
  public string Name { get; set; }
  public Dictionary<string, string> Colors { get; set; }
  public List<ThemeRegion> Regions { get; set; }
  public ThemeFont RoomFont { get; set; }
  public ThemeFont ObjectFont { get; set; }
  public ThemeFont SubtitleFont { get; set; }
  public ThemeFont LineFont { get; set; }
  public float LineWidth { get; set; }
  public float ArrowSize { get; set; }
  public float TextOffset { get; set; }
  public float DarknessStripeSize { get; set; }

  /// <summary>How prominent room property marks are, −3 (fainter) to 3 (bolder). Optional: older themes have 0.</summary>
  [JsonProperty(Required = Required.Default)]
  public int MarkProminence { get; set; }
  public float ObjectListOffset { get; set; }
  public float ConnectionStalkLength { get; set; }
  public RoomShape DefaultRoomShape { get; set; }
  public float GridSize { get; set; }
  public bool GridVisible { get; set; }
  public bool ShowOrigin { get; set; }
  public bool DocumentSpecificMargins { get; set; }
  public float HorizontalMargin { get; set; }
  public float VerticalMargin { get; set; }
  public bool WrapTextAtDashes { get; set; }

  // Optional so that themes exported before hand-drawn became a map setting still load.
  [JsonProperty(Required = Required.Default)]
  public bool HandDrawn { get; set; }

  /// <summary>Where object lists go beside a room (a compass point such as "South"), unless inside. Optional.</summary>
  [JsonProperty(Required = Required.Default)]
  public string ObjectsPosition { get; set; }

  [JsonProperty(Required = Required.Default)]
  public bool ObjectsInside { get; set; }

  public static MapTheme Capture(string name)
  {
    var colors = new Dictionary<string, string>();
    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var colorName);
      colors.Add(colorName, ColorTranslator.ToHtml(Settings.Color[index]));
    }

    return new MapTheme {
      Name = name,
      Colors = colors,
      Regions = Settings.Regions.Select(region => new ThemeRegion {
        Name = region.RegionName, Fill = ColorTranslator.ToHtml(region.RColor),
        Text = ColorTranslator.ToHtml(region.TextColor)
      }).ToList(),
      RoomFont = Settings.RoomFontMetadata.Clone(),
      ObjectFont = Settings.ObjectFontMetadata.Clone(),
      SubtitleFont = Settings.SubtitleFontMetadata.Clone(),
      LineFont = Settings.LineFontMetadata.Clone(),
      LineWidth = Settings.LineWidth,
      ArrowSize = Settings.ConnectionArrowSize,
      TextOffset = Settings.TextOffsetFromConnection,
      DarknessStripeSize = Settings.DarknessStripeSize,
      MarkProminence = Settings.MarkProminence,
      ObjectListOffset = Settings.ObjectListOffsetFromRoom,
      ConnectionStalkLength = Settings.ConnectionStalkLength,
      DefaultRoomShape = Settings.DefaultRoomShape,
      GridSize = Settings.GridSize,
      GridVisible = Settings.IsGridVisible,
      ShowOrigin = Settings.ShowOrigin,
      DocumentSpecificMargins = Settings.DocumentSpecificMargins,
      HorizontalMargin = Settings.DocHorizontalMargin,
      VerticalMargin = Settings.DocVerticalMargin,
      WrapTextAtDashes = Settings.WrapTextAtDashes,
      HandDrawn = Settings.HandDrawn,
      ObjectsPosition = Settings.DefaultObjectsPosition.ToString(),
      ObjectsInside = Settings.DefaultObjectsInside
    };
  }

  /// <summary>True when two themes describe the same look (names are ignored).</summary>
  public static bool SameLook(MapTheme a, MapTheme b)
  {
    if (a == null || b == null) return false;
    var first = a.Name;
    var second = b.Name;
    try
    {
      a.Name = string.Empty;
      b.Name = string.Empty;
      return JsonConvert.SerializeObject(a) == JsonConvert.SerializeObject(b);
    }
    finally
    {
      a.Name = first;
      b.Name = second;
    }
  }

  public static MapTheme Load(string fileName)
  {
    var theme = JsonConvert.DeserializeObject<MapTheme>(File.ReadAllText(fileName));
    if (theme == null) throw new UiTextException(new UiText("theme.error.theFileDoesNotContainATheme"));
    theme.Validate();
    return theme;
  }

  /// <summary>A named colour from the theme ("canvas", "border", ...), or <paramref name="fallback" /> when it has none.</summary>
  public Color ColorOf(string name, Color fallback)
  {
    return Colors != null && Colors.TryGetValue(name, out var value) ? ParseColor(value) : fallback;
  }

  /// <summary>A copy that can be changed without touching this one.</summary>
  public MapTheme Clone() => JsonConvert.DeserializeObject<MapTheme>(JsonConvert.SerializeObject(this));

  /// <summary>The theme as text, for comparing and for undo in the designer.</summary>
  public string ToJson() => JsonConvert.SerializeObject(this);

  public static MapTheme FromJson(string json) => JsonConvert.DeserializeObject<MapTheme>(json);

  /// <summary>Sets a named colour ("canvas", "border", ...).</summary>
  public void SetColor(string name, Color color)
  {
    Colors ??= new Dictionary<string, string>();
    Colors[name] = ColorTranslator.ToHtml(color);
  }

  /// <summary>Sets the fill and/or text colour of the default region, the colours rooms get unless a region says otherwise.</summary>
  public void SetDefaultRegionColors(Color? fill, Color? text)
  {
    Regions ??= new List<ThemeRegion>();
    var region = Regions.FirstOrDefault(r => string.Equals(r.Name, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
    if (region == null)
    {
      var (oldFill, oldText) = RegionColors(Region.DefaultRegion);
      region = new ThemeRegion { Name = Region.DefaultRegion, Fill = ColorTranslator.ToHtml(oldFill), Text = ColorTranslator.ToHtml(oldText) };
      Regions.Insert(0, region);
    }

    if (fill is { } f) region.Fill = ColorTranslator.ToHtml(f);
    if (text is { } t) region.Text = ColorTranslator.ToHtml(t);
  }

  /// <summary>The fill and text colours the theme gives a region (the default region when it isn't listed).</summary>
  public (Color Fill, Color Text) RegionColors(string regionName)
  {
    var region = Regions?.FirstOrDefault(r => string.Equals(r.Name, regionName, StringComparison.OrdinalIgnoreCase)) ??
                 Regions?.FirstOrDefault(r => string.Equals(r.Name, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
    return region == null
      ? (Color.White, ColorOf("border", Color.MidnightBlue))
      : (ParseColor(region.Fill), ParseColor(region.Text));
  }

  public void Save(string fileName)
  {
    Validate();
    File.WriteAllText(fileName, JsonConvert.SerializeObject(this, Formatting.Indented));
  }

  public static bool HasIndividualStyles(Project project)
  {
    var defaultCorners = new CornerRadii();
    if (project.Elements.OfType<Room>().Any(room =>
          room.RoomBorderColor != Color.Transparent || room.RoomFillColor != Color.Transparent ||
          room.RoomNameColor != Color.Transparent || room.RoomSubtitleColor != Color.Transparent ||
          room.RoomObjectTextColor != Color.Transparent || room.SecondFillColor != Color.Transparent ||
          room.Shape != Settings.DefaultRoomShape || room.BorderStyle != BorderDashStyle.Solid ||
          room.HandDrawnStyle != HandDrawnStyle.MapDefault || !room.AllCornersEqual ||
          room.Corners.TopLeft != defaultCorners.TopLeft || room.Corners.TopRight != defaultCorners.TopRight ||
          room.Corners.BottomLeft != defaultCorners.BottomLeft ||
          room.Corners.BottomRight != defaultCorners.BottomRight))
      return true;

    if (project.Elements.OfType<Connection>().Any(connection => connection.ConnectionColor != Color.Transparent))
      return true;

    // a label counts when it has colours of its own; a label style's colours are the map's choice, kept by a theme
    return project.Elements.OfType<MapLabel>().Any(label =>
      label.Own.TextColor != null || label.Own.BorderColor != null || label.Own.BackgroundColor != null);
  }

  public void Apply(bool replaceIndividualStyles)
  {
    Validate();
    // Resolve every value before changing the document, including font availability.
    var colors = Colors.ToDictionary(pair => pair.Key, pair => ParseColor(pair.Value));
    var regions = Regions.Select(region => new Region {
      RegionName = region.Name, RColor = ParseColor(region.Fill), TextColor = ParseColor(region.Text)
    }).ToList();
    var fonts = new List<Font>();
    var fontsCreated = false;
    try
    {
      if (OperatingSystem.IsWindows())
      {
        foreach (var font in new[] { RoomFont, ObjectFont, SubtitleFont, LineFont })
          fonts.Add(font.CreateFont());
      }

      fontsCreated = true;
    }
    finally
    {
      if (!fontsCreated)
        foreach (var font in fonts)
          font?.Dispose();
    }

    foreach (var pair in colors)
    {
      Domain.Misc.Colors.FromName(pair.Key, out var index);
      Settings.Color[index] = pair.Value;
    }

    // Region membership is map content. Merge palettes without deleting map-only regions.
    foreach (var region in regions)
    {
      var existing = Settings.Regions.FirstOrDefault(item => string.Equals(
        item.RegionName,
        region.RegionName,
        StringComparison.OrdinalIgnoreCase));
      if (existing == null)
      {
        Settings.Regions.Add(region);
      }
      else
      {
        existing.RColor = region.RColor;
        existing.TextColor = region.TextColor;
      }
    }

    if (OperatingSystem.IsWindows() && fonts.Count == 4)
    {
      Settings.RoomNameFont = fonts[0];
      Settings.ObjectFont = fonts[1];
      Settings.SubtitleFont = fonts[2];
      Settings.LineFont = fonts[3];
    }
    else
    {
      Settings.RoomFontMetadata = RoomFont;
      Settings.ObjectFontMetadata = ObjectFont;
      Settings.SubtitleFontMetadata = SubtitleFont;
      Settings.LineFontMetadata = LineFont;
    }
    Settings.LineWidth = LineWidth;
    Settings.ConnectionArrowSize = ArrowSize;
    Settings.TextOffsetFromConnection = TextOffset;
    Settings.DarknessStripeSize = DarknessStripeSize;
    Settings.MarkProminence = MarkProminence;
    Settings.ObjectListOffsetFromRoom = ObjectListOffset;
    Settings.ConnectionStalkLength = ConnectionStalkLength;
    // rooms that had the map's default shape (and its usual corners) follow the new default; rooms shaped on their own
    // keep theirs unless asked to change (Lee, 29 Nov 2026)
    var oldShape = Settings.DefaultRoomShape;
    if (!replaceIndividualStyles && oldShape != DefaultRoomShape)
    {
      var usual = new CornerRadii();
      foreach (var room in Project.Current.Elements.OfType<Room>().Where(room => room.Shape == oldShape && room.AllCornersEqual &&
                 room.Corners.TopLeft == usual.TopLeft))
      {
        room.Shape = DefaultRoomShape;
        room.StraightEdges = DefaultRoomShape == RoomShape.SquareCorners;
      }
    }

    Settings.DefaultRoomShape = DefaultRoomShape;
    if (Enum.TryParse<CompassPoint>(ObjectsPosition, true, out var objectsAt))
    {
      Settings.DefaultObjectsPosition = ObjectListPlacement.Normalise(objectsAt, ObjectsInside);
      Settings.DefaultObjectsInside = ObjectsInside;
    }
    Settings.GridSize = GridSize;
    Settings.IsGridVisible = GridVisible;
    Settings.ShowOrigin = ShowOrigin;
    Settings.DocumentSpecificMargins = DocumentSpecificMargins;
    Settings.DocHorizontalMargin = HorizontalMargin;
    Settings.DocVerticalMargin = VerticalMargin;
    Settings.WrapTextAtDashes = WrapTextAtDashes;
    Settings.HandDrawn = HandDrawn;
    if (replaceIndividualStyles)
    {
      foreach (var room in Project.Current.Elements.OfType<Room>())
      {
        room.RoomBorderColor = room.RoomFillColor = room.RoomNameColor =
          room.RoomSubtitleColor = room.RoomObjectTextColor = room.SecondFillColor = Color.Transparent;
        room.Shape = DefaultRoomShape;
        room.StraightEdges = DefaultRoomShape == RoomShape.SquareCorners;
        room.Corners = new CornerRadii();
        room.AllCornersEqual = true;
        room.HandDrawnStyle = HandDrawnStyle.MapDefault;
        room.BorderStyle = BorderDashStyle.Solid;
      }

      foreach (var connection in Project.Current.Elements.OfType<Connection>())
        connection.ConnectionColor = Color.Transparent;
      // labels: the theme's colours on the Default label style, and each label's own colours back to its style
      // (its shape and outline stay, as before styles)
      var labelDefault = LabelStyles.Default;
      labelDefault.TextColor = colors["lineText"];
      labelDefault.BorderColor = colors["border"];
      labelDefault.BackgroundColor = regions.Single(region => region.RegionName == Region.DefaultRegion).RColor;
      foreach (var label in Project.Current.Elements.OfType<MapLabel>())
      {
        var own = label.Own;
        own.TextColor = own.BorderColor = own.BackgroundColor = null;
        label.Own = own;
      }
    }

    Project.Current.IsDirty = true;
    Settings.NotifyThemeApplied();
  }

  public void Validate()
  {
    if (Format != "trizbort-theme" || Version != 1)
      throw new UiTextException(new UiText("theme.error.thisIsNotASupportedTrizbortThemeExpected"));
    if (string.IsNullOrWhiteSpace(Name)) throw new UiTextException(new UiText("theme.error.theThemeNeedsAName"));
    if (Colors == null || Colors.Count != Domain.Misc.Colors.Count)
      throw new UiTextException(new UiText("theme.error.theThemeMustIncludeAllMapColours"));
    foreach (var pair in Colors)
    {
      if (!Domain.Misc.Colors.FromName(pair.Key, out _))
        throw new UiTextException(new UiText("theme.error.unknownColour", pair.Key));
      ParseColor(pair.Value);
    }

    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var name);
      if (!Colors.ContainsKey(name)) throw new UiTextException(new UiText("theme.error.missingColour", name));
    }

    if (Regions == null || Regions.Count == 0 ||
        Regions.Any(region => region == null || !Region.ValidRegionName(region.Name)) ||
        Regions.Select(region => region.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Regions.Count ||
        Regions.All(region => region.Name != Region.DefaultRegion))
      throw new UiTextException(new UiText("theme.error.theThemeNeedsUniquelyNamedRegionsIncludingNoregion"));
    foreach (var region in Regions)
    {
      ParseColor(region.Fill);
      ParseColor(region.Text);
    }

    foreach (var font in new[] { RoomFont, ObjectFont, SubtitleFont, LineFont })
    {
      if (font == null) throw new UiTextException(new UiText("theme.error.theThemeMustIncludeAllFourFonts"));
      font.Validate();
    }

    if (!Enum.IsDefined(typeof(RoomShape), DefaultRoomShape))
      throw new UiTextException(new UiText("theme.error.invalidDefaultRoomShape"));
    ValidateRange(LineWidth, 0, 100, "lineWidth");
    ValidateRange(GridSize, 2, 4096, "gridSize");
    ValidateRange(ArrowSize, 0, 4096, "arrowSize");
    ValidateRange(TextOffset, 0, 4096, "textOffset");
    ValidateRange(DarknessStripeSize, 0, 4096, "darknessStripeSize");
    ValidateRange(MarkProminence, -Settings.MaxMarkProminence, Settings.MaxMarkProminence, "markProminence");
    ValidateRange(ObjectListOffset, 0, 4096, "objectListOffset");
    ValidateRange(ConnectionStalkLength, 0, 4096, "connectionStalkLength");
    ValidateRange(HorizontalMargin, 0, 4096, "horizontalMargin");
    ValidateRange(VerticalMargin, 0, 4096, "verticalMargin");
  }

  internal static Color ParseColor(string value)
  {
    if (string.IsNullOrWhiteSpace(value)) throw new UiTextException(new UiText("theme.error.emptyThemeColour"));
    try
    {
      return ColorTranslator.FromHtml(value);
    }
    catch (ArgumentException exception)
    {
      throw new UiTextException(new UiText("theme.error.invalidColour", value), exception);
    }
  }

  internal static void ValidateRange(float value, float min, float max, string name)
  {
    if (!float.IsFinite(value) || value < min || value > max)
      throw new UiTextException(new UiText("theme.error.range", new UiText("theme.field." + name), min, max));
  }

  public static IReadOnlyList<MapTheme> BuiltInThemes()
  {
    return new[] {
      CreateBuiltIn(
        "Classic",
        Color.White,
        Color.White,
        Color.MidnightBlue,
        Color.LightGray,
        RoomShape.SquareCorners,
        "Arial"),
      CreateBuiltIn(
        "Parchment",
        Color.FromArgb(245, 233, 205),
        Color.FromArgb(255, 248, 226),
        Color.FromArgb(83, 57, 35),
        Color.FromArgb(221, 205, 174),
        RoomShape.RoundedCorners,
        "Georgia"),
      CreateBuiltIn(
        "Dark",
        Color.FromArgb(30, 33, 39),
        Color.FromArgb(48, 53, 62),
        Color.FromArgb(225, 230, 238),
        Color.FromArgb(65, 70, 80),
        RoomShape.RoundedCorners,
        "Segoe UI"),
      CreateBuiltIn(
        "High contrast",
        Color.White,
        Color.White,
        Color.Black,
        Color.LightGray,
        RoomShape.SquareCorners,
        "Arial"),
      CreateBuiltIn(
        "Sketch",
        Color.White,
        Color.White,
        Color.FromArgb(60, 60, 60),
        Color.FromArgb(232, 232, 232),
        RoomShape.SquareCorners,
        "Segoe Print",
        true)
    };
  }

  private static MapTheme CreateBuiltIn(
    string name,
    Color canvas,
    Color fill,
    Color ink,
    Color grid,
    RoomShape shape,
    string fontName,
    bool handDrawn = false)
  {
    var colors = new Dictionary<string, string>();
    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var colorName);
      colors[colorName] = ColorTranslator.ToHtml(ink);
    }

    colors["canvas"] = ColorTranslator.ToHtml(canvas);
    colors["grid"] = ColorTranslator.ToHtml(grid);
    colors["selectedLine"] = "Gold";
    colors["hoverLine"] = "DarkOrange";
    colors["startRoom"] = "GreenYellow";
    colors["endRoom"] = "Red";
    return new MapTheme {
      Name = name, Colors = colors,
      Regions = new List<ThemeRegion> {
        new() {
          Name = Region.DefaultRegion, Fill = ColorTranslator.ToHtml(fill), Text = ColorTranslator.ToHtml(ink)
        }
      },
      RoomFont = new ThemeFont { Name = fontName, Size = 13 },
      ObjectFont = new ThemeFont { Name = fontName, Size = 11 },
      SubtitleFont = new ThemeFont { Name = fontName, Size = 9 },
      LineFont = new ThemeFont { Name = fontName, Size = 9 },
      LineWidth = 2, ArrowSize = 12, TextOffset = 4, DarknessStripeSize = 24,
      ObjectListOffset = 4, ConnectionStalkLength = 32, DefaultRoomShape = shape,
      GridSize = 32, GridVisible = true, ShowOrigin = true, WrapTextAtDashes = true, HandDrawn = handDrawn,
      ObjectsPosition = nameof(CompassPoint.South)
    };
  }
}

[JsonObject(ItemRequired = Required.Always)]
public sealed class ThemeRegion
{
  public string Name { get; set; }
  public string Fill { get; set; }
  public string Text { get; set; }
}

[JsonObject(ItemRequired = Required.Always)]
public sealed class ThemeFont
{
  public string Name { get; set; }
  public float Size { get; set; }
  public FontStyle Style { get; set; }

  public ThemeFont Clone() => new() { Name = Name, Size = Size, Style = Style };

  public static ThemeFont Capture(Font font)
  {
    if (font == null) return new ThemeFont { Name = "Arial", Size = 13, Style = FontStyle.Regular };
    return new ThemeFont { Name = RequestedName(font), Size = font.Size, Style = font.Style };
  }

  public void Validate()
  {
    if (string.IsNullOrWhiteSpace(Name)) throw new UiTextException(new UiText("theme.error.emptyThemeFontName"));
    MapTheme.ValidateRange(Size, 2, 256, "fontSize");
    if ((Style & ~(FontStyle.Bold | FontStyle.Italic | FontStyle.Underline | FontStyle.Strikeout)) != 0)
      throw new UiTextException(new UiText("theme.error.invalidThemeFontStyle"));
  }

  public Font CreateFont()
  {
    var font = new Font(Name, Size, Style, GraphicsUnit.World);
    if (!string.Equals(font.FontFamily.Name, Name, StringComparison.OrdinalIgnoreCase))
    {
      font.Dispose();
      throw new UiTextException(new UiText("theme.error.fontNotInstalled", Name));
    }

    return font;
  }

  private static string RequestedName(Font font)
  {
    var original = font.OriginalFontName;
    return string.IsNullOrEmpty(original) ? font.Name : original;
  }
}