using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Trizbort.Domain.Elements;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreRect = Trizbort.Domain.Misc.Rect;

namespace Trizbort.Avalonia.Drawing;

/// <summary>
///   Draws a room property's mark on a room: a shaded corner, a band along an edge, a pattern over the room, or a
///   badge. Marks go on top of the room's fill and inside its outline, and never change its fill or border colour, so
///   regions and room styles still decide those. Dark keeps the original Trizbort corner. Lee, 29 Nov 2026.
/// </summary>
public static class RoomPropertyMarks
{
    /// <summary>How much bigger and heavier a mark is at <paramref name="prominence" />: a quarter more a step.</summary>
    public static double Weight(int prominence) => Math.Pow(1.25, prominence);

    /// <summary>How solid a mark is at <paramref name="prominence" />: fainter steps fade it; bolder ones don't.</summary>
    public static double Strength(int prominence) => prominence < 0 ? Math.Max(0.4, 1 + 0.2 * prominence) : 1;

    /// <summary>
    ///   Draws <paramref name="property" />'s mark in <paramref name="bounds" />, clipped to the room's outline, as
    ///   prominent as the theme says (<paramref name="prominence" />: 0 as designed, more for bolder, less for fainter).
    /// </summary>
    public static void Draw(DrawingContext context, RoomProperty property, CoreRect bounds, Geometry outline, CoreColor border,
        RoomShape shape, CornerRadii? corners, float darkCornerSize, int prominence = 0)
    {
        using (context.PushOpacity(Strength(prominence)))
            DrawMark(context, property, bounds, outline, border, shape, corners, darkCornerSize, Weight(prominence));
    }

    private static void DrawMark(DrawingContext context, RoomProperty property, CoreRect bounds, Geometry outline, CoreColor border,
        RoomShape shape, CornerRadii? corners, float darkCornerSize, double weight)
    {
        var color = property.ColorOr(border);
        var brush = color.ToBrush();
        var r = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        var size = Math.Clamp(property.Size * weight, 2, Math.Max(2, Math.Min(r.Width, r.Height) / 2));

        if (property.Mark == PropertyMark.Badge)
        {
            DrawBadge(context, property, r, color, size);
            return;
        }

        using (context.PushGeometryClip(outline))
        {
            switch (property.Mark)
            {
                case PropertyMark.Corner when property.IsDark && property.Corner == MarkCorner.TopRight:
                    // the original dark-room corner, sized by shape as Trizbort always did
                    var tri = RoomDrawingAdapter.GetDarknessTriangle(bounds, shape, corners, darkCornerSize);
                    context.DrawGeometry(brush, null, Polygon(tri.Select(v => new Point(v.X, v.Y)).ToArray()));
                    break;
                case PropertyMark.Corner:
                    var s = property.IsDark ? Math.Clamp(darkCornerSize, 2, Math.Min(r.Width, r.Height) / 2) : size;
                    context.DrawGeometry(brush, null, CornerTriangle(r, property.Corner, s));
                    break;
                case PropertyMark.EdgeBand:
                    DrawBand(context, property, r, color, size);
                    break;
                case PropertyMark.Pattern:
                    DrawPattern(context, property.Pattern, r, color, Math.Clamp(property.Size, 6, 40), weight);
                    break;
            }
        }
    }

    /// <summary>
    ///   Where <paramref name="property" />'s mark sits solidly on a room drawn at <paramref name="bounds" />: a badge's
    ///   box, a corner's square, an edge band's strip. A pattern covers the whole room lightly, so it has none (null).
    ///   An object list inside the room keeps clear of these (Lee, 30 Nov 2026).
    /// </summary>
    public static Rect? Footprint(RoomProperty property, CoreRect bounds, float darkCornerSize, int prominence)
    {
        var r = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        var size = Math.Clamp(property.Size * Weight(prominence), 2, Math.Max(2, Math.Min(r.Width, r.Height) / 2));
        Rect AtCorner(double s, double inset) => property.Corner switch
        {
            MarkCorner.TopLeft => new Rect(r.X + inset, r.Y + inset, s, s),
            MarkCorner.TopRight => new Rect(r.Right - inset - s, r.Y + inset, s, s),
            MarkCorner.BottomLeft => new Rect(r.X + inset, r.Bottom - inset - s, s, s),
            _ => new Rect(r.Right - inset - s, r.Bottom - inset - s, s, s)
        };
        return property.Mark switch
        {
            PropertyMark.Badge => AtCorner(size, 4),
            PropertyMark.Corner => AtCorner(property.IsDark ? Math.Clamp(darkCornerSize, 2, Math.Min(r.Width, r.Height) / 2) : size, 0),
            PropertyMark.EdgeBand => property.Edge switch
            {
                MarkEdge.Top => new Rect(r.X, r.Y, r.Width, size),
                MarkEdge.Left => new Rect(r.X, r.Y, size, r.Height),
                MarkEdge.Right => new Rect(r.Right - size, r.Y, size, r.Height),
                _ => new Rect(r.X, r.Bottom - size, r.Width, size)
            },
            _ => null
        };
    }

