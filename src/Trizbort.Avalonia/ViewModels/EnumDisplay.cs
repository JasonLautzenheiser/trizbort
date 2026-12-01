using Trizbort.Avalonia.Localisation;
using System.Globalization;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>Readable text for enum values shown in dropdowns (legacy wording).</summary>
public static class EnumDisplay
{
    public static string For(RoomShape shape) => shape switch
    {
        RoomShape.SquareCorners => Strings.Get("choices.straightEdges", "Straight Edges"),
        RoomShape.RoundedCorners => Strings.Get("choices.roundedCorners", "Rounded Corners"),
        RoomShape.Ellipse => Strings.Get("choices.ellipse", "Ellipse"),
        RoomShape.Octagonal => Strings.Get("choices.octagonal", "Octagonal"),
        _ => shape.ToString()
    };

    public static string For(HandDrawnStyle style) => style switch
    {
        HandDrawnStyle.MapDefault => Settings.HandDrawn ? Strings.Get("choices.mapSettingHandDrawn", "Map setting (hand-drawn)") : Strings.Get("choices.mapSettingStraight", "Map setting (straight)"),
        HandDrawnStyle.HandDrawn => Strings.Get("choices.handDrawn", "Hand-drawn"),
        HandDrawnStyle.Straight => Strings.Get("choices.straight", "Straight"),
        _ => style.ToString()
    };

    public static string For(BorderDashStyle style) => style switch
    {
        BorderDashStyle.Solid => Strings.Get("choices.solid", "Solid"),
        BorderDashStyle.Dash => Strings.Get("choices.dash", "Dash"),
        BorderDashStyle.DashDot => Strings.Get("choices.dashDot", "Dash-dot"),
        BorderDashStyle.DashDotDot => Strings.Get("choices.dashDotDot", "Dash-dot-dot"),
        BorderDashStyle.Dot => Strings.Get("choices.dot", "Dot"),
        BorderDashStyle.None => Strings.Get("choices.none", "None"),
        _ => style.ToString()
    };

    public static string For(LabelAlign align) => align switch
    {
        LabelAlign.Usual => Strings.Get("choices.usualCenteredMarkdownOnThe", "Usual (centered; Markdown on the left)"),
        LabelAlign.Centre => Strings.Get("choices.center", "Center"),
        _ => align.ToString()
    };

    public static string For(LabelVerticalAlign align) => align switch
    {
        LabelVerticalAlign.Usual => Strings.Get("choices.usualMiddleMarkdownAtThe", "Usual (middle; Markdown at the top)"),
        _ => align.ToString()
    };

    /// <summary>Converter for ComboBox item templates: <c>{Binding ., Converter={x:Static vm:EnumDisplay.Converter}}</c>.</summary>
    public static global::Avalonia.Data.Converters.IValueConverter Converter { get; } = new DisplayConverter();

    private sealed class DisplayConverter : global::Avalonia.Data.Converters.IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
        {
            RoomShape shape => For(shape),
            HandDrawnStyle style => For(style),
            BorderDashStyle dash => For(dash),
            LabelAlign align => For(align),
            LabelVerticalAlign vertical => For(vertical),
            null => string.Empty,
            _ => value.ToString()
        };

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
