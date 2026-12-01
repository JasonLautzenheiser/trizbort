using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;
using CoreRect = Trizbort.Domain.Misc.Rect;
using CoreVector = Trizbort.Domain.Misc.Vector;
using CoreLineSegment = Trizbort.Domain.Misc.LineSegment;
using CoreColor = System.Drawing.Color;
using CoreColors = Trizbort.Domain.Misc.Colors;
using AvaloniaPoint = Avalonia.Point;
using AvaloniaRect = Avalonia.Rect;
using AvaloniaColor = Avalonia.Media.Color;
using AvaloniaDrawingContext = Avalonia.Media.DrawingContext;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Drawing;

public static class RoomDrawingAdapter
{
    /// <summary>The yellow halo behind a selected room, and a selected label.</summary>

    /// <summary>The selection halo: the theme's selected colour, see-through (it was always yellow). Lee, 29 Nov 2026.</summary>
    internal static IBrush SelectionHalo()
    {
        var c = Settings.Color[CoreColors.SelectedLine];
        return new SolidColorBrush(AvaloniaColor.FromArgb(120, c.R, c.G, c.B));
    }

    private record struct GeometryKey(CoreRect Bounds, RoomShape Shape, double Tl, double Tr, double Br, double Bl, bool HandDrawn);

    private class RoomTextCache
    {
        public GeometryKey LastBaseKey;
        public StreamGeometry? CachedGeometry;

        public GeometryKey LastHaloKey;
        public StreamGeometry? CachedHaloGeometry;

        public GeometryKey LastSelHaloKey;
        public StreamGeometry? CachedSelHaloGeometry;

        public string? LastSecondFillLoc;
        public CoreRect LastSecondFillBounds;
        public StreamGeometry? CachedSecondFillGeometry;

        public string? LastName;
        public string? LastSubtitle;
        public string? LastNameFontName;
        public int LastNameFontStyle;
        public float LastNameFontSize;
        public string? LastSubFontName;
        public int LastSubFontStyle;
        public float LastSubFontSize;
        public uint LastNameColor;
        public uint LastSubColor;
        public CoreRect LastBounds;
        public FormattedText? CachedName;
        public FormattedText? CachedSubtitle;
        public double CachedTextHeight;
        public double CachedNameX;
        public double CachedSubtitleX;

        public string? LastObjectsText;
        public string? LastObjFontName;
        public int LastObjFontStyle;
        public float LastObjectFontSize;
        public uint LastObjectColor;
        public FormattedText? CachedObjects;
    }

    private static readonly ConditionalWeakTable<Room, RoomTextCache> _textCaches = new();

    internal static StreamGeometry? GetCachedGeometry(Room room)
    {
        return _textCaches.TryGetValue(room, out var c) ? c.CachedGeometry : null;
    }

    internal static FormattedText? GetCachedName(Room room)
    {
        return _textCaches.TryGetValue(room, out var c) ? c.CachedName : null;
    }

    internal static string? GetCachedNameText(Room room)
    {
        return _textCaches.TryGetValue(room, out var c) ? c.LastName : null;
    }

    public static StreamGeometry CreateShapeGeometry(CoreRect bounds, RoomShape shape, CornerRadii? corners, bool handDrawn, int seed)
    {
        var nonNullCorners = corners ?? new CornerRadii();
        return shape switch
        {
            RoomShape.RoundedCorners => DrawingAdapters.CreateRoundedRectangleGeometry(bounds, nonNullCorners, handDrawn, seed),
            RoomShape.Ellipse => DrawingAdapters.CreateEllipseGeometry(bounds, handDrawn, seed),
            RoomShape.Octagonal => DrawingAdapters.CreateOctagonalGeometry(bounds, nonNullCorners, handDrawn, seed),
            _ => DrawingAdapters.CreateSquareGeometry(bounds, handDrawn, seed)
        };
    }

