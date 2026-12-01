using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Trizbort.Avalonia.Drawing;
using Trizbort.Domain.Elements;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreRect = Trizbort.Domain.Misc.Rect;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   A sample room named after a room property, drawn in a theme's look with the property's mark, for the theme
///   designer's room properties page. Lee, 29 Nov 2026.
/// </summary>
public sealed class RoomPropertySample : Control
{
    public static readonly StyledProperty<RoomProperty?> PropertyProperty =
        AvaloniaProperty.Register<RoomPropertySample, RoomProperty?>(nameof(Property));

    public static readonly StyledProperty<MapTheme?> LookProperty =
        AvaloniaProperty.Register<RoomPropertySample, MapTheme?>(nameof(Look));

    public static readonly StyledProperty<bool> IsChosenProperty =
        AvaloniaProperty.Register<RoomPropertySample, bool>(nameof(IsChosen));

    static RoomPropertySample()
    {
        AffectsRender<RoomPropertySample>(PropertyProperty, LookProperty, IsChosenProperty);
    }

    public RoomProperty? Property
    {
        get => GetValue(PropertyProperty);
        set => SetValue(PropertyProperty, value);
    }

    public MapTheme? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    /// <summary>Outlined as the one being changed.</summary>
    public bool IsChosen
    {
        get => GetValue(IsChosenProperty);
        set => SetValue(IsChosenProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Property is not { } property || Look is not { } theme || Bounds.Width < 20 || Bounds.Height < 20) return;
        var border = theme.ColorOf("border", CoreColor.MidnightBlue);
        var (fill, text) = theme.RegionColors(Region.DefaultRegion);
        var room = new CoreRect(8, 8, (float)Bounds.Width - 16, (float)Bounds.Height - 16);
        var geometry = theme.DefaultRoomShape switch
        {
            RoomShape.RoundedCorners => DrawingAdapters.CreateRoundedRectangleGeometry(room, new CornerRadii(), theme.HandDrawn, 2),
            RoomShape.Ellipse => DrawingAdapters.CreateEllipseGeometry(room, theme.HandDrawn, 2),
            RoomShape.Octagonal => DrawingAdapters.CreateOctagonalGeometry(room, new CornerRadii(), theme.HandDrawn, 2),
            _ => DrawingAdapters.CreateSquareGeometry(room, theme.HandDrawn, 2)
        };
        context.DrawGeometry(fill.ToBrush(), null, geometry);
        // the border, then the mark over it, as a map draws them
        context.DrawGeometry(null, new Pen(border.ToBrush(), Math.Clamp(theme.LineWidth, 0.5, 6)), geometry);
        RoomPropertyMarks.Draw(context, property, room, geometry, border, theme.DefaultRoomShape, null, theme.DarknessStripeSize, theme.MarkProminence);

        var name = new FormattedText(property.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            theme.RoomFont.ToTypeface(), Math.Clamp(theme.RoomFont.Size, 6, 22), text.ToBrush())
        {
            TextAlignment = TextAlignment.Center,
            MaxTextWidth = Math.Max(1, room.Width - 12),
            MaxLineCount = 2,
            Trimming = TextTrimming.CharacterEllipsis
        };
        context.DrawText(name, new Point(room.X + 6, room.Y + (room.Height - name.Height) / 2));

        if (IsChosen)
            context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0x2f, 0x5b, 0xd3)), 2, new DashStyle(new double[] { 3, 2 }, 0)),
                new Rect(2, 2, Bounds.Width - 4, Bounds.Height - 4));
    }
}
