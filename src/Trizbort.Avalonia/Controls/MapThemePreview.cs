using Trizbort.Avalonia.Localisation;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Trizbort.Avalonia.Drawing;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CompassPoint = Trizbort.Domain.Misc.CompassPoint;
using CoreColor = System.Drawing.Color;
using CoreRect = Trizbort.Domain.Misc.Rect;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Controls;

/// <summary>The parts of the sample map that the theme designer lets you click and change.</summary>
public enum ThemeSampleElement
{
    None,
    Canvas,
    Room,
    RoomName,
    Subtitle,
    Objects,
    Join,
    JoinLabel,
    DarkCorner,
    EndRoom,
    SelectedRoom,
    HoverRoom
}

/// <summary>
///   A sample map drawn in a theme's look, without applying the theme: rooms with a subtitle and objects, a join with
///   its stalks, arrow and label, a dark room, and an end room, a selected room and one under the mouse, each labelled.
///   <see cref="Compact" /> draws a thumbnail. The Map Theme dialog clicks on its parts (<see cref="HitTest" />) to
///   change them and outlines the one chosen (<see cref="Selected" />). Lee, 29 Nov 2026.
/// </summary>
public class MapThemePreview : Control
{
    public static readonly StyledProperty<MapTheme?> LookProperty =
        AvaloniaProperty.Register<MapThemePreview, MapTheme?>(nameof(Look));

    public static readonly StyledProperty<bool> CompactProperty =
        AvaloniaProperty.Register<MapThemePreview, bool>(nameof(Compact));

    /// <summary>While the object list is dragged: a light box at every spot it can go (Lee, 30 Nov 2026).</summary>
    public static readonly StyledProperty<bool> ShowsObjectSpotsProperty =
        AvaloniaProperty.Register<MapThemePreview, bool>(nameof(ShowsObjectSpots));

    public bool ShowsObjectSpots
    {
        get => GetValue(ShowsObjectSpotsProperty);
        set => SetValue(ShowsObjectSpotsProperty, value);
    }

    public static readonly StyledProperty<ThemeSampleElement> SelectedProperty =
        AvaloniaProperty.Register<MapThemePreview, ThemeSampleElement>(nameof(Selected));

    // the sample, in map units; scaled to fit
    private const double SampleWidth = 470;
    private const double SampleHeight = 325;
    private const double CompactWidth = 440;
    private const double CompactHeight = 150;
    private const double SampleLeftRoom = 80;
    private const double SampleTopRoom = 40;

    // the Lighthouse's objects: enough to show columns inside it (Lee, 30 Nov 2026)
    private static string[] SampleObjects => Strings.Text("mapTheme.sample.objects", "lamp|brass key|sword|leaflet").Split('|');

    // the sample's words, in the app's language
    private static string Lighthouse_ => Strings.Text("mapTheme.sample.lighthouse", "Lighthouse");
    private static string Subtitle_ => Strings.Text("mapTheme.sample.subtitle", "top of the stairs");
    private static string Cellar_ => Strings.Text("mapTheme.sample.cellar", "Cellar");
    private static string East_ => Strings.Text("mapTheme.sample.east", "east");
    private static string EndRoom_ => Strings.Text("mapTheme.sample.endRoom", "End Room");
    private static string SelectedRoom_ => Strings.Text("mapTheme.sample.selectedRoom", "Selected Room");
    private static string HoverOver_ => Strings.Text("mapTheme.sample.hoverOver", "Hover over");
    private static string Key_ => Strings.Text("mapTheme.sample.key", "Key:");

    /// <summary>The Lighthouse as drawn: taller when its objects are inside and rooms grow to fit them.</summary>
    private CoreRect _lighthouse = Lighthouse;

    private static readonly CoreRect Lighthouse = new(40, 50, 130, 70);
    private static readonly CoreRect Cellar = new(300, 100, 130, 70);
    // under the mouse, selected, then the end room (Lee, 30 Nov 2026)
    private static readonly CoreRect Jetty = new(40, 205, 110, 50);
    private static readonly CoreRect Pier = new(185, 205, 110, 50);
    private static readonly CoreRect Beach = new(330, 205, 110, 50);

    // the key to the Cellar's marks, under the rooms
    private const double KeyTop = 292;