    public static void DrawRoom(this Room room, AvaloniaDrawingContext context, bool isSelected, bool isHover)
    {
        var bounds = room.InnerBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        // a copy of a room (a portal, a moving room's stop) looks like the room
        var look = Look(room);

        var handDrawn = look.HandDrawnStyle switch
        {
            HandDrawnStyle.HandDrawn => true,
            HandDrawnStyle.Straight => false,
            _ => Settings.HandDrawn
        };
        var seed = room.Id;
        var cache = _textCaches.GetOrCreateValue(room);
        // an object list inside the room: laid out under the name, in columns if long; the room drawn taller to fit it
        // when it grows (its saved size stays). Lee, 30 Nov 2026
        var inside = LayInside(room, bounds);
        if (inside != null && room.GrowsForObjects && inside.Needed > bounds.Height)
            bounds = new CoreRect(bounds.X, bounds.Y, bounds.Width, inside.Needed);
        var corners = look.Corners;
        var (tl, tr, br, bl) = corners != null ? (corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft) : (0f, 0f, 0f, 0f);

        // 1. Draw End / Reference Outer Halo (behind room); the start room, and a moving room's stops, have a sign
        // instead (8b)
        if (room.IsEndRoom || room.IsPortal)
        {
            var haloBounds = bounds;
            haloBounds.Inflate(5);
            var haloKey = new GeometryKey(haloBounds, look.Shape, tl, tr, br, bl, handDrawn);
            if (cache.CachedHaloGeometry == null || !cache.LastHaloKey.Equals(haloKey))
            {
                cache.LastHaloKey = haloKey;
                cache.CachedHaloGeometry = CreateShapeGeometry(haloBounds, look.Shape, corners, handDrawn, seed);
            }

            var haloBrush = room.IsPortal
                ? CoreColor.LightBlue.ToBrush()
                : Settings.Color[CoreColors.EndRoom].ToBrush();

            context.DrawGeometry(haloBrush, null, cache.CachedHaloGeometry);
        }

        // 1b. Where automap has you: a soft glow round the room, its own colour (teal), apart from the selection's
        //     yellow, behind the room so only the outside shows. The token on its corner is drawn over the map
        //     (MapCanvasControl).
        if (AutomapRoom != null && ReferenceEquals(room, AutomapRoom) && HereToken.Glow is { } glow)
        {
            // thin layers, each a little further out and rounder, fading: a soft edge rather than steps
            const int layers = 9;
            for (var i = layers; i >= 1; i--)
            {
                var spread = i * 1.8;
                var glowRect = new AvaloniaRect(bounds.Left - spread, bounds.Top - spread, bounds.Width + spread * 2,
                    bounds.Height + spread * 2);
                context.DrawRectangle(new SolidColorBrush(glow, 0.09 + (layers - i) * 0.012), null, glowRect, spread,
                    spread);
            }
        }

        // 2. Draw Selection Halo (behind room)
        if (isSelected)
        {
            var selBounds = bounds;
            var isPrimary = Project.Current.ActiveSelectedElement?.Id == room.Id;
            selBounds.Inflate(isPrimary ? 10 : 5);
            var selKey = new GeometryKey(selBounds, look.Shape, tl, tr, br, bl, handDrawn);
            if (cache.CachedSelHaloGeometry == null || !cache.LastSelHaloKey.Equals(selKey))
            {
                cache.LastSelHaloKey = selKey;
                cache.CachedSelHaloGeometry = CreateShapeGeometry(selBounds, look.Shape, corners, handDrawn, seed);
            }

            context.DrawGeometry(SelectionHalo(), null, cache.CachedSelHaloGeometry);
        }

        // 3. Build Base Geometry for Room Shape (Cached)
        var baseKey = new GeometryKey(bounds, look.Shape, tl, tr, br, bl, handDrawn);
        if (cache.CachedGeometry == null || !cache.LastBaseKey.Equals(baseKey))
        {
            cache.LastBaseKey = baseKey;
            cache.CachedGeometry = CreateShapeGeometry(bounds, look.Shape, corners, handDrawn, seed);
        }
        var geometry = cache.CachedGeometry;

        // 4. Determine Primary Fill Brush
        var fillBrush = ResolveRoomFillBrush(look);

        // 5. Determine Border Pen
        var borderColor = look.RoomBorderColor != CoreColor.Transparent ? look.RoomBorderColor : Settings.Color[CoreColors.Border];
        var dashStyle = look.BorderStyle.ToDashStyle();
        var borderPen = borderColor.ToPen(Settings.LineWidth, dashStyle);

        // 6. Draw Primary Fill & Base Geometry
        // Legacy Room.cs:803 `BorderStyle != BorderDashStyle.None` guards the whole fill/second fill/dark/border block,
        // so a room with no border style draws only its text (I-025 R4, spiral "Fall to Carriage").
        var drawBody = look.BorderStyle != BorderDashStyle.None;
        if (drawBody) context.DrawGeometry(fillBrush, borderPen, geometry);

        // 7. Draw Second Fill (if configured)
        if (drawBody && look.SecondFillColor != CoreColor.Transparent && !string.IsNullOrEmpty(look.SecondFillLocation))
        {
            if (cache.CachedSecondFillGeometry == null
                || cache.LastSecondFillLoc != look.SecondFillLocation
                || !cache.LastSecondFillBounds.Equals(bounds))
            {
                var poly = GetSecondFillPolygon(bounds, look.SecondFillLocation);
                if (poly != null && poly.Length > 0)
                {
                    cache.CachedSecondFillGeometry = DrawingAdapters.ToPolygonGeometry(poly, true);
                    cache.LastSecondFillLoc = look.SecondFillLocation;
                    cache.LastSecondFillBounds = bounds;
                }
                else
                {
                    cache.CachedSecondFillGeometry = null;
                }
            }

            if (cache.CachedSecondFillGeometry != null)
            {
                using (context.PushGeometryClip(geometry))
                {
                    context.DrawGeometry(look.SecondFillColor.ToBrush(), null, cache.CachedSecondFillGeometry);
                }
            }
        }

        // 8. Room properties' marks: Dark's corner (as Trizbort always drew it) and any others the room has, each as
        //    the map's list says (corner, edge band, pattern or badge). Lee, 29 Nov 2026.
        if (drawBody)
        {
            var border = Settings.Color[CoreColors.Border];
            if (look.IsDark)
            {
                var dark = Settings.FindRoomProperty(RoomProperty.Dark) ?? RoomProperties.Defaults()[0];
                RoomPropertyMarks.Draw(context, dark, bounds, geometry, border, look.Shape, corners, Settings.DarknessStripeSize, Settings.MarkProminence);
            }

            foreach (var name in look.Properties)
                if (Settings.FindRoomProperty(name) is { } property)
                    RoomPropertyMarks.Draw(context, property, bounds, geometry, border, look.Shape, corners, Settings.DarknessStripeSize, Settings.MarkProminence);
        }

        // 8b. Little signs in the top left corner: the start room (green "play"), and automap doesn't map from here
        //     (amber "no entry"). Hovering over one explains it (RoomBadge).
        foreach (var badge in RoomBadges.Of(room))
        {
            DrawBadge(context, badge);
        }

        // 9. Draw Hover Adorner
        if (isHover && !isSelected)
        {
            var hoverPen = Settings.Color[CoreColors.HoverLine].ToPen(Settings.LineWidth + 1.0);
            context.DrawGeometry(null, hoverPen, geometry);
        }

        // 10. Draw Room Text (Name, Subtitle, Objects)
        DrawRoomText(room, context, bounds, cache, inside);

        // 11. Validation: red cross through the room when it breaks a project rule.
        room.CheckValidation();
        if (!room.Valid())
        {
            var crossPen = new Pen(Brushes.Red, 2.0);
            context.DrawLine(crossPen, new AvaloniaPoint(bounds.Left, bounds.Top), new AvaloniaPoint(bounds.Right, bounds.Bottom));
            context.DrawLine(crossPen, new AvaloniaPoint(bounds.Right, bounds.Top), new AvaloniaPoint(bounds.Left, bounds.Bottom));
        }
    }