    /// <summary>The marks a room shows: Dark's (when it's dark), then each of its properties the map lists.</summary>
    public static IEnumerable<RoomProperty> Of(Room room)
    {
        if (room.IsDark) yield return Settings.FindRoomProperty(RoomProperty.Dark) ?? RoomProperties.Defaults()[0];
        foreach (var name in room.Properties)
            if (Settings.FindRoomProperty(name) is { IsDark: false } property)
                yield return property;
    }

    public static Geometry CornerTriangle(Rect r, MarkCorner corner, double size)
    {
        return corner switch
        {
            MarkCorner.TopLeft => Polygon(r.TopLeft, r.TopLeft + new Vector(size, 0), r.TopLeft + new Vector(0, size)),
            MarkCorner.BottomLeft => Polygon(r.BottomLeft, r.BottomLeft + new Vector(size, 0), r.BottomLeft + new Vector(0, -size)),
            MarkCorner.BottomRight => Polygon(r.BottomRight, r.BottomRight + new Vector(-size, 0), r.BottomRight + new Vector(0, -size)),
            _ => Polygon(r.TopRight, r.TopRight + new Vector(-size, 0), r.TopRight + new Vector(0, size))
        };
    }

    private static void DrawBand(DrawingContext context, RoomProperty property, Rect r, CoreColor color, double thickness)
    {
        var horizontal = property.Edge is MarkEdge.Top or MarkEdge.Bottom;
        var band = property.Edge switch
        {
            MarkEdge.Top => new Rect(r.X, r.Y, r.Width, thickness),
            MarkEdge.Left => new Rect(r.X, r.Y, thickness, r.Height),
            MarkEdge.Right => new Rect(r.Right - thickness, r.Y, thickness, r.Height),
            _ => new Rect(r.X, r.Bottom - thickness, r.Width, thickness)
        };
        switch (property.Band)
        {
            case EdgeBandStyle.Solid:
                context.DrawRectangle(color.ToBrush(), null, band);
                break;
            case EdgeBandStyle.Dotted:
            {
                var pen = new Pen(color.ToBrush(), Math.Max(1.5, thickness / 3), new DashStyle(new double[] { 0.1, 2.2 }, 0), PenLineCap.Round);
                var mid = horizontal ? new Point(0, band.Center.Y) : new Point(band.Center.X, 0);
                if (horizontal) context.DrawLine(pen, new Point(band.X + 2, mid.Y), new Point(band.Right - 2, mid.Y));
                else context.DrawLine(pen, new Point(mid.X, band.Y + 2), new Point(mid.X, band.Bottom - 2));
                break;
            }
            default:
            {
                // two rows of waves
                var pen = new Pen(color.ToBrush(), Math.Max(1, thickness / 7));
                var wave = Math.Max(6, thickness * 1.2);
                for (var row = 0; row < 2; row++)
                {
                    var geometry = new StreamGeometry();
                    using (var g = geometry.Open())
                    {
                        if (horizontal)
                        {
                            var y = band.Y + band.Height * (row == 0 ? 0.3 : 0.75);
                            g.BeginFigure(new Point(band.X, y), false);
                            for (var x = band.X; x < band.Right; x += wave)
                                g.QuadraticBezierTo(new Point(x + wave / 2, y - thickness / 4), new Point(x + wave, y));
                        }
                        else
                        {
                            var x = band.X + band.Width * (row == 0 ? 0.3 : 0.75);
                            g.BeginFigure(new Point(x, band.Y), false);
                            for (var y = band.Y; y < band.Bottom; y += wave)
                                g.QuadraticBezierTo(new Point(x - thickness / 4, y + wave / 2), new Point(x, y + wave));
                        }

                        g.EndFigure(false);
                    }

                    context.DrawGeometry(null, pen, geometry);
                }

                break;
            }
        }
    }