    private readonly Dictionary<ThemeSampleElement, Rect> _bounds = new();
    private readonly Dictionary<ThemeSampleElement, Rect> _also = new();
    private readonly List<Rect> _rooms = new();
    private Vector _offset;

    static MapThemePreview()
    {
        AffectsRender<MapThemePreview>(LookProperty, CompactProperty, SelectedProperty, ShowsObjectSpotsProperty);
    }

    public MapTheme? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public bool Compact
    {
        get => GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    /// <summary>The part outlined as chosen.</summary>
    public ThemeSampleElement Selected
    {
        get => GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    /// <summary>Raised after each drawing, when <see cref="BoundsOf" /> is up to date.</summary>
    public event EventHandler? Drawn;

    /// <summary>Screen pixels per map unit, as last drawn.</summary>
    public double Scale { get; private set; } = 1;

    /// <summary>Where a part was drawn, in this control's coordinates, as of the last render.</summary>
    public Rect BoundsOf(ThemeSampleElement element)
    {
        return _bounds.TryGetValue(element, out var rect) ? rect : default;
    }

    /// <summary>
    ///   Everywhere a part is drawn: the room's name and border are the Lighthouse's and the Cellar's too, as a change
    ///   to them is a change to every room (Lee, 29 Nov 2026). Clicking either chooses it; both are outlined.
    /// </summary>
    public IReadOnlyList<Rect> PartsOf(ThemeSampleElement element)
    {
        var parts = new List<Rect>();
        if (_bounds.TryGetValue(element, out var rect)) parts.Add(rect);
        if (_also.TryGetValue(element, out var more)) parts.Add(more);
        return parts;
    }

    /// <summary>Every sample room (with its caption), in this control's coordinates: where a toolbar shouldn't go.</summary>
    public IReadOnlyList<Rect> RoomBounds => _rooms;

    /// <summary>The part under a point: text first, then the dark corner, the join, a room, else the canvas.</summary>
    public ThemeSampleElement HitTest(Point point)
    {
        foreach (var element in new[]
                 {
                     ThemeSampleElement.RoomName, ThemeSampleElement.Subtitle, ThemeSampleElement.JoinLabel,
                     ThemeSampleElement.Objects, ThemeSampleElement.DarkCorner, ThemeSampleElement.Join,
                     ThemeSampleElement.EndRoom, ThemeSampleElement.SelectedRoom, ThemeSampleElement.HoverRoom,
                     ThemeSampleElement.Room
                 })
            if (PartsOf(element).Any(rect => rect.Contains(point)))
                return element;
        return new Rect(Bounds.Size).Contains(point) ? ThemeSampleElement.Canvas : ThemeSampleElement.None;
    }

    /// <summary>
    ///   The spot for an object list being dragged to <paramref name="dragged" /> (in this control): whichever of the
    ///   eight spots beside the room, or inside it, puts the list nearest where it's held. The gap stays as it is.
    /// </summary>
    public ObjectListSpot ObjectSpotFor(Rect dragged)
    {
        var at = new Point((dragged.Center.X - _offset.X) / Scale, (dragged.Center.Y - _offset.Y) / Scale);
        var size = new Size(dragged.Width / Scale, dragged.Height / Scale);
        var gap = Look?.ObjectListOffset ?? 0;
        return ObjectSpots.MinBy(spot =>
        {
            var r = ListBounds(spot, gap, size);
            var dx = r.X + r.Width / 2 - at.X;
            var dy = r.Y + r.Height / 2 - at.Y;
            return dx * dx + dy * dy;
        });
    }

    public override void Render(DrawingContext context)
    {
        _bounds.Clear();
        _also.Clear();
        _rooms.Clear();
        if (Look is not { } theme || Bounds.Width < 2 || Bounds.Height < 2) return;
        CoreColor Named(string name, CoreColor fallback) => SafeColor(() => theme.ColorOf(name, fallback), fallback);

        context.DrawRectangle(Named("canvas", CoreColor.White).ToBrush(), null, new Rect(Bounds.Size));

        var (width, height) = Compact ? (CompactWidth, CompactHeight) : (SampleWidth, SampleHeight);
        // the full sample leaves room left of and above the Lighthouse, so its object list can go there
        var left = Compact ? 0 : SampleLeftRoom;
        var top = Compact ? 0 : SampleTopRoom;
        width += left;
        height += top;
        var scale = Math.Min(Bounds.Width / width, Bounds.Height / height);
        Scale = scale;
        // thumbnails show only the top of the sample: the two rooms and their join
        var offset = new Vector((Bounds.Width - width * scale) / 2 + left * scale,
            (Bounds.Height - height * scale) / 2 + top * scale - (Compact ? 30 * scale : 0));
        _offset = offset;
        Rect ToControl(Rect r) => new(r.X * scale + offset.X, r.Y * scale + offset.Y, r.Width * scale, r.Height * scale);

        if (theme.GridVisible && theme.GridSize > 0)
        {
            var step = theme.GridSize * scale * 0.5;
            if (step >= 4)
            {
                var gridPen = new Pen(Named("grid", CoreColor.LightGray).ToBrush(), 1);
                for (var x = offset.X % step; x < Bounds.Width; x += step)
                    context.DrawLine(gridPen, new Point(Math.Round(x) + 0.5, 0), new Point(Math.Round(x) + 0.5, Bounds.Height));
                for (var gy = offset.Y % step; gy < Bounds.Height; gy += step)
                    context.DrawLine(gridPen, new Point(0, Math.Round(gy) + 0.5), new Point(Bounds.Width, Math.Round(gy) + 0.5));
            }
        }

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset)))
        {
            var border = Named("border", CoreColor.MidnightBlue);
            var line = Named("line", border);
            var (fill, roomText) = SafeRegion(theme);
            var lineWidth = Math.Clamp(theme.LineWidth, 0.5, 8) * (Compact ? 1.6 : 1);

            // a join from the lighthouse to the cellar: straight out of each room for the stalk, then across
            var stalk = Math.Clamp(theme.ConnectionStalkLength, 0, 60);
            var arrow = Math.Clamp(theme.ArrowSize, 4, 30);
            var from = new Point(Lighthouse.Right, Lighthouse.Y + Lighthouse.Height / 2);
            var to = new Point(Cellar.X, Cellar.Y + Cellar.Height / 2);
            var path = new StreamGeometry();
            using (var g = path.Open())
            {
                g.BeginFigure(from, false);
                g.LineTo(from + new Vector(stalk, 0));
                g.LineTo(to - new Vector(Math.Max(stalk, arrow), 0));
                g.LineTo(to - new Vector(arrow * 0.8, 0));
                g.EndFigure(false);
            }

            context.DrawGeometry(null, new Pen(line.ToBrush(), lineWidth, lineJoin: PenLineJoin.Round), path);
            var head = new StreamGeometry();
            using (var g = head.Open())
            {
                g.BeginFigure(to, true);
                g.LineTo(new Point(to.X - arrow, to.Y - arrow / 2));
                g.LineTo(new Point(to.X - arrow, to.Y + arrow / 2));
                g.EndFigure(true);
            }

            context.DrawGeometry(line.ToBrush(), null, head);
            _bounds[ThemeSampleElement.Join] = ToControl(new Rect(from, to).Inflate(new Thickness(0, 6)));

            // the Lighthouse's object list, laid out as a map does it: beside the room, or inside under its name
            var smallText = Named("smallText", border);
            var list = Compact ? null : LayList(theme, smallText);
            _lighthouse = list is { Inside: true } && Settings.ObjectsGrowRooms && list.Needed > Lighthouse.Height
                ? new CoreRect(Lighthouse.X, Lighthouse.Y, Lighthouse.Width, (float)list.Needed)
                : Lighthouse;
            var lighthouse = DrawRoom(context, theme, _lighthouse, fill, border, lineWidth, false, 3);
            DrawRoom(context, theme, Cellar, fill, border, lineWidth, true, 5);
            _bounds[ThemeSampleElement.Room] = ToControl(lighthouse);
            _bounds[ThemeSampleElement.DarkCorner] = ToControl(new Rect(Cellar.Right - 26, Cellar.Y, 26, 26));
            _rooms.Add(ToControl(lighthouse));
            _rooms.Add(ToControl(new Rect(Cellar.X, Cellar.Y, Cellar.Width, Cellar.Height)));
            _also[ThemeSampleElement.Room] = ToControl(new Rect(Cellar.X, Cellar.Y, Cellar.Width, Cellar.Height));
            // no start room sign: a theme doesn't change it (Lee, 29 Nov 2026)

            if (!Compact)
            {
                // the name and subtitle, centred in the room or above an object list inside it
                var nameText = Format(Lighthouse_, theme.RoomFont, roomText);
                var subText = Format(Subtitle_, theme.SubtitleFont, Named("subTitle", roomText));
                var listAt = ListBounds(list!.Spot, theme.ObjectListOffset, list.Size);
                var nameBottom = list.Inside ? listAt.Y - 2 : _lighthouse.Bottom - 5;
                var stackTop = _lighthouse.Y + 5 + Math.Max(0, (nameBottom - _lighthouse.Y - 5 - nameText.Height - subText.Height) / 2);
                _bounds[ThemeSampleElement.RoomName] = ToControl(DrawText(context, Lighthouse_, theme.RoomFont, roomText,
                    new CoreRect(_lighthouse.X, (float)stackTop, _lighthouse.Width, (float)nameText.Height), 0));
                _bounds[ThemeSampleElement.Subtitle] = ToControl(DrawText(context, Subtitle_, theme.SubtitleFont,
                    Named("subTitle", roomText), new CoreRect(_lighthouse.X, (float)(stackTop + nameText.Height), _lighthouse.Width,
                        (float)subText.Height), 0));
                _also[ThemeSampleElement.RoomName] = ToControl(DrawText(context, Cellar_, theme.RoomFont, roomText, Cellar, 0.5));
                var mid = new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2);
                var label = Format(East_, theme.LineFont, Named("lineText", line));
                var labelAt = new Point(mid.X - label.Width / 2 + 8, mid.Y - theme.TextOffset - label.Height - 2);
                context.DrawText(label, labelAt);
                _bounds[ThemeSampleElement.JoinLabel] = ToControl(new Rect(labelAt, new Size(label.Width, label.Height)));

                if (ShowsObjectSpots) DrawObjectSpots(context, theme, list.Size);
                var x = (double)listAt.X;
                foreach (var column in list.Columns)
                {
                    context.DrawText(column, new Point(x, listAt.Y));
                    x += list.ColumnWidth + ObjectListPlacement.ColumnGap;
                }

                _bounds[ThemeSampleElement.Objects] = ToControl(new Rect(listAt.X, listAt.Y, listAt.Width, listAt.Height));

                // an end room, a selected room and one under the mouse, each in its colour and labelled
                var endColor = Named("endRoom", CoreColor.Red);
                context.DrawGeometry(endColor.ToBrush(), null, Shape(theme, Inflate(Beach, 5), 7));
                DrawRoom(context, theme, Beach, fill, border, lineWidth, false, 7);
                // the rooms are named for what they show (Lee, 30 Nov 2026)
                DrawText(context, EndRoom_, theme.RoomFont, roomText, Beach, 0.5);

                var selected = Named("selectedLine", CoreColor.Gold);
                context.DrawGeometry(CoreColor.FromArgb(120, selected.R, selected.G, selected.B).ToBrush(), null,
                    Shape(theme, Inflate(Pier, 10), 8));
                DrawRoom(context, theme, Pier, fill, border, lineWidth, false, 8);
                DrawText(context, SelectedRoom_, theme.RoomFont, roomText, Pier, 0.5);

                DrawRoom(context, theme, Jetty, fill, border, lineWidth, false, 9);
                context.DrawGeometry(null, new Pen(Named("hoverLine", CoreColor.DarkOrange).ToBrush(), lineWidth + 1), Shape(theme, Jetty, 9));
                DrawText(context, HoverOver_, theme.RoomFont, roomText, Jetty, 0.5);

                // the key explains the marks: clicking it chooses them
                _also[ThemeSampleElement.DarkCorner] = ToControl(DrawKey(context, theme, fill, border));

                foreach (var (element, room) in new[]
                         {
                             (ThemeSampleElement.EndRoom, Beach), (ThemeSampleElement.SelectedRoom, Pier), (ThemeSampleElement.HoverRoom, Jetty)
                         })
                {
                    var r = ToControl(new Rect(room.X - 8, room.Y - 8, room.Width + 16, room.Height + 30));
                    _bounds[element] = r;
                    _rooms.Add(r);
                }
            }
        }

        if (Selected != ThemeSampleElement.None)
        {
            var ring = new Pen(new SolidColorBrush(Color.FromRgb(0x2f, 0x5b, 0xd3)), 2, new DashStyle(new double[] { 3, 2 }, 0));
            foreach (var chosen in PartsOf(Selected)) context.DrawRectangle(null, ring, chosen.Inflate(5));
        }

        Drawn?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The places an object list can go: the twelve round the room, and three inside it.</summary>
    private static IEnumerable<ObjectListSpot> ObjectSpots => ObjectListPlacement.AllSpots;

    /// <summary>The sample object list, laid out: its place, its columns and how tall the Lighthouse must be for it.</summary>
    private sealed record SampleList(ObjectListSpot Spot, IReadOnlyList<FormattedText> Columns, double ColumnWidth, Size Size, double Needed)
    {
        public bool Inside => Spot.Inside;
    }

    /// <summary>
    ///   Lays out the Lighthouse's objects for the theme's place: one column beside the room, lined up with it; inside it,
    ///   under the name, in columns when the map uses them, as a map does.
    /// </summary>
    private static SampleList LayList(MapTheme theme, CoreColor color)
    {
        var side = Enum.TryParse<CompassPoint>(theme.ObjectsPosition, true, out var at) ? at : CompassPoint.South;
        var spot = new ObjectListSpot(side, theme.ObjectsInside).Normalised();
        var align = ObjectListPlacement.TextAlignment(spot) switch
        {
            0 => TextAlignment.Center,
            1 => TextAlignment.Right,
            _ => TextAlignment.Left
        };
        FormattedText Text(IEnumerable<string> lines) => Format(string.Join("\n", lines), theme.ObjectFont, color);
        var whole = Text(SampleObjects);
        var columnWidth = whole.WidthIncludingTrailingWhitespace;
        var lineHeight = whole.Height / SampleObjects.Length;
        var count = 1;
        double needed = 0;
        if (spot.Inside)
        {
            var nameHeight = Format(Lighthouse_, theme.RoomFont, color).Height + Format(Subtitle_, theme.SubtitleFont, color).Height;
            var gap = Math.Max(5, theme.ObjectListOffset);
            var free = Lighthouse.Height - 5 - gap - nameHeight - 4;
            count = ObjectListPlacement.ColumnsFor(SampleObjects.Length, columnWidth, lineHeight, Lighthouse.Width - 10, free,
                Settings.ObjectsInColumns);
            var listRows = (int)Math.Ceiling(SampleObjects.Length / (double)count);
            needed = 5 + nameHeight + 4 + listRows * lineHeight + gap;
        }

        var rows = (int)Math.Ceiling(SampleObjects.Length / (double)count);
        var columns = Enumerable.Range(0, count).Select(c => SampleObjects.Skip(c * rows).Take(rows)).Where(c => c.Any())
            .Select(Text).ToList();
        if (columns.Count == 1)
        {
            columns[0].MaxTextWidth = columnWidth + 1;
            columns[0].TextAlignment = align;
        }

        var width = columnWidth * columns.Count + ObjectListPlacement.ColumnGap * (columns.Count - 1);
        return new SampleList(spot, columns, columnWidth, new Size(width, rows * lineHeight), needed);
    }

    /// <summary>
    ///   A grey dot at every place the object list can go, while it's dragged: at the middle of where the list would be
    ///   (Lee, 30 Nov 2026: boxes overlapped each other and looked messy).
    /// </summary>
    private void DrawObjectSpots(DrawingContext context, MapTheme theme, Size size)
    {
        var dot = new SolidColorBrush(Color.FromArgb(170, 0x80, 0x80, 0x80));
        var ring = new Pen(new SolidColorBrush(Color.FromArgb(200, 0xFF, 0xFF, 0xFF)), 1);
        foreach (var spot in ObjectSpots)
        {
            var r = ListBounds(spot, theme.ObjectListOffset, size);
            context.DrawEllipse(dot, ring, new Point(r.X + r.Width / 2, r.Y + r.Height / 2), 3.5, 3.5);
        }
    }

    /// <summary>The map's marks the Cellar shows, each with a little room and its property's name.</summary>
    private static IReadOnlyList<RoomProperty> CellarMarks() =>
        Settings.RoomProperties.Where(p => p.IsDark).Take(1)
            .Concat(Settings.RoomProperties.Where(p => !p.IsDark).Take(1))
            .DefaultIfEmpty(RoomProperties.Defaults()[0]).ToList();

    /// <summary>A key to the Cellar's marks (Lee, 30 Nov 2026): what the dark corner and the waves mean.</summary>
    private static Rect DrawKey(DrawingContext context, MapTheme theme, CoreColor fill, CoreColor border)
    {
        var grey = new SolidColorBrush(Color.FromRgb(0x6b, 0x72, 0x80));
        var title = new FormattedText(Key_, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 11, grey);
        context.DrawText(title, new Point(40, KeyTop + 2));
        var x = 40 + title.Width + 10;
        var left = x;
        foreach (var mark in CellarMarks())
        {
            var swatch = new CoreRect((float)x, (float)KeyTop, 30, 20);
            var geometry = new RectangleGeometry(new Rect(swatch.X, swatch.Y, swatch.Width, swatch.Height));
            context.DrawGeometry(fill.ToBrush(), new Pen(border.ToBrush(), 1), geometry);
            RoomPropertyMarks.Draw(context, mark, swatch, geometry, border, RoomShape.SquareCorners, null,
                Math.Min(theme.DarknessStripeSize, 12), theme.MarkProminence);
            var name = new FormattedText(mark.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 11, grey);
            context.DrawText(name, new Point(x + 36, KeyTop + 2));
            x += 36 + name.Width + 18;
        }

        return new Rect(left - 2, KeyTop - 2, x - left - 14, 24);
    }

    private CoreRect ListBounds(ObjectListSpot spot, float gap, Size size) =>
        ObjectListPlacement.Bounds(_lighthouse, spot, (float)size.Width, (float)size.Height, gap, 0, 0);

    private static CoreRect Inflate(CoreRect r, float by) => new(r.X - by, r.Y - by, r.Width + by * 2, r.Height + by * 2);

    private static Geometry Shape(MapTheme theme, CoreRect bounds, int seed)
    {
        return theme.DefaultRoomShape switch
        {
            RoomShape.RoundedCorners => DrawingAdapters.CreateRoundedRectangleGeometry(bounds, new CornerRadii(), theme.HandDrawn, seed),
            RoomShape.Ellipse => DrawingAdapters.CreateEllipseGeometry(bounds, theme.HandDrawn, seed),
            RoomShape.Octagonal => DrawingAdapters.CreateOctagonalGeometry(bounds, new CornerRadii(), theme.HandDrawn, seed),
            _ => DrawingAdapters.CreateSquareGeometry(bounds, theme.HandDrawn, seed)
        };
    }

    private static Rect DrawRoom(DrawingContext context, MapTheme theme, CoreRect bounds, CoreColor fill, CoreColor border,
        double lineWidth, bool dark, int seed)
    {
        var geometry = Shape(theme, bounds, seed);
        // the border, then any mark over it, as a map draws them
        context.DrawGeometry(fill.ToBrush(), new Pen(border.ToBrush(), lineWidth), geometry);
        if (dark)
        {
            // the map's marks, as prominent as the theme makes them: the dark corner, and the map's next property (Underwater
            // unless changed) so bolder and fainter show
            foreach (var mark in CellarMarks())
                RoomPropertyMarks.Draw(context, mark, bounds, geometry, border, theme.DefaultRoomShape, null,
                    theme.DarknessStripeSize, theme.MarkProminence);
        }

        return new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    private static Rect DrawText(DrawingContext context, string text, ThemeFont font, CoreColor color, CoreRect bounds, double down)
    {
        var formatted = Format(text, font, color);
        formatted.TextAlignment = TextAlignment.Center;
        formatted.MaxTextWidth = Math.Max(1, bounds.Width - 6);
        var top = bounds.Y + (bounds.Height - formatted.Height) * down;
        context.DrawText(formatted, new Point(bounds.X + 3, top));
        var width = Math.Min(formatted.WidthIncludingTrailingWhitespace, formatted.MaxTextWidth);
        return new Rect(bounds.X + 3 + (formatted.MaxTextWidth - width) / 2, top, width, formatted.Height);
    }

    private static FormattedText Format(string text, ThemeFont font, CoreColor color)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, font.ToTypeface(),
            Math.Clamp(font.Size, 4, 40), color.ToBrush());
    }

    private static (CoreColor Fill, CoreColor Text) SafeRegion(MapTheme theme)
    {
        try
        {
            return theme.RegionColors(Region.DefaultRegion);
        }
        catch (Exception)
        {
            return (CoreColor.White, CoreColor.MidnightBlue);
        }
    }

    private static CoreColor SafeColor(Func<CoreColor> read, CoreColor fallback)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return fallback;
        }
    }
}