    private static readonly IBrush _automapPauseFill = new SolidColorBrush(AvaloniaColor.FromArgb(230, 0xFF, 0xF4, 0xDC));
    private static readonly IPen _automapPausePen = new Pen(new SolidColorBrush(AvaloniaColor.FromRgb(0xE0, 0xA0, 0x30)), 1.6);
    private static readonly IBrush _startFill = new SolidColorBrush(AvaloniaColor.FromArgb(230, 0xE6, 0xF7, 0xE6));
    private static readonly IPen _startPen = new Pen(new SolidColorBrush(AvaloniaColor.FromRgb(0x3C, 0xA0, 0x4C)), 1.6);
    private static readonly IBrush _startMark = new SolidColorBrush(AvaloniaColor.FromRgb(0x3C, 0xA0, 0x4C));

    /// <summary>
    ///   The room automap thinks the player is in, while it runs (null otherwise): drawn with a glow, apart from the
    ///   selection, and a token on its corner (HereToken). Set by the map before drawing.
    /// </summary>
    internal static Room? AutomapRoom { get; set; }

    private static readonly IBrush _movesFill = new SolidColorBrush(AvaloniaColor.FromArgb(230, 0xE3, 0xEE, 0xFB));
    private static readonly IPen _movesPen = new Pen(new SolidColorBrush(AvaloniaColor.FromRgb(0x3A, 0x72, 0xC4)), 1.6);
    private static readonly IBrush _movesMark = new SolidColorBrush(AvaloniaColor.FromRgb(0x3A, 0x72, 0xC4));