    private static void DrawPattern(DrawingContext context, MarkPattern pattern, Rect r, CoreColor color, double spacing,
        double weight)
    {
        // bolder: heavier and more solid; the spacing stays, so the pattern still reads the same
        var faint = CoreColor.FromArgb((int)Math.Clamp(150 * weight, 60, 255), color.R, color.G, color.B).ToBrush();
        var pen = new Pen(faint, weight);
        switch (pattern)
        {
            case MarkPattern.Hatch:
                for (var d = -r.Height; d < r.Width; d += spacing)
                    context.DrawLine(pen, new Point(r.X + d, r.Bottom), new Point(r.X + d + r.Height, r.Y));
                break;
            case MarkPattern.Grid:
                for (var x = r.X + spacing / 2; x < r.Right; x += spacing) context.DrawLine(pen, new Point(x, r.Y), new Point(x, r.Bottom));
                for (var y = r.Y + spacing / 2; y < r.Bottom; y += spacing) context.DrawLine(pen, new Point(r.X, y), new Point(r.Right, y));
                break;
            case MarkPattern.Stars:
            {
                // scattered small stars, the same each time
                var random = new Random(7);
                var count = (int)(r.Width * r.Height / (spacing * spacing));
                for (var i = 0; i < count; i++)
                {
                    var p = new Point(r.X + random.NextDouble() * r.Width, r.Y + random.NextDouble() * r.Height);
                    var arm = (1 + random.NextDouble() * 1.5) * weight;
                    context.DrawLine(pen, p + new Vector(-arm, 0), p + new Vector(arm, 0));
                    context.DrawLine(pen, p + new Vector(0, -arm), p + new Vector(0, arm));
                }

                break;
            }
            default:
                for (var y = r.Y + spacing / 2; y < r.Bottom; y += spacing)
                for (var x = r.X + spacing / 2 + ((int)((y - r.Y) / spacing) % 2) * spacing / 2; x < r.Right; x += spacing)
                    context.DrawEllipse(faint, null, new Point(x, y), 1.4 * weight, 1.4 * weight);
                break;
        }
    }

    private static void DrawBadge(DrawingContext context, RoomProperty property, Rect r, CoreColor color, double size)
    {
        var inset = 4.0;
        var centre = property.Corner switch
        {
            MarkCorner.TopLeft => new Point(r.X + inset + size / 2, r.Y + inset + size / 2),
            MarkCorner.TopRight => new Point(r.Right - inset - size / 2, r.Y + inset + size / 2),
            MarkCorner.BottomLeft => new Point(r.X + inset + size / 2, r.Bottom - inset - size / 2),
            _ => new Point(r.Right - inset - size / 2, r.Bottom - inset - size / 2)
        };
        var box = new Rect(centre.X - size / 2, centre.Y - size / 2, size, size);
        if (property.BadgeShape == BadgeShape.Square) context.DrawRectangle(color.ToBrush(), null, box, 2, 2);
        else context.DrawEllipse(color.ToBrush(), null, centre, size / 2, size / 2);

        var text = (property.BadgeText ?? string.Empty).Trim();
        if (text.Length == 0) return;
        var light = color.GetBrightness() < 0.6 || color.R * 0.299 + color.G * 0.587 + color.B * 0.114 < 150;
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), size * 0.7,
            light ? Brushes.White : Brushes.Black);
        context.DrawText(formatted, new Point(centre.X - formatted.Width / 2, centre.Y - formatted.Height / 2));
    }

    private static Geometry Polygon(params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(points[0], true);
            for (var i = 1; i < points.Length; i++) g.LineTo(points[i]);
            g.EndFigure(true);
        }

        return geometry;
    }
}
