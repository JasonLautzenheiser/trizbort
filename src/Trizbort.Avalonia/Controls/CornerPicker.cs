using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   A little room with a dot in each corner: click a dot to choose that corner (for a badge or a corner mark). The
///   arrow keys move round the corners too. Lee, 29 Nov 2026.
/// </summary>
public sealed class CornerPicker : Control
{
    public static readonly StyledProperty<MarkCorner> CornerProperty =
        AvaloniaProperty.Register<CornerPicker, MarkCorner>(nameof(Corner), MarkCorner.TopRight, defaultBindingMode: BindingMode.TwoWay);

    private const double Inset = 8;
    private const double Dot = 6;

    static CornerPicker()
    {
        AffectsRender<CornerPicker>(CornerProperty);
        FocusableProperty.OverrideDefaultValue<CornerPicker>(true);
    }

    public CornerPicker()
    {
        Width = 100;
        Height = 62;
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    public MarkCorner Corner
    {
        get => GetValue(CornerProperty);
        set => SetValue(CornerProperty, value);
    }

    private Rect Room => new(Inset, Inset, Bounds.Width - Inset * 2, Bounds.Height - Inset * 2);

    private Point Spot(MarkCorner corner) => corner switch
    {
        MarkCorner.TopLeft => Room.TopLeft + new Vector(Dot + 3, Dot + 3),
        MarkCorner.TopRight => Room.TopRight + new Vector(-Dot - 3, Dot + 3),
        MarkCorner.BottomLeft => Room.BottomLeft + new Vector(Dot + 3, -Dot - 3),
        _ => Room.BottomRight + new Vector(-Dot - 3, -Dot - 3)
    };

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(Brushes.Transparent, new Pen(new SolidColorBrush(Color.FromRgb(0x9a, 0xa3, 0xb2)), 1.5), Room, 4, 4);
        foreach (var corner in Enum.GetValues<MarkCorner>())
        {
            var chosen = corner == Corner;
            context.DrawEllipse(new SolidColorBrush(chosen ? Color.FromRgb(0x2f, 0x5b, 0xd3) : Color.FromRgb(0xcf, 0xd4, 0xdc)),
                null, Spot(corner), Dot, Dot);
        }

        if (IsFocused)
            context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0x2f, 0x5b, 0xd3)), 1, new DashStyle(new double[] { 2, 2 }, 0)),
                new Rect(Bounds.Size).Deflate(1));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this);
        Corner = Enum.GetValues<MarkCorner>().OrderBy(c => Vector.Distance(Spot(c), p)).First();
        Focus();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var top = Corner is MarkCorner.TopLeft or MarkCorner.TopRight;
        var left = Corner is MarkCorner.TopLeft or MarkCorner.BottomLeft;
        switch (e.Key)
        {
            case Key.Up: top = true; break;
            case Key.Down: top = false; break;
            case Key.Left: left = true; break;
            case Key.Right: left = false; break;
            default: return;
        }

        Corner = (top, left) switch
        {
            (true, true) => MarkCorner.TopLeft,
            (true, false) => MarkCorner.TopRight,
            (false, true) => MarkCorner.BottomLeft,
            _ => MarkCorner.BottomRight
        };
        e.Handled = true;
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        InvalidateVisual();
    }

    protected override void OnLostFocus(global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        InvalidateVisual();
    }
}