    /// <summary>
    ///   A sign in a room's corner: the start room's green circle with a "play" triangle, or the amber "no entry"
    ///   circle with a bar through it on a room automap doesn't map from (a maze, a lift).
    /// </summary>
    internal static void DrawBadge(AvaloniaDrawingContext context, RoomBadge badge)
    {
        var radius = (double)badge.Radius;
        var centre = new AvaloniaPoint(badge.Centre.X, badge.Centre.Y);
        switch (badge.Kind)
        {
            case RoomBadgeKind.StartRoom:
            {
                context.DrawEllipse(_startFill, _startPen, centre, radius, radius);
                var size = radius * 0.55;
                var triangle = new StreamGeometry();
                using (var g = triangle.Open())
                {
                    g.BeginFigure(new AvaloniaPoint(centre.X - size * 0.7, centre.Y - size), true);
                    g.LineTo(new AvaloniaPoint(centre.X + size, centre.Y));
                    g.LineTo(new AvaloniaPoint(centre.X - size * 0.7, centre.Y + size));
                    g.EndFigure(true);
                }

                context.DrawGeometry(_startMark, null, triangle);
                break;
            }
            case RoomBadgeKind.Moves:
            {
                // a lift's buttons: a little triangle up, and one down
                context.DrawEllipse(_movesFill, _movesPen, centre, radius, radius);
                var size = radius * 0.45;
                var gap = radius * 0.12;
                var arrows = new StreamGeometry();
                using (var g = arrows.Open())
                {
                    g.BeginFigure(new AvaloniaPoint(centre.X, centre.Y - gap - size), true);
                    g.LineTo(new AvaloniaPoint(centre.X + size, centre.Y - gap));
                    g.LineTo(new AvaloniaPoint(centre.X - size, centre.Y - gap));
                    g.EndFigure(true);
                    g.BeginFigure(new AvaloniaPoint(centre.X, centre.Y + gap + size), true);
                    g.LineTo(new AvaloniaPoint(centre.X - size, centre.Y + gap));
                    g.LineTo(new AvaloniaPoint(centre.X + size, centre.Y + gap));
                    g.EndFigure(true);
                }

                context.DrawGeometry(_movesMark, null, arrows);
                break;
            }
            default:
            {
                context.DrawEllipse(_automapPauseFill, _automapPausePen, centre, radius, radius);
                var offset = radius * 0.7071;
                context.DrawLine(_automapPausePen,
                    new AvaloniaPoint(centre.X - offset, centre.Y + offset),
                    new AvaloniaPoint(centre.X + offset, centre.Y - offset));
                break;
            }
        }
    }

    public static CoreVector[]? GetSecondFillPolygon(CoreRect bounds, string? location)
    {
        if (string.IsNullOrWhiteSpace(location)) return null;

        var leftCenter = bounds.GetCorner(CompassPoint.West);
        var rightCenter = bounds.GetCorner(CompassPoint.East);
        var topCenter = bounds.GetCorner(CompassPoint.North);
        var bottomCenter = bounds.GetCorner(CompassPoint.South);
        var topLeft = bounds.GetCorner(CompassPoint.NorthWest);
        var topRight = bounds.GetCorner(CompassPoint.NorthEast);
        var bottomLeft = bounds.GetCorner(CompassPoint.SouthWest);
        var bottomRight = bounds.GetCorner(CompassPoint.SouthEast);

        return location.ToLowerInvariant() switch
        {
            // Vertex order follows the legacy Room.Draw segment start points.
            "bottom" => [leftCenter, rightCenter, bottomRight, bottomLeft],
            "bottomright" => [bottomLeft, topRight, bottomRight],
            "bottomleft" => [bottomRight, topLeft, bottomLeft],
            "left" => [topCenter, topLeft, bottomLeft, bottomCenter],
            "right" => [topCenter, topRight, bottomRight, bottomCenter],
            "topright" => [topLeft, topRight, bottomRight],
            "topleft" => [topLeft, topRight, bottomLeft],
            "top" => [leftCenter, rightCenter, topRight, topLeft],
            _ => null
        };
    }

    /// <summary>
    /// The dark-room marker triangle in the top-right corner, sized as in legacy Room.cs:889-917
    /// (stripe size, or shape-specific fractions for ellipse, rounded and octagonal rooms).
    /// </summary>
    internal static CoreVector[] GetDarknessTriangle(CoreRect bounds, RoomShape shape, CornerRadii? corners, float stripeSize)
    {
        var dx = stripeSize;
        var dy = stripeSize;
        if (shape == RoomShape.Ellipse)
        {
            dy = 2 * bounds.Height / 5;
            dx = 2 * bounds.Width / 5;
        }
        else if (shape == RoomShape.RoundedCorners)
        {
            if (corners != null && corners.TopRight > 2 * stripeSize)
                dy = dx = (float)corners.TopRight / 2;
        }
        else if (shape == RoomShape.Octagonal)
        {
            dx = bounds.Width * 7 / 20;
            dy = bounds.Height * 7 / 20;
        }

        var topRight = bounds.GetCorner(CompassPoint.NorthEast);
        return
        [
            topRight,
            new CoreVector(topRight.X - dx, topRight.Y),
            new CoreVector(topRight.X, topRight.Y + dy)
        ];
    }

