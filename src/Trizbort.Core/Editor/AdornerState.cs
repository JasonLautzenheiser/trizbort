using System.Collections.Generic;
using Trizbort.Domain.AppSettings;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;

namespace Trizbort.Editor;

/// <summary>
///   Cursor shapes the canvas asks for. Mapped by the UI host; the Avalonia mapping (StandardCursorType) is:
///   Default = Arrow, Hand = Hand, SizeAll = SizeAll, Pan = Hand, Cross = Cross, ResizeNWSE = TopLeftCorner,
///   ResizeNESW = TopRightCorner, ResizeNS = SizeNorthSouth, ResizeEW = SizeWestEast, DrawLine = Cross,
///   NoMove = No, SelectAdd and SelectRemove = Arrow (with a + or - where custom cursors work).
/// </summary>
public enum CursorKind
{
  Default,
  Hand,
  SizeAll,
  Pan,
  Cross,
  ResizeNWSE,
  ResizeNESW,
  ResizeNS,
  ResizeEW,
  DrawLine,
  /// <summary>Over a movable connection end: the reference's "move line" cursor.</summary>
  MoveLine,
  NoMove,
  /// <summary>Shift held: a click adds to the selection (an arrow with a +).</summary>
  SelectAdd,
  /// <summary>Ctrl held: a click takes away from the selection (an arrow with a -).</summary>
  SelectRemove
}

/// <summary>The kind of element a tooltip describes; hosts colour the tooltip by it (rooms light blue, connections pale yellow).</summary>
public enum TooltipElementKind
{
  Other,
  Room,
  Connection
}

/// <summary>What the canvas tooltip shows: title, body and footer are styled separately by the host.</summary>
public sealed record TooltipModel(UiText Title, UiText Body, UiText Footer, TooltipElementKind Kind, Element Element)
{
  /// <summary>
  ///   The tooltip for <paramref name="element" />, or null when tooltips are off, the element has none, or it has
  ///   neither a title nor a body.
  /// </summary>
  public static TooltipModel Create(Element element) => Create(element, null);

  /// <summary>
  ///   As <see cref="Create(Element)" />, for the pointer at world point <paramref name="at" />: over a sign in a
  ///   room's corner, the tooltip explains the sign (shown even when room tooltips are off).
  /// </summary>
  public static TooltipModel Create(Element element, Vector? at)
  {
    if (element is Room badged && at != null && RoomBadges.At(badged, at.Value) is { } badge)
      return new TooltipModel(badge.Title, badge.Description, null, TooltipElementKind.Room, element);

    if (element == null || !ApplicationSettingsController.AppSettings.ShowTooltips || !element.HasTooltip()) return null;

    if (element is Room room) room.CheckValidation();

    var title = element.GetToolTipHeader();
    var body = element.GetToolTipText();
    if (UiText.IsEmpty(title) && UiText.IsEmpty(body)) return null;

    var kind = element is Room ? TooltipElementKind.Room
      : element is Connection ? TooltipElementKind.Connection
      : TooltipElementKind.Other;
    return new TooltipModel(title, body, element.GetToolTipFooter(), kind, element);
  }
}

/// <summary>A connection being dragged out of <see cref="From" />, currently ending at world point <see cref="End" />.</summary>
public readonly record struct PendingLine(Port From, Vector End);

/// <summary>
///   Immutable snapshot of everything the canvas draws on top of the map for interaction: hover state, handles,
///   ports, marquee, pending connection, cursor and tooltip target. Rebuilt by <see cref="CanvasInteraction" />.
/// </summary>
public sealed record AdornerState(
  Element HoverElement,
  Port HoverPort,
  ResizeHandle HoverHandle,
  CurveWaypoint? HoverWaypoint,
  CurveWaypoint? DragWaypoint,
  IReadOnlyList<ResizeHandle> Handles,
  IReadOnlyList<Port> Ports,
  Rect? Marquee,
  PendingLine? PendingConnection,
  CursorKind Cursor,
  TooltipModel Tooltip)
{
  /// <summary>The element the tooltip describes, or null when no tooltip is shown.</summary>
  public Element TooltipTarget => Tooltip?.Element;

  public static AdornerState Empty { get; } = new(
    null, null, null, null, null,
    new List<ResizeHandle>(), new List<Port>(),
    null, null, CursorKind.Default, null);
}