    private static Region? ResolveRegion(Room room)
    {
        var regionName = string.IsNullOrWhiteSpace(room.Region) ? Region.DefaultRegion : room.Region;
        return Settings.Regions.Find(r =>
            string.Equals(r.RegionName, regionName, StringComparison.OrdinalIgnoreCase)) ??
            Settings.Regions.Find(r => string.Equals(r.RegionName, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Room name colour: the room's own colour, otherwise the region's text colour (legacy Room.cs:913-916).
    /// </summary>
    internal static CoreColor ResolveRoomNameColor(Room room)
    {
        if (room.RoomNameColor != CoreColor.Transparent) return room.RoomNameColor;
        var region = ResolveRegion(room);
        return region != null ? region.TextColor : Settings.Color[CoreColors.SmallText];
    }

    /// <summary>
    /// Legacy TextBlock.RebuildCachedLayout (TextBlock.cs:131-205): single-line text wraps only at spaces
    /// (and at dashes when <paramref name="splitDashes"/>); a word wider than the box stays on one line.
    /// </summary>
    internal static string WrapLikeLegacy(string text, double maxWidth, Func<string, double> measure, bool splitDashes)
    {
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        if (text.IndexOf('\n') != -1 || maxWidth <= 0 || measure(text) <= maxWidth) return text;

        var spaceLength = (float)(measure("M M") - measure("M") * 2);
        var hyphenLength = (float)measure("-");

        var step1 = new List<(string Text, float Length)>();
        foreach (var word in text.Split(new[] { " " }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (step1.Count != 0) step1.Add((" ", spaceLength));
            step1.Add((word, (float)measure(word)));
        }

        var words = new List<(string Text, float Length)>();
        foreach (var item in step1.Where(p => !string.IsNullOrWhiteSpace(p.Text)))
        {
            var splits = splitDashes ? item.Text.Split('-') : new[] { item.Text };
            if (splits.Length > 1)
            {
                var list = new List<(string Text, float Length)>();
                foreach (var part in splits)
                {
                    if (words.Count != 0 && list.Count == 0) list.Add((" ", spaceLength));
                    else if (list.Count != 0 && splitDashes) list.Add(("-", hyphenLength));
                    list.Add((part, (float)measure(part)));
                }
                words.AddRange(list);
            }
            else
            {
                if (words.Count != 0) words.Add((" ", spaceLength));
                words.Add((splits[0], (float)measure(splits[0])));
            }
        }

        var lineLength = 0.0f;
        var total = string.Empty;
        var line = string.Empty;
        foreach (var word in words)
        {
            if (word.Text != " " && word.Length > Math.Max(0, maxWidth - lineLength) && lineLength > 0)
            {
                if (line.Length > 0)
                {
                    if (total.Length > 0) total += "\n";
                    total += line;
                    lineLength = word.Length + spaceLength;
                    line = word.Text;
                }
            }
            else
            {
                line += word.Text;
                lineLength += word.Length + spaceLength;
            }
        }

        if (line.Length > 0)
        {
            if (total.Length > 0) total += "\n";
            total += line;
        }

        return total;
    }

    private static FormattedText BuildWrappedText(string text, double maxWidth, Typeface typeface, double size, IBrush brush, bool splitDashes)
    {
        double Measure(string s) => new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, Brushes.Black).WidthIncludingTrailingWhitespace;

        var wrapped = WrapLikeLegacy(text, maxWidth, Measure, splitDashes);
        var lines = wrapped.Split('\n').Select(l => l.TrimEnd(' '));
        var formatted = new FormattedText(string.Join("\n", lines), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, brush)
        {
            TextAlignment = TextAlignment.Center
        };
        // No wrapping inside the layout: width is the widest line so each line is centred on it.
        formatted.MaxTextWidth = formatted.WidthIncludingTrailingWhitespace + 1;
        return formatted;
    }

    internal static IBrush ResolveRoomFillBrush(Room room)
    {
        return ResolveRoomFillColor(room).ToBrush();
    }

    private static CoreColor ResolveRoomFillColor(Room room)
    {
        if (room.RoomFillColor != CoreColor.Transparent)
        {
            return room.RoomFillColor;
        }

        var regionObj = ResolveRegion(room);

        if (regionObj != null && regionObj.RColor != CoreColor.Transparent)
        {
            return regionObj.RColor;
        }

        return Settings.Color[CoreColors.Canvas];
    }

    /// <summary>The room whose style <paramref name="room" /> is drawn in: the room it's a copy of, or itself.</summary>
    internal static Room Look(Room room) => room.ReferenceRoom ?? room;

    private static void DrawRoomText(Room room, AvaloniaDrawingContext context, CoreRect bounds, RoomTextCache cache,
        InsideList? inside = null)
    {
        var look = Look(room);
        var textBounds = bounds;
        if (look.Shape == RoomShape.Ellipse)
            textBounds.Inflate(-11.5f, -11.5f);
        else
            textBounds.Inflate(-5, -5);

        if (textBounds.Width <= 0 || textBounds.Height <= 0) return;

        // a portal reads "To Front Porch"; a moving room's stop is the room itself, so it keeps its own name
        var nameText = room.IsPortal ? "To" : (room.Name ?? string.Empty);
        var subtitleText = room.IsPortal ? (room.ReferenceRoom?.Name ?? string.Empty) : (room.SubTitle ?? string.Empty);

        var nameFont = Settings.RoomFontMetadata;
        // Legacy Room.cs:912-916: name (and, for reference rooms, subtitle) colour is the room colour or the region text colour.
        var nameColor = ResolveRoomNameColor(look);

        var hasSubtitle = !string.IsNullOrWhiteSpace(subtitleText);
        var subFont = Settings.SubtitleFontMetadata;
        var subColor = room.IsPortal
            ? nameColor
            : (look.RoomSubtitleColor != CoreColor.Transparent ? look.RoomSubtitleColor : Settings.Color[CoreColors.Subtitle]);

        var isCacheValid = cache.LastName == nameText
                           && cache.LastSubtitle == subtitleText
                           && cache.LastNameFontName == nameFont.Name
                           && cache.LastNameFontStyle == (int)nameFont.Style
                           && Math.Abs(cache.LastNameFontSize - nameFont.Size) < 0.01f
                           && cache.LastSubFontName == subFont.Name
                           && cache.LastSubFontStyle == (int)subFont.Style
                           && Math.Abs(cache.LastSubFontSize - subFont.Size) < 0.01f
                           && cache.LastNameColor == (uint)nameColor.ToArgb()
                           && cache.LastSubColor == (uint)subColor.ToArgb()
                           && cache.LastBounds.Equals(textBounds);

        if (!isCacheValid)
        {
            cache.LastName = nameText;
            cache.LastSubtitle = subtitleText;
            cache.LastNameFontName = nameFont.Name;
            cache.LastNameFontStyle = (int)nameFont.Style;
            cache.LastNameFontSize = nameFont.Size;
            cache.LastSubFontName = subFont.Name;
            cache.LastSubFontStyle = (int)subFont.Style;
            cache.LastSubFontSize = subFont.Size;
            cache.LastNameColor = (uint)nameColor.ToArgb();
            cache.LastSubColor = (uint)subColor.ToArgb();
            cache.LastBounds = textBounds;

            var nameTypeface = nameFont.ToTypeface();
            var nameBrush = nameColor.ToBrush();
            var subTypeface = subFont.ToTypeface();
            var subBrush = subColor.ToBrush();

            // Legacy TextBlock.Draw wraps only at word boundaries and clips to the box (TextBlock.cs:84-86, 131-205).
            var splitDashes = Settings.WrapTextAtDashes;
            cache.CachedName = !string.IsNullOrEmpty(nameText)
                ? BuildWrappedText(nameText, textBounds.Width, nameTypeface, nameFont.Size, nameBrush, splitDashes)
                : null;

            cache.CachedSubtitle = hasSubtitle
                ? BuildWrappedText(subtitleText, textBounds.Width, subTypeface, subFont.Size, subBrush, splitDashes)
                : null;

            cache.CachedTextHeight = (cache.CachedName?.Height ?? 0) + (cache.CachedSubtitle?.Height ?? 0);
            cache.CachedNameX = cache.CachedName != null
                ? textBounds.Left + (textBounds.Width - cache.CachedName.MaxTextWidth) / 2.0
                : textBounds.Left;
            cache.CachedSubtitleX = cache.CachedSubtitle != null
                ? textBounds.Left + (textBounds.Width - cache.CachedSubtitle.MaxTextWidth) / 2.0
                : textBounds.Left;
        }

        // centred in the room, or above an object list inside it
        var inBottom = inside != null
            ? ObjectListPlacement.Bounds(bounds, inside.Spot, inside.Width, inside.Height, ListRight(room), ListDown(room) - inside.Lift).Top - 2
            : textBounds.Bottom;
        var startY = textBounds.Top + Math.Max(0, (inBottom - textBounds.Top - cache.CachedTextHeight) / 2.0);
        using (context.PushClip(new global::Avalonia.Rect(textBounds.Left, textBounds.Top, textBounds.Width, textBounds.Height)))
        {
            if (cache.CachedName != null)
            {
                if (TextRenderingGate.IsEnabled) context.DrawText(cache.CachedName, new AvaloniaPoint(cache.CachedNameX, startY));
                startY += cache.CachedName.Height;
            }

            if (cache.CachedSubtitle != null)
            {
                if (TextRenderingGate.IsEnabled) context.DrawText(cache.CachedSubtitle, new AvaloniaPoint(cache.CachedSubtitleX, startY));
            }
        }

        // Draw Objects List
        if (!string.IsNullOrEmpty(room.Objects))
        {
            if (inside != null) DrawInsideList(room, context, bounds, inside);
            else DrawObjectsList(room, context, bounds, cache);
        }
    }

    /// <summary>An object list inside a room, laid out: its place, its columns, and how tall the room must be for it.</summary>
    private sealed record InsideList(ObjectListSpot Spot, IReadOnlyList<FormattedText> Columns, float ColumnWidth,
        float Width, float Height, float Needed, float Lift);

    private static float ListRight(Room room) => room.ObjectsPlaced && room.ObjectsCustomPosition ? room.ObjectsCustomPositionRight : 0;
    private static float ListDown(Room room) => room.ObjectsPlaced && room.ObjectsCustomPosition ? room.ObjectsCustomPositionDown : 0;

    /// <summary>
    ///     Lays out an object list that goes inside <paramref name="room" /> (null when it has none, or it goes beside it):
    ///     under the name and subtitle, in as few columns as fit the free height (up to as many as the width allows, at
    ///     most three) when the room uses columns.
    /// </summary>
    private static InsideList? LayInside(Room room, CoreRect bounds)
    {
        if (string.IsNullOrWhiteSpace(room.Objects)) return null;
        var spot = room.ObjectsPlaced ? new ObjectListSpot(room.ObjectsPosition, room.ObjectsInside) : ObjectListSpot.Default;
        if (!spot.Inside) return null;
        var display = ObjectList.FormatForDisplay(room.Objects);
        if (string.IsNullOrWhiteSpace(display)) return null;
        spot = spot.Normalised();

        var look = Look(room);
        var pad = look.Shape == RoomShape.Ellipse ? 11.5f : 5f;
        var gap = Math.Max(pad, Settings.ObjectListOffsetFromRoom);
        var width = bounds.Width - pad * 2;

        // the name and subtitle above it, wrapped as they're drawn
        var nameFont = Settings.RoomFontMetadata;
        var subFont = Settings.SubtitleFontMetadata;
        var splitDashes = Settings.WrapTextAtDashes;
        var nameText = room.IsPortal ? "To" : room.Name ?? string.Empty;
        var subText = room.IsPortal ? room.ReferenceRoom?.Name ?? string.Empty : room.SubTitle ?? string.Empty;
        double nameHeight = 0;
        if (!string.IsNullOrEmpty(nameText))
            nameHeight += BuildWrappedText(nameText, width, nameFont.ToTypeface(), nameFont.Size, Brushes.Black, splitDashes).Height;
        if (!string.IsNullOrWhiteSpace(subText))
            nameHeight += BuildWrappedText(subText, width, subFont.ToTypeface(), subFont.Size, Brushes.Black, splitDashes).Height;

        var objFont = Settings.ObjectFontMetadata;
        var objColor = room.RoomObjectTextColor != CoreColor.Transparent ? room.RoomObjectTextColor : Settings.Color[CoreColors.SmallText];
        var brush = objColor.ToBrush();
        var lines = display.Replace("\r", string.Empty).Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        FormattedText Text(IEnumerable<string> part) =>
            new(string.Join("\n", part), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, objFont.ToTypeface(), objFont.Size, brush);
        var whole = Text(lines);
        var lineHeight = whole.Height / Math.Max(1, lines.Count);
        var columnWidth = (float)whole.WidthIncludingTrailingWhitespace;
        var free = bounds.Height - pad - gap - nameHeight - 4;
        var count = ObjectListPlacement.ColumnsFor(lines.Count, columnWidth, lineHeight, width, free, room.ObjectsUseColumns);
        var rows = (int)Math.Ceiling(lines.Count / (double)count);
        var columns = Enumerable.Range(0, count).Select(c => lines.Skip(c * rows).Take(rows)).Where(c => c.Any()).Select(Text).ToList();
        var listWidth = columnWidth * columns.Count + ObjectListPlacement.ColumnGap * (columns.Count - 1);
        var listHeight = (float)(rows * lineHeight);
        var needed = (float)(pad + nameHeight + 4 + listHeight + gap);

        // a mark at the bottom of the room (a badge in the corner the list is in, a band along the bottom): the list
        // goes above it, and a room that grows grows by that much more (Lee, 30 Nov 2026)
        var drawn = room.GrowsForObjects && needed > bounds.Height ? new CoreRect(bounds.X, bounds.Y, bounds.Width, needed) : bounds;
        var at = ObjectListPlacement.Bounds(drawn, spot, listWidth, listHeight, ListRight(room), ListDown(room));
        var list = new global::Avalonia.Rect(at.X, at.Y, at.Width, at.Height);
        float lift = 0;
        foreach (var mark in RoomPropertyMarks.Of(room))
            if (RoomPropertyMarks.Footprint(mark, drawn, Settings.DarknessStripeSize, Settings.MarkProminence) is { } footprint &&
                // a mark in the bottom half of the room (one taller than the list starts above it: Lee, 30 Nov 2026)
                footprint.Intersects(list) && footprint.Center.Y > drawn.Y + drawn.Height / 2)
                lift = Math.Max(lift, (float)(list.Bottom - footprint.Top + 2));

        return new InsideList(spot, columns, columnWidth, listWidth, listHeight, needed + lift, lift);
    }

    private static void DrawInsideList(Room room, AvaloniaDrawingContext context, CoreRect bounds, InsideList inside)
    {
        var at = ObjectListPlacement.Bounds(bounds, inside.Spot, inside.Width, inside.Height, ListRight(room),
            ListDown(room) - inside.Lift);
        room.ObjectListBounds = at;
        room.ObjectsDrawnAt = inside.Spot.Side;
        room.ObjectsDrawnInside = true;
        if (!TextRenderingGate.IsEnabled) return;
        var align = ObjectListPlacement.TextAlignment(inside.Spot);
        var x = (double)at.Left;
        foreach (var column in inside.Columns)
        {
            // one column lines up as its place does; several are each left-aligned
            if (inside.Columns.Count == 1)
            {
                column.MaxTextWidth = Math.Max(1, inside.ColumnWidth + 1);
                column.TextAlignment = align switch { 0 => TextAlignment.Center, 1 => TextAlignment.Right, _ => TextAlignment.Left };
            }

            context.DrawText(column, new AvaloniaPoint(x, at.Top));
            x += inside.ColumnWidth + ObjectListPlacement.ColumnGap;
        }
    }

    /// <summary>
    ///     What an automatic object list must keep clear of, near a room: the joins' segments and the other rooms and
    ///     object lists. Set by the map canvas for each frame; null (no avoidance) elsewhere, such as image export.
    /// </summary>
    public static Func<Room, (IReadOnlyList<CoreLineSegment> Segments, IReadOnlyList<CoreRect> Obstacles)>? ObjectListObstacles { get; set; }

    private static void DrawObjectsList(Room room, AvaloniaDrawingContext context, CoreRect bounds, RoomTextCache cache)
    {
        var displayText = ObjectList.FormatForDisplay(room.Objects);
        if (string.IsNullOrWhiteSpace(displayText))
        {
            room.ObjectListBounds = null;
            return;
        }

        var objFont = Settings.ObjectFontMetadata;
        var objColor = room.RoomObjectTextColor != CoreColor.Transparent
            ? room.RoomObjectTextColor
            : Settings.Color[CoreColors.SmallText];

        // the text itself is kept while it, its font and its colour stay the same
        var isTextCacheValid = cache.LastObjectsText == displayText
                               && cache.LastObjFontName == objFont.Name
                               && cache.LastObjFontStyle == (int)objFont.Style
                               && Math.Abs(cache.LastObjectFontSize - objFont.Size) < 0.01f
                               && cache.LastObjectColor == (uint)objColor.ToArgb();
        if (!isTextCacheValid || cache.CachedObjects == null)
        {
            cache.LastObjectsText = displayText;
            cache.LastObjFontName = objFont.Name;
            cache.LastObjFontStyle = (int)objFont.Style;
            cache.LastObjectFontSize = objFont.Size;
            cache.LastObjectColor = (uint)objColor.ToArgb();
            var formatted = new FormattedText(
                displayText,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                objFont.ToTypeface(),
                objFont.Size,
                objColor.ToBrush())
            {
                TextAlignment = TextAlignment.Left
            };
            formatted.ConstrainToNaturalWidth();
            cache.CachedObjects = formatted;
        }

        var text = cache.CachedObjects;
        var width = (float)text.Width;
        var height = (float)text.Height;

        // placed by hand: where it was put; automatic: the default spot, or the first one clear of what's around it
        ObjectListSpot spot;
        float right = 0, down = 0;
        if (room.ObjectsPlaced)
        {
            spot = new ObjectListSpot(room.ObjectsPosition, room.ObjectsInside);
            if (room.ObjectsCustomPosition)
            {
                right = room.ObjectsCustomPositionRight;
                down = room.ObjectsCustomPositionDown;
            }
        }
        else
        {
            spot = ObjectListSpot.Default;
            if (!spot.Inside && ObjectListObstacles?.Invoke(room) is { } around)
                spot = ObjectListPlacement.Choose(bounds, width, height, spot, around.Segments, around.Obstacles);
        }

        var at = ObjectListPlacement.Bounds(bounds, spot, width, height, right, down);
        var alignment = ObjectListPlacement.TextAlignment(spot) switch
        {
            0 => TextAlignment.Center,
            1 => TextAlignment.Right,
            _ => TextAlignment.Left
        };
        // set only when it changes: setting it lays the text out again
        if (text.TextAlignment != alignment) text.TextAlignment = alignment;
        room.ObjectListBounds = at;
        room.ObjectsDrawnAt = spot.Side;
        room.ObjectsDrawnInside = spot.Inside;

        // right-aligned text is laid out from the left of its own width
        if (TextRenderingGate.IsEnabled) context.DrawText(text, new AvaloniaPoint(at.Left, at.Top));
    }
}
