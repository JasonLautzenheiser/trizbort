using Trizbort.Avalonia.Localisation;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using Trizbort.Avalonia.Drawing;
using Trizbort.Avalonia.Services;
using Trizbort.Domain.AppSettings;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Editor.Input;
using Trizbort.Setup;
using CoreRect = Trizbort.Domain.Misc.Rect;
using CoreVector = Trizbort.Domain.Misc.Vector;
using CoreColors = Trizbort.Domain.Misc.Colors;
using AvaloniaRect = Avalonia.Rect;
using AvaloniaVector = Avalonia.Vector;
using AvaloniaColor = Avalonia.Media.Color;
using AvaloniaDrawingContext = Avalonia.Media.DrawingContext;
using CoreModifierKeys = Trizbort.Domain.Enums.ModifierKeys;
using MapBackground = Trizbort.Domain.Elements.Background;

namespace Trizbort.Avalonia.Controls;

public class MapCanvasControl : Control
{
    public static readonly StyledProperty<ICommandService?> CommandServiceProperty =
        AvaloniaProperty.Register<MapCanvasControl, ICommandService?>(nameof(CommandService));

    public ICommandService? CommandService
    {
        get => GetValue(CommandServiceProperty);
        set => SetValue(CommandServiceProperty, value);
    }

    private CoreVector _origin = CoreVector.Zero;
    private float _zoomFactor = 1.0f;
    private readonly CanvasTransform _transform = new();
    private ICommandService? _hookedService;
    private Project? _hookedProject;
    private readonly List<Element> _visibleElements = new();
    private readonly SpatialLineIndex _spatialLines = new();
    private readonly HashSet<Element> _selectedSet = new();
    private int _spatialVersion = 1;
    private int _builtSpatialVersion = 0;
    private bool _wasGliding;

    internal int SpatialVersion => _spatialVersion;
    internal int InvalidationCount { get; private set; }

    // Interaction state machine lives in Core (CanvasInteraction); this control converts events and draws.
    private CanvasInteraction? _interaction;
    private EditorSession? _interactionSession;
    private HitTester? _hit;
    private EditorSession? _hitSession;
    private EditorSession? _fallbackSession;
    private bool _isSecondaryButtonRelease;
    private readonly MultiTouchTracker _touches = new();
    // Set when a second finger lands: the rest of the touch sequence is never a click/drag, until all fingers lift.
    private bool _touchGestureOwnsInput;
    private Element? _toolTipTarget;

    internal CanvasDragMode DragMode => _interaction?.Mode ?? CanvasDragMode.None;
    internal Element? HoverElement => _interaction?.Adorners.HoverElement;
    internal Port? HoverPort => _interaction?.Adorners.HoverPort;
    internal ResizeHandle? HoverHandle => _interaction?.Adorners.HoverHandle;
    internal CurveWaypoint? HoverWaypoint => _interaction?.Adorners.HoverWaypoint;
    internal bool IsGestureActive => _interaction?.IsGestureActive ?? false;

    // Brushes and Pens for Adorners
    private static readonly IBrush _handleBrush = Brushes.White;
    private static readonly IBrush _hoverHandleBrush = new SolidColorBrush(AvaloniaColor.FromRgb(255, 215, 0));
    private static readonly IPen _handlePen = new Pen(Brushes.Black, 1.0);

    private static readonly IBrush _normalPortBrush = new SolidColorBrush(AvaloniaColor.FromArgb(220, 224, 255, 255));
    private static readonly IPen _normalPortPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(220, 0, 0, 128)), 1.0);
    private static readonly IBrush _hoverPortBrush = new SolidColorBrush(AvaloniaColor.FromArgb(240, 255, 140, 0));
    private static readonly IPen _hoverPortPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(240, 210, 105, 30)), 1.2);

    private static readonly IBrush _setWaypointBrush = new SolidColorBrush(AvaloniaColor.FromArgb(240, 255, 250, 205));
    private static readonly IPen _setWaypointPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(240, 178, 34, 34)), 1.2);
    private static readonly IBrush _ghostWaypointBrush = new SolidColorBrush(AvaloniaColor.FromArgb(140, 224, 255, 255));
    private static readonly IPen _ghostWaypointPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(140, 70, 130, 180)), 1.0);
    private static readonly IBrush _hoverWaypointBrush = new SolidColorBrush(AvaloniaColor.FromArgb(255, 255, 140, 0));
    private static readonly IPen _hoverWaypointPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(255, 210, 105, 30)), 1.5);

    private static readonly IBrush _marqueeFillBrush = new SolidColorBrush(AvaloniaColor.FromArgb(40, 0, 120, 215));
    private static readonly IPen _marqueeBorderPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(200, 0, 120, 215)), 1.0, DashStyle.Dash);

    public CoreVector Origin
    {
        get => CommandService?.Origin ?? _origin;
        set
        {
            if (CommandService != null)
            {
                CommandService.SetView(value, CommandService.ZoomFactor);
                return;
            }

            if (_origin != value)
            {
                _origin = value;
                _transform.Origin = value;
                InvalidateVisual();
            }
        }
    }

    public float ZoomFactor
    {
        get => CommandService?.ZoomFactor ?? _zoomFactor;
        set
        {
            var clamped = Math.Clamp(value, 0.1f, 10.0f);
            if (CommandService != null)
            {
                CommandService.SetView(CommandService.Origin, clamped);
                return;
            }

            if (Math.Abs(_zoomFactor - clamped) > 0.0001f)
            {
                _zoomFactor = clamped;
                _transform.ZoomFactor = clamped;
                InvalidateVisual();
            }
        }
    }

    public event EventHandler? ViewChanged;

    public MapCanvasControl()
    {
        ClipToBounds = true;
        Focusable = true;
        AddHandler(Gestures.PointerTouchPadGestureMagnifyEvent, OnTouchPadMagnify);
    }

    public new void InvalidateVisual()
    {
        InvalidationCount++;
        base.InvalidateVisual();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Project.ProjectChanged += OnProjectChanged;
        Settings.Changed += OnSettingsChanged;
        HookProject(Project.Current);
        TryHookCommandService();
        _altTopLevel = TopLevel.GetTopLevel(this);
        _altTopLevel?.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        _altTopLevel?.AddHandler(KeyUpEvent, OnTopLevelKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        if (_altTopLevel is WindowBase window) window.Deactivated += OnWindowDeactivated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Project.ProjectChanged -= OnProjectChanged;
        Settings.Changed -= OnSettingsChanged;
        UnhookProject(_hookedProject);
        TryUnhookCommandService();
        _altTopLevel?.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
        _altTopLevel?.RemoveHandler(KeyUpEvent, OnTopLevelKeyUp);
        if (_altTopLevel is WindowBase window) window.Deactivated -= OnWindowDeactivated;
        _altTopLevel = null;
        DisposeInteraction();
    }

    private void HookProject(Project? project)
    {
        if (project == null || ReferenceEquals(_hookedProject, project))
        {
            return;
        }

        UnhookProject(_hookedProject);
        _hookedProject = project;
        project.Elements.Added += OnElementAdded;
        project.Elements.Removed += OnElementRemoved;

        foreach (var element in project.Elements)
        {
            element.Changed += OnElementChanged;
        }
    }

    private void UnhookProject(Project? project)
    {
        if (project == null) return;

        project.Elements.Added -= OnElementAdded;
        project.Elements.Removed -= OnElementRemoved;

        foreach (var element in project.Elements)
        {
            element.Changed -= OnElementChanged;
        }

        if (ReferenceEquals(_hookedProject, project))
        {
            _hookedProject = null;
        }
    }

    private void OnElementAdded(object? sender, ItemEventArgs<Element> e)
    {
        if (e.Item != null)
        {
            e.Item.Changed += OnElementChanged;
        }
        _spatialVersion++;
        InvalidateVisual();
    }

    private void OnElementRemoved(object? sender, ItemEventArgs<Element> e)
    {
        if (e.Item != null)
        {
            e.Item.Changed -= OnElementChanged;
        }
        _spatialVersion++;
        InvalidateVisual();
    }

    private void OnElementChanged(object? sender, EventArgs e)
    {
        _spatialVersion++;
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CommandServiceProperty)
        {
            DisposeInteraction();
            TryUnhookCommandService();
            TryHookCommandService();
        }
        else if (change.Property == BoundsProperty)
        {
            var bounds = Bounds;
            _transform.ViewportWidth = bounds.Width;
            _transform.ViewportHeight = bounds.Height;
            CommandService?.SetViewportSize(bounds.Width, bounds.Height);
            _fallbackSession?.Viewport.SetSize(bounds.Width, bounds.Height);
            InvalidateVisual();
        }
    }

    private void TryHookCommandService()
    {
        if (!this.IsAttachedToVisualTree() || CommandService == null || ReferenceEquals(_hookedService, CommandService))
        {
            return;
        }

        _hookedService = CommandService;
        _hookedService.CanvasInvalidated += OnCommandServiceCanvasInvalidated;
        _hookedService.ZoomChanged += OnCommandServiceZoomChanged;
        _hookedService.SelectionChanged += OnCommandServiceSelectionChanged;
        _hookedService.ProjectChanged += OnCommandServiceProjectChanged;

        SyncViewFromService(_hookedService);
    }

    private void TryUnhookCommandService()
    {
        if (_hookedService == null)
        {
            return;
        }

        _hookedService.CanvasInvalidated -= OnCommandServiceCanvasInvalidated;
        _hookedService.ZoomChanged -= OnCommandServiceZoomChanged;
        _hookedService.SelectionChanged -= OnCommandServiceSelectionChanged;
        _hookedService.ProjectChanged -= OnCommandServiceProjectChanged;
        _hookedService = null;
    }

    private void OnCommandServiceCanvasInvalidated(object? sender, EventArgs e)
    {
        UpdateCursor();
        UpdateToolTip();
        InvalidateVisual();
    }

    private void OnCommandServiceZoomChanged(object? sender, float zoom)
    {
        if (Math.Abs(_zoomFactor - zoom) > 0.0001f)
        {
            _zoomFactor = zoom;
            _transform.ZoomFactor = zoom;
            InvalidateVisual();
        }
    }

    private void OnCommandServiceSelectionChanged(object? sender, EventArgs e)
    {
        _selectedSet.Clear();
        if (Project.SelectedElementsProvider != null)
        {
            foreach (var elem in Project.SelectedElementsProvider())
            {
                _selectedSet.Add(elem);
            }
        }
        UpdateCursor();
        InvalidateVisual();
    }

    private void OnCommandServiceProjectChanged(object? sender, EventArgs e)
    {
        _spatialVersion++;
        InvalidateVisual();
    }

    private void OnProjectChanged(object? sender, ProjectChangedEventArgs e)
    {
        if (e.OldProject != null)
        {
            UnhookProject(e.OldProject);
        }
        if (e.NewProject != null)
        {
            HookProject(e.NewProject);
        }
        _spatialVersion++;
        InvalidateVisual();
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        _cachedGridGeometry = null;
        if (CommandService != null)
        {
            SyncViewFromService(CommandService);
        }
        InvalidateVisual();
    }

    private void SyncViewFromService(ICommandService service)
    {
        _origin = service.Origin;
        _zoomFactor = service.ZoomFactor;
        _transform.Origin = _origin;
        _transform.ZoomFactor = _zoomFactor;

        _selectedSet.Clear();
        if (Project.SelectedElementsProvider != null)
        {
            foreach (var elem in Project.SelectedElementsProvider())
            {
                _selectedSet.Add(elem);
            }
        }
    }

    #region Coordinate Transformations

    public Point CanvasToClient(CoreVector world)
    {
        _transform.Origin = Origin;
        _transform.ZoomFactor = ZoomFactor;
        return _transform.CanvasToClient(world).ToAvaloniaPoint();
    }

    private static Point ToPoint(CoreVector vector) => new(vector.X, vector.Y);

    public CoreVector ClientToCanvas(Point screen)
    {
        _transform.Origin = Origin;
        _transform.ZoomFactor = ZoomFactor;
        return _transform.ClientToCanvas(screen.ToVector());
    }

    public void ZoomAt(Point cursorScreen, float newZoom)
    {
        _transform.Origin = Origin;
        _transform.ZoomFactor = ZoomFactor;
        _transform.ZoomAt(cursorScreen.ToVector(), newZoom);

        if (CommandService != null)
        {
            CommandService.SetView(_transform.Origin, _transform.ZoomFactor);
        }
        else
        {
            Origin = _transform.Origin;
            ZoomFactor = _transform.ZoomFactor;
        }
    }

    public void FitToMap()
    {
        if (CommandService != null)
        {
            CommandService.FitToMap();
        }
        else
        {
            _transform.FitToMap(Project.Current.Elements);
            _origin = _transform.Origin;
            _zoomFactor = _transform.ZoomFactor;
            InvalidateVisual();
        }
    }

    #endregion

    #region State Machine & Hit Testing

    private EditorSession ActiveSession
    {
        get
        {
            var session = (CommandService as Services.CommandService)?.Session;
            if (session == null)
            {
                if (_fallbackSession == null)
                {
                    _fallbackSession = new EditorSession();
                    _fallbackSession.Viewport.SetSize(Bounds.Width, Bounds.Height);
                }
                session = _fallbackSession;
            }

            HookGlide(session.Viewport);
            return session;
        }
    }

    private Viewport? _glideViewport;
    private TimeSpan? _lastGlideFrame;
    private bool _glideFrameRequested;

    /// <summary>Animates the session's view when it glides (automap moving on, Current Room), a frame at a time.</summary>
    private void HookGlide(Viewport viewport)
    {
        if (ReferenceEquals(_glideViewport, viewport))
        {
            return;
        }

        if (_glideViewport != null)
        {
            _glideViewport.GlideStarted -= OnGlideStarted;
            _glideViewport.GlideEnabled = false;
        }

        _glideViewport = viewport;
        viewport.GlideEnabled = true;
        viewport.GlideStarted += OnGlideStarted;
    }

    private void OnGlideStarted(object? sender, EventArgs e)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => OnGlideStarted(sender, e));
            return;
        }

        _lastGlideFrame = null;
        RequestGlideFrame();
    }

    private void RequestGlideFrame()
    {
        if (_glideFrameRequested)
        {
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
        {
            // not on screen: go straight there
            _glideViewport?.AdvanceGlide(double.MaxValue);
            return;
        }

        _glideFrameRequested = true;
        topLevel.RequestAnimationFrame(OnGlideFrame);
    }

    private void OnGlideFrame(TimeSpan time)
    {
        _glideFrameRequested = false;
        var viewport = _glideViewport;
        if (viewport == null)
        {
            return;
        }

        var elapsed = _lastGlideFrame is { } last ? (time - last).TotalMilliseconds : 16;
        _lastGlideFrame = time;
        var more = viewport.AdvanceGlide(elapsed);
        InvalidateVisual();
        if (more)
        {
            RequestGlideFrame();
        }
    }

    private HitTester Hit
    {
        get
        {
            var session = ActiveSession;
            if (_hit == null || !ReferenceEquals(_hitSession, session))
            {
                _hitSession = session;
                _hit = new HitTester(session);
            }
            return _hit;
        }
    }

    /// <summary>The gesture state machine for the current session (recreated if the session changes).</summary>
    private CanvasInteraction Interaction
    {
        get
        {
            var session = ActiveSession;
            if (_interaction == null || !ReferenceEquals(_interactionSession, session))
            {
                DisposeInteraction();
                _interactionSession = session;
                _interaction = new CanvasInteraction(session, Hit);
                _interaction.EditRequested += OnEditRequested;
                _interaction.ContextMenuRequested += ShowContextMenuAt;
            }
            return _interaction;
        }
    }

    private void DisposeInteraction()
    {
        if (_interaction == null) return;

        _interaction.EditRequested -= OnEditRequested;
        _interaction.ContextMenuRequested -= ShowContextMenuAt;
        _interaction.Dispose();
        _interaction = null;
        _interactionSession = null;
    }

    private void OnEditRequested(Element element)
    {
        _ = ShowPropertiesDialogAsync(element);
    }

    internal StandardCursorType CursorType { get; private set; } = StandardCursorType.Arrow;

    /// <summary>The cursor kind last applied (custom draw-line / move-line cursors map to the nearest standard type in <see cref="CursorType"/>).</summary>
    internal CursorKind CursorKind { get; private set; } = CursorKind.Default;

    private bool _cursorOnDarkCanvas;

    private void UpdateCursor()
    {
        var kind = _interaction?.Adorners.Cursor ?? CursorKind.Default;
        var dark = CanvasCursors.IsDark(Settings.Color[CoreColors.Canvas]);
        if (kind == CursorKind && dark == _cursorOnDarkCanvas && Cursor != null) return;

        CursorKind = kind;
        _cursorOnDarkCanvas = dark;
        CursorType = InputMapper.ToCursor(kind);
        Cursor = CanvasCursors.Get(kind, dark);
    }

    private void UpdateToolTip()
    {
        var model = _interaction?.Adorners.Tooltip;
        var target = model?.Element;
        if (ReferenceEquals(target, _toolTipTarget)) return;

        // The model is null while a drag or the wheel is active, which also closes any open tooltip.
        _toolTipTarget = target;
        ToolTip.SetTip(this, model == null ? null : ElementToolTipFactory.Build(model));
    }

    internal static string? BuildToolTipText(Element? element)
    {
        if (element == null || !ApplicationSettingsController.AppSettings.ShowTooltips || !element.HasTooltip())
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var part in new[] { element.GetToolTipHeader(), element.GetToolTipText(), element.GetToolTipFooter() })
        {
            if (!string.IsNullOrWhiteSpace(part)) parts.Add(part);
        }
        return parts.Count > 0 ? string.Join("\n", parts) : null;
    }

    #endregion

    #region Pointer & Keyboard Handlers

    private static PointerInput ToPointerInput(PointerButton button, KeyModifiers modifiers, Point position, int clickCount)
    {
        return new PointerInput(button, InputMapper.ToClickModifiers(modifiers, AvaloniaKeyMapper.IsMacOS), position.ToVector(), clickCount);
    }

    private void AfterInteraction()
    {
        UpdateCursor();
        UpdateToolTip();
    }

    private TopLevel? _altTopLevel;

    /// <summary>Alt is held, wherever the keyboard is: the map may not have it, and the menu takes Alt first.</summary>
    private bool _altDown;

    /// <summary>Alt was held for a click or drag on the map (a background picked up), not pressed for the menu.</summary>
    private bool _altUsedOnMap;

    /// <summary>
    ///   Alt down anywhere in the window, seen even when something else handles it (the menu's access keys) or has the
    ///   keyboard: over the map, the cursor shows what Alt does there (picks up a background). Lee, 24 Nov 2026.
    /// </summary>
    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.LeftAlt or Key.RightAlt) || _altDown) return;
        _altDown = true;
        AltChanged();
    }

    /// <summary>
    ///   Alt let go. After an Alt+click or Alt+drag on the map, Windows' habit of Alt alone going to the menu bar
    ///   mustn't select File: the click told the menu to ignore it (see <see cref="TellTheMenuAltIsTaken" />), and in
    ///   case it didn't, the menu is closed again and the map keeps the keyboard.
    /// </summary>
    private void OnTopLevelKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.LeftAlt or Key.RightAlt)) return;
        _altDown = false;
        AltChanged();
        if (!_altUsedOnMap) return;
        _altUsedOnMap = false;
        var topLevel = _altTopLevel;
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var menu in topLevel?.GetVisualDescendants().OfType<Menu>() ?? [])
            {
                if (menu.IsOpen) menu.Close();
            }

            Focus();
        });
    }

    /// <summary>Alt+Tab away: its key up goes to the other window.</summary>
    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        if (!_altDown) return;
        _altDown = false;
        _altUsedOnMap = false;
        AltChanged();
    }

    private void AltChanged()
    {
        if (_interaction == null || !IsPointerOver) return;
        var held = _interaction.ModifiersHeld;
        _interaction.SetModifiersHeld(_altDown ? held | CoreModifierKeys.Alt : held & ~CoreModifierKeys.Alt);
        AfterInteraction();
    }

    /// <summary>
    ///   Alt is being used with the mouse: tells the menu bar so, as another key pressed with Alt would, so letting go
    ///   of Alt doesn't open it (Avalonia's access-key handling ignores the Alt release after another key).
    /// </summary>
    private void TellTheMenuAltIsTaken()
    {
        _altTopLevel?.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = KeyDownEvent,
            Key = Key.None,
            KeyModifiers = KeyModifiers.Alt,
            Source = _altTopLevel
        });
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if ((e.KeyModifiers & KeyModifiers.Alt) != 0 || _altDown)
        {
            _altUsedOnMap = true;
            TellTheMenuAltIsTaken();
        }

        var point = e.GetCurrentPoint(this);
        if (e.Pointer.Type == PointerType.Touch)
        {
            _touches.Press(e.Pointer.Id, point.Position.ToVector());
            if (_touches.IsMultiTouch)
            {
                // Second finger: abandon whatever the first finger started (nothing is recorded).
                _touchGestureOwnsInput = true;
                Interaction.Cancel();
                _spatialVersion++;
                InvalidateVisual();
                AfterInteraction();
            }

            if (_touchGestureOwnsInput)
            {
                e.Handled = true;
                return;
            }
        }

        // pick up the token, to put it on the room you're really in
        if (point.Properties.IsLeftButtonPressed && HereRoom != null && OnToken(point.Position))
        {
            _tokenDrag = ToPoint(ClientToCanvas(point.Position));
            e.Pointer.Capture(this);
            InvalidateVisual();
            e.Handled = true;
            return;
        }

        var button = point.Properties.IsMiddleButtonPressed ? PointerButton.Middle
            : point.Properties.IsRightButtonPressed ? PointerButton.Right
            : PointerButton.Left;
        // on a Mac, Control-click is a right-click: the menu (the Mac test, 28 Nov 2026)
        _controlClickIsRight = button == PointerButton.Left && AvaloniaKeyMapper.IsMacOS &&
                               (e.KeyModifiers & KeyModifiers.Control) != 0 && e.Pointer.Type != PointerType.Touch;
        if (_controlClickIsRight) button = PointerButton.Right;
        // looking only: every button drags the map about, as the middle one does; a left click that doesn't drag
        // picks the room under it (RoomPicked)
        _viewOnlyClick = ViewOnly && button == PointerButton.Left ? point.Position : null;
        if (ViewOnly) button = PointerButton.Middle;

        // a click on a link in a Markdown label follows it when the button comes up without a drag
        _linkPress = !ViewOnly && button == PointerButton.Left && e.ClickCount == 1 &&
                     LinkUnder(point.Position) is { } link
            ? (point.Position, link)
            : null;

        var interaction = Interaction;
        var handled = interaction.OnPointerPressed(ToPointerInput(button, e.KeyModifiers, point.Position, e.ClickCount));
        if (interaction.IsGestureActive)
        {
            e.Pointer.Capture(this);
        }
        AfterInteraction();
        e.Handled = handled;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        var clientPos = e.GetPosition(this);
        CommandService?.SetPointerClientPosition(clientPos.X, clientPos.Y);
        if (CommandService?.Session?.ShowMouseCoordinates == true)
        {
            InvalidateVisual();
        }

        if (e.Pointer.Type == PointerType.Touch)
        {
            var moved = _touches.Move(e.Pointer.Id, clientPos.ToVector(), out var step);
            if (moved) Interaction.OnTouchGesture(step.CentroidDelta, step.Scale, step.Centroid);
            if (moved || _touchGestureOwnsInput)
            {
                AfterInteraction();
                e.Handled = true;
                return;
            }
        }

        if (_tokenDrag != null)
        {
            _tokenDrag = ToPoint(ClientToCanvas(clientPos));
            InvalidateVisual();
            e.Handled = true;
            return;
        }

        var interaction = Interaction;
        interaction.OnPointerMoved(ToPointerInput(PointerButton.None, e.KeyModifiers, clientPos, 0));

        switch (interaction.Mode)
        {
            case CanvasDragMode.MoveElement:
            case CanvasDragMode.MoveResizeHandle:
            case CanvasDragMode.MovePort:
            case CanvasDragMode.MoveWaypoint:
                _spatialVersion++;
                InvalidateVisual();
                break;
        }

        AfterInteraction();
        ShowLinkCursor(interaction.Mode == CanvasDragMode.None && LinkUnder(clientPos) != null);
        e.Handled = interaction.Mode != CanvasDragMode.None;
    }

    private (Point At, string Link)? _linkPress;
    private bool _overLink;

    /// <summary>The link under <paramref name="client" /> in a Markdown label on the map, or null.</summary>
    internal string? LinkUnder(Point client)
    {
        if (CommandService?.Session == null) return null;
        var at = ClientToCanvas(client);
        return Hit.HitElement(at) is MapLabel { Markdown: true } label
            ? MapLabelDrawingAdapter.LinkAt(label, new Point(at.X, at.Y))
            : null;
    }

    /// <summary>A hand over a link; the usual cursor again off it.</summary>
    private void ShowLinkCursor(bool overLink)
    {
        if (overLink == _overLink) return;
        _overLink = overLink;
        Cursor = overLink
            ? new Cursor(StandardCursorType.Hand)
            : CanvasCursors.Get(CursorKind, CanvasCursors.IsDark(Settings.Color[CoreColors.Canvas]));
    }

    /// <summary>
    ///     Follows a link in a Markdown label: a room link selects the room and glides the map to it; a web link opens
    ///     in the browser.
    /// </summary>
    internal void FollowLink(string link)
    {
        var session = CommandService?.Session;
        if (session == null) return;
        if (LabelMarkdown.LinkedRoom(Project.Current, link) is { } room)
        {
            session.Selection.Set(new List<Element> { room });
            session.CenterOnElement(room);
            InvalidateVisual();
            return;
        }

        if (LabelMarkdown.IsWebLink(link) && Uri.TryCreate(link, UriKind.Absolute, out var uri))
            _ = TopLevel.GetTopLevel(this)?.Launcher.LaunchUriAsync(uri);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        CommandService?.ClearPointerPosition();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (e.Pointer.Type == PointerType.Touch)
        {
            _touches.Release(e.Pointer.Id);
            if (_touchGestureOwnsInput)
            {
                // Never a click: ignore the lifts, and re-arm normal input once the last finger is up.
                if (_touches.Count == 0) _touchGestureOwnsInput = false;
                e.Handled = true;
                return;
            }
        }

        if (_tokenDrag is { } dropped)
        {
            // put down on a room: you're there (Automap: I'm Here); anywhere else, it goes back
            _tokenDrag = null;
            e.Pointer.Capture(null);
            var onto = Hit.HitElement(ClientToCanvas(e.GetPosition(this))) as Room;
            _tokenFrom = dropped;
            _tokenSlideStart = DateTime.UtcNow;
            var automap = global::Trizbort.Automap.Automap.Instance;
            if (onto != null && onto != HereRoom && automap.IsRunning)
            {
                automap.SetCurrentRoom(onto);
                _tokenRoom = onto;
            }

            InvalidateVisual();
            e.Handled = true;
            return;
        }

        var interaction = Interaction;
        var releasedButton = InputMapper.ToButton(e.GetCurrentPoint(this).Properties.PointerUpdateKind.GetMouseButton());
        if (_controlClickIsRight && releasedButton == PointerButton.Left)
        {
            releasedButton = PointerButton.Right;
            _controlClickIsRight = false;
        }
        if (ViewOnly) releasedButton = PointerButton.Middle;
        if (interaction.IsGestureActive && interaction.GestureButton != PointerButton.None &&
            releasedButton != interaction.GestureButton)
        {
            // Releasing a secondary button must not end the gesture owned by another button.
            // Avalonia MouseDevice drops pointer capture in its finally block after this event.
            // Mark secondary release and schedule re-capture so the primary gesture continues unbroken.
            _isSecondaryButtonRelease = true;
            var pointer = e.Pointer;
            Dispatcher.UIThread.Post(() =>
            {
                if (IsGestureActive && VisualRoot != null)
                {
                    pointer.Capture(this);
                }
            });
            return;
        }

        var wasActive = interaction.IsGestureActive;
        if (ViewOnly && _viewOnlyClick is { } pressedAt)
        {
            _viewOnlyClick = null;
            var at = e.GetPosition(this);
            if (Math.Abs(at.X - pressedAt.X) <= ClickSlop && Math.Abs(at.Y - pressedAt.Y) <= ClickSlop &&
                CommandService?.Session != null && Hit.HitElement(ClientToCanvas(at)) is Room picked)
                RoomPicked?.Invoke(picked);
        }

        interaction.OnPointerReleased(ToPointerInput(releasedButton, e.KeyModifiers, e.GetPosition(this), 0));
        e.Pointer.Capture(null);
        if (_linkPress is { } press && releasedButton == PointerButton.Left)
        {
            _linkPress = null;
            var at = e.GetPosition(this);
            if (Math.Abs(at.X - press.At.X) <= ClickSlop && Math.Abs(at.Y - press.At.Y) <= ClickSlop &&
                LinkUnder(at) == press.Link)
                FollowLink(press.Link);
        }
        _isSecondaryButtonRelease = false;
        _spatialVersion++;
        InvalidateVisual();
        AfterInteraction();
        e.Handled = wasActive;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        // A touch the OS cancels (no release) must not stay "down", or later single taps would look like multi-touch.
        if (e.Pointer.Type == PointerType.Touch)
        {
            _touches.Release(e.Pointer.Id);
            if (_touches.Count == 0) _touchGestureOwnsInput = false;
        }

        if (_isSecondaryButtonRelease)
        {
            _isSecondaryButtonRelease = false;
            return;
        }

        if (_interaction == null || !_interaction.IsGestureActive) return;

        _interaction.Cancel();
        _spatialVersion++;
        InvalidateVisual();
        AfterInteraction();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        Interaction.OnWheel(new WheelInput((float)e.Delta.Y, InputMapper.ToModifiers(e.KeyModifiers),
            e.GetPosition(this).ToVector(), (float)e.Delta.X));
        e.Handled = true;
    }

    private void OnTouchPadMagnify(object? sender, PointerDeltaEventArgs e)
    {
        // The magnification is carried in Delta.X (relative size change, e.g. 0.02 = 2% bigger).
        Interaction.OnMagnify(e.Delta.X, e.GetPosition(this).ToVector());
        e.Handled = true;
    }

    /// <summary>Cancels a running drag (Esc): restores the map, records nothing. False when no drag is running.</summary>
    internal bool TryCancelGesture()
    {
        if (_interaction == null || !_interaction.IsGestureActive) return false;

        _interaction.Cancel();
        _spatialVersion++;
        InvalidateVisual();
        AfterInteraction();
        return true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // looking only: keys would nudge or delete the room shown
        if (ViewOnly)
        {
            e.Handled = true;
            return;
        }

        // the right-click menu from the keyboard: Shift+F10 or the Menu key, as on Windows and Linux (Lee, 29 Nov 2026)
        if (e.Key == Key.Apps || (e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.Shift))
        {
            ShowContextMenuFromKeyboard();
            e.Handled = true;
            return;
        }

        var interaction = Interaction;
        var keyInput = AvaloniaKeyMapper.ToKeyInput(e.Key, e.KeyModifiers, AvaloniaKeyMapper.IsMacOS);

        // Shift or Ctrl down: the cursor shows a click adds to or takes from the selection, before the mouse moves
        if (IsModifierKey(e.Key))
        {
            interaction.SetModifiersHeld(InputMapper.ToClickModifiers(e.KeyModifiers | ModifierOf(e.Key), AvaloniaKeyMapper.IsMacOS));
            AfterInteraction();
        }

        if (e.Key == Key.Space || e.Key == Key.Escape)
        {
            interaction.OnKey(keyInput);
            if (e.Key == Key.Escape)
            {
                _spatialVersion++;
                InvalidateVisual();
            }
            AfterInteraction();
            e.Handled = true;
            return;
        }

        if (interaction.IsGestureActive)
        {
            // While a drag owns the map (its undo transaction is open) no other command may run.
            e.Handled = true;
            return;
        }

        if (CanvasCommandBridge.TryRunCanvasGesture(this, e))
        {
            e.Handled = true;
            return;
        }

        // Primary is Cmd on macOS and Ctrl elsewhere (Reset Zoom is Primary+0, shortcut-map K030).
        var isPrimary = (e.KeyModifiers & AvaloniaKeyMapper.ToKeyModifiers(CoreModifierKeys.Primary, AvaloniaKeyMapper.IsMacOS)) != 0;

        switch (e.Key)
        {
            case Key.D0 or Key.NumPad0 when isPrimary:
                CommandService?.ResetZoom();
                e.Handled = true;
                break;

            case Key.Left or Key.Right or Key.Up or Key.Down:
                if (interaction.OnKey(keyInput))
                {
                    _spatialVersion++;
                    InvalidateVisual();
                    e.Handled = true;
                }
                break;
        }
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        if (_interaction != null)
        {
            _interaction.SetSpaceHeld(false);
            _interaction.SetModifiersHeld(CoreModifierKeys.None);
            AfterInteraction();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (IsModifierKey(e.Key) && _interaction != null)
        {
            _interaction.SetModifiersHeld(InputMapper.ToClickModifiers(e.KeyModifiers & ~ModifierOf(e.Key), AvaloniaKeyMapper.IsMacOS));
            AfterInteraction();
        }

        if (e.Key == Key.Space)
        {
            Interaction.OnKeyUp(AvaloniaKeyMapper.ToKeyInput(e.Key, e.KeyModifiers, AvaloniaKeyMapper.IsMacOS));
            AfterInteraction();
            e.Handled = true;
        }
    }

    private static bool IsModifierKey(Key key) => ModifierOf(key) != KeyModifiers.None;

    /// <summary>
    ///   The modifier a key is (Cmd, as Meta, on macOS): its own key event may not count it yet, going down, or still,
    ///   coming up.
    /// </summary>
    private static KeyModifiers ModifierOf(Key key) => key switch
    {
        Key.LeftShift or Key.RightShift => KeyModifiers.Shift,
        Key.LeftCtrl or Key.RightCtrl => KeyModifiers.Control,
        Key.LWin or Key.RWin when AvaloniaKeyMapper.IsMacOS => KeyModifiers.Meta,
        Key.LeftAlt or Key.RightAlt => KeyModifiers.Alt,
        _ => KeyModifiers.None
    };

    /// <summary>The right-click menu for what's selected, beside it; with nothing selected, the empty map's, mid-window.</summary>
    internal void ShowContextMenuFromKeyboard()
    {
        var selected = CommandService?.Session?.Selection.Primary;
        CoreVector world;
        if (selected != null)
        {
            var bounds = Trizbort.Editor.Viewport.ComputeCanvasBounds(new[] { selected });
            world = new CoreVector(bounds.Center.X, bounds.Center.Y);
        }
        else
        {
            world = ClientToCanvas(new Point(Bounds.Width / 2, Bounds.Height / 2));
        }

        ShowContextMenuAt(world, CanvasToClient(world));
    }

    private void ShowContextMenuAt(CoreVector worldPos) => ShowContextMenuAt(worldPos, null);

    /// <param name="at">Where the menu opens, in the canvas; the pointer when not given.</param>
    private void ShowContextMenuAt(CoreVector worldPos, Point? at)
    {
        // inside a selected background, the background (elsewhere inside one is empty map)
        var hitElem = Hit.HitElement(worldPos) ??
                      (CommandService?.Session?.BackgroundAt(worldPos) is { } under && _selectedSet.Contains(under) ? under : null);
        if (hitElem != null && !_selectedSet.Contains(hitElem))
        {
            CommandService?.Select([hitElem], clearExisting: true);
        }

        var session = CommandService?.Session;
        if (session == null) return;
        _ = session.RefreshClipboardStateAsync();

        // Properties acts on the element under the pointer, never on a stale selection.
        var activeElement = hitElem;
        var target = hitElem switch
        {
            Room => Trizbort.Editor.Commands.ContextTargets.Room,
            Connection => Trizbort.Editor.Commands.ContextTargets.Connection,
            MapLabel => Trizbort.Editor.Commands.ContextTargets.Label,
            MapBackground => Trizbort.Editor.Commands.ContextTargets.Background,
            _ => Trizbort.Editor.Commands.ContextTargets.Empty
        };

        var menu = CatalogueMenuBuilder.BuildContextMenu(
            CanvasCommandBridge.Resolve(this),
            session,
            target,
            command => CanvasCommandBridge.ContextCommandFor(this, command, worldPos, activeElement));
        // The menu's Cursor is inherited from the canvas (its placement target), which would show the move / draw-line cursor.
        menu.Cursor = new Cursor(StandardCursorType.Arrow);
        if (at is { } point)
        {
            menu.Placement = PlacementMode.AnchorAndGravity;
            menu.PlacementRect = new global::Avalonia.Rect(point, new global::Avalonia.Size(1, 1));
            menu.PlacementAnchor = PopupAnchor.TopLeft;
            menu.PlacementGravity = PopupGravity.BottomRight;
        }

        LastContextMenu = menu;
        menu.Open(this);
    }

    /// <summary>The command catalogue the menus and canvas keys come from. Set by the host window; falls back to the application's.</summary>
    internal Trizbort.Editor.Commands.CommandCatalogue? Catalogue { get; set; }

    /// <summary>The left button went down with Control held on a Mac, so it's a right-click until it comes up.</summary>
    private bool _controlClickIsRight;

    internal ContextMenu? LastContextMenu { get; private set; }

    internal Func<Element, Task<bool>>? PropertiesDialogOverride { get; set; }

    public async Task<bool> ShowPropertiesDialogAsync(Element element)
    {
        if (PropertiesDialogOverride != null)
        {
            return await PropertiesDialogOverride(element);
        }
        var window = TopLevel.GetTopLevel(this) as Window;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null)
        {
            var changed = await dialogService.ShowElementPropertiesAsync(window, element);
            if (changed)
            {
                CommandService?.InvalidateCanvas();
                InvalidateVisual();
                return true;
            }
        }
        return false;
    }

    public async Task<bool> ShowMapSettingsDialogAsync()
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null)
        {
            var changed = await dialogService.ShowMapSettingsAsync(window);
            if (changed)
            {
                CommandService?.InvalidateCanvas();
                InvalidateVisual();
                return true;
            }
        }
        return false;
    }

    public async Task<bool> ShowMapThemeDialogAsync()
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null)
        {
            var changed = await dialogService.ShowMapThemeAsync(window);
            if (changed)
            {
                CommandService?.InvalidateCanvas();
                InvalidateVisual();
                return true;
            }
        }
        return false;
    }

    public async Task<bool> ShowAppSettingsDialogAsync()
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null)
        {
            var changed = await dialogService.ShowAppSettingsAsync(window);
            if (changed)
            {
                CommandService?.InvalidateCanvas();
                InvalidateVisual();
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Rendering Pipeline

    /// <summary>
    ///     A room that isn't on the map yet, drawn faintly with a dashed border where it would go: while automap asks
    ///     whether the transcript means a new room. Null when there's none. Set from the UI thread, then redraw.
    /// </summary>
    public static (CoreRect Bounds, string Name)? GhostRoom { get; set; }

    /// <summary>
    ///     The map can be looked around (dragged with any button, scrolled, zoomed) but not changed: while automap
    ///     asks which room the transcript means, with the map behind the question. Set from the UI thread.
    /// </summary>
    public static bool ViewOnly { get; set; }

    /// <summary>
    ///     A room clicked (not dragged) while the map is <see cref="ViewOnly" />: "which room does it mean?" picks it in
    ///     its list. Raised on the UI thread.
    /// </summary>
    public static event Action<Room>? RoomPicked;

    /// <summary>How far, in pixels, a click may wander and still be a click rather than a drag.</summary>
    private const double ClickSlop = 4;

    private Point? _viewOnlyClick;

    private static readonly IBrush _ghostFill = new SolidColorBrush(AvaloniaColor.FromArgb(60, 0x1E, 0x88, 0xE5));
    private static readonly IPen _ghostPen =
        new Pen(new SolidColorBrush(AvaloniaColor.FromRgb(0x1E, 0x88, 0xE5)), 2, new DashStyle(new double[] { 3, 2 }, 0));
    private static readonly IBrush _ghostText = new SolidColorBrush(AvaloniaColor.FromRgb(0x1E, 0x55, 0x9A));

    // the token on the room automap has you in (HereToken): the room it's on, where it slides from when you move,
    // and where it is while you drag it to another room
    private Room? _tokenRoom;
    private Point _tokenFrom;
    private DateTime _tokenSlideStart;
    private Point? _tokenDrag;
    private Point? _tokenDrawnAt;
    private static readonly TimeSpan TokenSlide = TimeSpan.FromMilliseconds(320);

    /// <summary>The room automap has you in, while it runs: for showing the token without automap (captures).</summary>
    internal static Room? HereRoomOverride { get; set; }

    private static Room? HereRoom
    {
        get
        {
            if (HereRoomOverride != null) return HereRoomOverride;
            var automap = global::Trizbort.Automap.Automap.Instance;
            return automap.IsRunning ? automap.CurrentRoom : null;
        }
    }

    /// <summary>Where the token is drawn now: being dragged, sliding to the room you moved to, or on its corner.</summary>
    private Point? TokenPlace(Room? here)
    {
        if (here != _tokenRoom)
        {
            // you moved: slide from where it was to the room you're in now
            if (_tokenRoom != null && here != null && _tokenDrawnAt is { } was)
            {
                _tokenFrom = was;
                _tokenSlideStart = DateTime.UtcNow;
            }
            else
            {
                _tokenSlideStart = DateTime.MinValue;
            }

            _tokenRoom = here;
        }

        if (here == null || HereToken.Chosen == null) return null;
        if (_tokenDrag is { } dragged) return dragged;
        var target = HereToken.PlaceOn(here, ZoomFactor);
        var t = (DateTime.UtcNow - _tokenSlideStart).TotalMilliseconds / TokenSlide.TotalMilliseconds;
        if (t is < 0 or >= 1) return target;
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ => InvalidateVisual());
        var eased = 1 - Math.Pow(1 - t, 3);
        return new Point(_tokenFrom.X + (target.X - _tokenFrom.X) * eased, _tokenFrom.Y + (target.Y - _tokenFrom.Y) * eased);
    }

    /// <summary>Whether <paramref name="client" /> is on the token, to pick it up.</summary>
    private bool OnToken(Point client)
    {
        if (_tokenDrawnAt is not { } at || HereToken.Chosen is not { } token) return false;
        var world = ClientToCanvas(client);
        return HereToken.Area(token, at, ZoomFactor).Contains(new Point(world.X, world.Y));
    }

    public override void Render(AvaloniaDrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        // where automap thinks the player is: a glow round the room and a token on it, whatever is selected
        var here = HereRoom;
        RoomDrawingAdapter.AutomapRoom = here;

        _transform.Origin = Origin;
        _transform.ZoomFactor = ZoomFactor;
        _transform.ViewportWidth = bounds.Width;
        _transform.ViewportHeight = bounds.Height;

        // 1. Fill Canvas Background
        var canvasBrush = DrawingAdapters.ToBrush(CoreColors.Canvas);
        context.DrawRectangle(canvasBrush, null, new AvaloniaRect(0, 0, bounds.Width, bounds.Height));

        // 2. Setup Matrix Transform
        var halfWidth = bounds.Width / 2.0;
        var halfHeight = bounds.Height / 2.0;
        var transformMatrix = Matrix.CreateTranslation(-Origin.X, -Origin.Y)
                              * Matrix.CreateScale(ZoomFactor, ZoomFactor)
                              * Matrix.CreateTranslation(halfWidth, halfHeight);

        // rooms a tidy just moved slide to their new places: they're drawn part-way there, frame by frame, and the
        // joins are worked out afresh each frame (and once more when they arrive) so they follow
        var gliding = RoomGlide.IsActive;
        if (gliding || _wasGliding) _spatialVersion++;
        _wasGliding = gliding;
        if (gliding) TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ => InvalidateVisual());
        using var shown = RoomGlide.Show();

        using (context.PushTransform(transformMatrix))
        {
            // 3. Grid Lines/Dots
            var visibleWorld = _transform.GetVisibleWorldBounds();
            if (Settings.IsGridVisible)
            {
                DrawGrid(context, visibleWorld);
            }

            // 4. Frustum Culling. Wide enough that the joins whose end labels could sit beside one in view are drawn
            // too, so labels keep clear of the same ones wherever the view is
            const float margin = 256.0f;
            var culledWorld = new CoreRect(
                visibleWorld.Left - margin,
                visibleWorld.Top - margin,
                visibleWorld.Width + margin * 2,
                visibleWorld.Height + margin * 2);

            _visibleElements.Clear();
            foreach (var elem in Project.Current.Elements)
            {
                if (elem.Intersects(culledWorld))
                    _visibleElements.Add(elem);
            }
            _visibleElements.Sort();

            // 5. Render elements in Depth / ZOrder sequence (Rooms, Labels, Connections)
            if (_builtSpatialVersion != _spatialVersion)
            {
                ConnectionDrawingAdapter.RebuildSpatialIndex(Project.Current.Elements, _spatialLines, _spatialVersion);
                _builtSpatialVersion = _spatialVersion;
            }

            var adorners = _interaction?.Adorners ?? AdornerState.Empty;

            // the directions' route, glowing blue under the rooms and lines
            RouteGlow.Draw(context, _spatialVersion);

            // --debug toggles (ticket 108); both are true unless debug is on and the toggle is off
            var debugSession = CommandService?.Session;
            DrawElements(
                context,
                _visibleElements,
                _selectedSet,
                adorners.HoverElement,
                _spatialLines,
                _spatialVersion,
                debugSession?.ElementRenderingEnabled ?? true,
                debugSession?.LineRenderingEnabled ?? true,
                Project.Current.Elements);

            // where you are: the token on your room's corner, over the rooms and joins round it
            _tokenDrawnAt = TokenPlace(here);
            if (_tokenDrawnAt is { } tokenAt && HereToken.Chosen is { } token)
                HereToken.Draw(context, token, tokenAt, ZoomFactor, VisualRoot?.RenderScaling ?? 1, _tokenDrag != null);

            // 6. Render Active Ports
            if (adorners.Ports.Count > 0)
            {
                var portRadius = Settings.HandleSize / 2.0;
                foreach (var port in adorners.Ports)
                {
                    var isHover = port == adorners.HoverPort;
                    var brush = isHover ? _hoverPortBrush : _normalPortBrush;
                    var pen = isHover ? _hoverPortPen : _normalPortPen;
                    var center = new Point(port.Position.X, port.Position.Y);
                    context.DrawEllipse(brush, pen, center, portRadius, portRadius);
                }
            }

            // 7. Render Curve Waypoint Handles for single selected connection
            if (_selectedSet.Count == 1 && _selectedSet.First() is Connection selectedConn)
            {
                foreach (var wp in Hit.VisibleWaypoints(selectedConn))
                {
                    var isSet = selectedConn.GetCurveWaypoint(wp).HasValue;
                    var isHover = wp == adorners.HoverWaypoint || wp == adorners.DragWaypoint;
                    var wpBounds = Hit.WaypointBounds(selectedConn, wp);

                    IBrush brush;
                    IPen pen;
                    if (isHover)
                    {
                        brush = _hoverWaypointBrush;
                        pen = _hoverWaypointPen;
                    }
                    else if (isSet)
                    {
                        brush = _setWaypointBrush;
                        pen = _setWaypointPen;
                    }
                    else
                    {
                        brush = _ghostWaypointBrush;
                        pen = _ghostWaypointPen;
                    }

                    var center = new Point(wpBounds.Center.X, wpBounds.Center.Y);
                    var rx = wpBounds.Width / 2.0;
                    var ry = wpBounds.Height / 2.0;
                    context.DrawEllipse(brush, pen, center, rx, ry);
                }
            }

            // 8. Render Selection Resize Handles
            foreach (var handle in adorners.Handles)
            {
                var rect = handle.Bounds;
                var isHover = adorners.HoverHandle != null && adorners.HoverHandle.CompassPoint == handle.CompassPoint;
                var brush = isHover ? _hoverHandleBrush : _handleBrush;
                context.DrawRectangle(brush, _handlePen, rect.ToRect());
            }

            // 9. Render Marquee Box
            if (adorners.Marquee is { } marquee)
            {
                var marqueeRect = new AvaloniaRect(marquee.X, marquee.Y, marquee.Width, marquee.Height);
                context.DrawRectangle(_marqueeFillBrush, _marqueeBorderPen, marqueeRect);
            }

            // 10. A room not on the map yet, shown while automap asks about it ("<Add a new room>")
            if (GhostRoom is { } ghost)
            {
                var ghostRect = new AvaloniaRect(ghost.Bounds.X, ghost.Bounds.Y, ghost.Bounds.Width, ghost.Bounds.Height);
                context.DrawRectangle(_ghostFill, _ghostPen, ghostRect, 6, 6);
                var text = new FormattedText(ghost.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    Typeface.Default, 12, _ghostText) { MaxTextWidth = Math.Max(1, ghostRect.Width - 8) };
                context.DrawText(text, new Point(ghostRect.X + (ghostRect.Width - text.Width) / 2,
                    ghostRect.Y + (ghostRect.Height - text.Height) / 2));
            }
        }

        var overlaySession = CommandService?.Session;
        if (overlaySession != null && (overlaySession.ShowFps || overlaySession.ShowMouseCoordinates))
        {
            DrawDebugOverlay(context, overlaySession);
        }
    }

    private readonly System.Diagnostics.Stopwatch _fpsWatch = System.Diagnostics.Stopwatch.StartNew();
    private int _fpsFrames;
    private int _fps;

    /// <summary>Debug text in client pixels: frames per second and the pointer position (ticket 108).</summary>
    private void DrawDebugOverlay(AvaloniaDrawingContext context, EditorSession session)
    {
        var y = 10.0;
        if (session.ShowFps)
        {
            _fpsFrames++;
            if (_fpsWatch.ElapsedMilliseconds >= 1000)
            {
                _fps = (int)(_fpsFrames * 1000 / _fpsWatch.ElapsedMilliseconds);
                _fpsFrames = 0;
                _fpsWatch.Restart();
            }

            DrawDebugLine(context, Strings.Text("canvas.fps", "{0} fps", _fps), Brushes.Red, ref y);
        }

        if (session.ShowMouseCoordinates)
        {
            var pointer = session.PointerMapPosition;
            DrawDebugLine(context, pointer == null ? "X:-  Y:-" : Strings.Text("canvas.xY", "X:{0:0}  Y:{1:0}", pointer.Value.X, pointer.Value.Y), Brushes.Green, ref y);
        }
    }

    private static void DrawDebugLine(AvaloniaDrawingContext context, string text, IBrush brush, ref double y)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            12,
            brush);
        context.DrawText(formatted, new Point(10, y));
        y += formatted.Height + 2;
    }

    private StreamGeometry? _cachedGridGeometry;
    private CoreRect _cachedGridBounds;
    private float _cachedGridSize;

    /// <summary>Grid lines every <see cref="Settings.GridSize" />, as Trizbort drew them; hidden when they would be closer than 10 pixels.</summary>
    private void DrawGrid(AvaloniaDrawingContext context, CoreRect visibleWorld)
    {
        var gridSize = Settings.GridSize;
        if (gridSize <= 0) return;

        if (gridSize * ZoomFactor > 10)
        {
            var minX = (float)(Math.Floor(visibleWorld.Left / gridSize) * gridSize);
            var maxX = (float)(Math.Ceiling(visibleWorld.Right / gridSize) * gridSize);
            var minY = (float)(Math.Floor(visibleWorld.Top / gridSize) * gridSize);
            var maxY = (float)(Math.Ceiling(visibleWorld.Bottom / gridSize) * gridSize);
            var boundsRounded = new CoreRect(minX, minY, maxX - minX, maxY - minY);

            if (_cachedGridGeometry == null
                || Math.Abs(_cachedGridSize - gridSize) > 0.01f
                || !_cachedGridBounds.Equals(boundsRounded))
            {
                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    for (var x = minX; x <= maxX; x += gridSize)
                    {
                        ctx.BeginFigure(new Point(x, minY), false);
                        ctx.LineTo(new Point(x, maxY));
                        ctx.EndFigure(false);
                    }

                    for (var y = minY; y <= maxY; y += gridSize)
                    {
                        ctx.BeginFigure(new Point(minX, y), false);
                        ctx.LineTo(new Point(maxX, y));
                        ctx.EndFigure(false);
                    }
                }

                _cachedGridGeometry = geometry;
                _cachedGridBounds = boundsRounded;
                _cachedGridSize = gridSize;
            }

            // one screen pixel wide at any zoom
            var gridPen = Settings.Color[CoreColors.Grid].ToPen(1.0 / ZoomFactor);
            context.DrawGeometry(null, gridPen, _cachedGridGeometry);
        }

        if (Settings.ShowOrigin)
        {
            var originPen = Settings.Color[CoreColors.Grid].ToPen(1.5 / ZoomFactor);
            context.DrawLine(originPen, new Point(-25, 0), new Point(25, 0));
            context.DrawLine(originPen, new Point(0, -25), new Point(0, 25));
        }
    }

    /// <summary>
    /// Computes the canvas bounds for all elements in the project, optionally with margins.
    /// </summary>
    public static CoreRect ComputeCanvasBounds(Project? project, bool includePadding = false)
    {
        return MinimapTransform.ComputeCanvasBounds(project?.Elements, includePadding);
    }

    /// <summary>
    /// Draws the provided elements in depth/Z-order sequence onto the given drawing context.
    /// </summary>
    public static void DrawElements(
        AvaloniaDrawingContext context,
        IReadOnlyList<Element> elements,
        HashSet<Element>? selectedSet = null,
        Element? hoverElement = null,
        SpatialLineIndex? spatialLines = null,
        int spatialVersion = 1,
        bool drawRoomsAndLabels = true,
        bool drawConnections = true,
        IReadOnlyList<Element>? surroundings = null)
    {
        if (spatialLines == null)
        {
            spatialLines = new SpatialLineIndex();
            ConnectionDrawingAdapter.RebuildSpatialIndex(elements, spatialLines, spatialVersion);
        }

        // automatic object lists keep clear of the joins, rooms and other lists around them; join end labels keep
        // clear of those and of each other. Of everything on the map, not just what's in view: what's drawn depends on
        // where the view is, and a label that kept clear only of that jumped about as the view moved (following the
        // player round the maze, a split join's label flipped from one corner of the Brink of Pit to the other)
        var around = surroundings ?? elements;
        var previousObstacles = RoomDrawingAdapter.ObjectListObstacles;
        var previousClashes = ConnectionDrawingAdapter.LabelClashes;
        var previousDrawn = ConnectionDrawingAdapter.LabelDrawn;
        if (drawRoomsAndLabels) RoomDrawingAdapter.ObjectListObstacles = ObjectListObstaclesFor(around);
        if (drawConnections)
        {
            var (clashes, drawn) = LabelClashesFor(around);
            ConnectionDrawingAdapter.LabelClashes = clashes;
            ConnectionDrawingAdapter.LabelDrawn = drawn;
        }

        try
        {
            foreach (var element in elements)
            {
                var selected = selectedSet?.Contains(element) ?? false;
                var hover = element == hoverElement;

                if (element is Room room)
                {
                    if (drawRoomsAndLabels) room.DrawRoom(context, selected, hover);
                }
                else if (element is MapLabel label)
                {
                    if (drawRoomsAndLabels) label.DrawMapLabel(context, selected, hover);
                }
                else if (element is MapBackground background)
                {
                    if (drawRoomsAndLabels) background.DrawBackground(context, selected, hover);
                }
                else if (element is Connection conn)
                {
                    if (drawConnections) conn.DrawConnection(context, selected, hover, spatialLines, spatialVersion);
                }
            }
        }
        finally
        {
            RoomDrawingAdapter.ObjectListObstacles = previousObstacles;
            ConnectionDrawingAdapter.LabelClashes = previousClashes;
            ConnectionDrawingAdapter.LabelDrawn = previousDrawn;
        }
    }

    /// <summary>
    ///     What a join's end label must keep clear of: the other joins' lines, the rooms, their object lists (where last
    ///     drawn) and the labels drawn so far this frame. Counted with the things near it only.
    /// </summary>
    private static (Func<Connection, CoreRect, int> Clashes, Action<CoreRect> Drawn) LabelClashesFor(
        IReadOnlyList<Element> elements)
    {
        var segments = new List<(Connection Owner, Trizbort.Domain.Misc.LineSegment Segment, CoreRect Box)>();
        foreach (var connection in elements.OfType<Connection>())
        {
            foreach (var segment in connection.GetSegments())
            {
                var left = Math.Min(segment.Start.X, segment.End.X);
                var top = Math.Min(segment.Start.Y, segment.End.Y);
                segments.Add((connection, segment, new CoreRect(left, top,
                    Math.Max(1, Math.Abs(segment.End.X - segment.Start.X)),
                    Math.Max(1, Math.Abs(segment.End.Y - segment.Start.Y)))));
            }
        }

        // the segments by the cells of a coarse grid they cross, so a label looks only at those near it
        const float cell = 128;
        var cells = new Dictionary<(int, int), List<int>>();
        for (var index = 0; index < segments.Count; index++)
        {
            var box = segments[index].Box;
            for (var cx = (int)Math.Floor(box.Left / cell); cx <= (int)Math.Floor(box.Right / cell); cx++)
            for (var cy = (int)Math.Floor(box.Top / cell); cy <= (int)Math.Floor(box.Bottom / cell); cy++)
            {
                if (!cells.TryGetValue((cx, cy), out var list)) cells[(cx, cy)] = list = new List<int>();
                list.Add(index);
            }
        }

        var rooms = elements.OfType<Room>().ToList();
        var labels = new List<CoreRect>();
        int Clashes(Connection owner, CoreRect bounds)
        {
            var count = 0;
            var seen = new HashSet<int>();
            for (var cx = (int)Math.Floor(bounds.Left / cell); cx <= (int)Math.Floor(bounds.Right / cell); cx++)
            for (var cy = (int)Math.Floor(bounds.Top / cell); cy <= (int)Math.Floor(bounds.Bottom / cell); cy++)
            {
                if (!cells.TryGetValue((cx, cy), out var near)) continue;
                foreach (var index in near)
                {
                    if (!seen.Add(index)) continue;
                    var (other, segment, box) = segments[index];
                    if (!ReferenceEquals(other, owner) && box.IntersectsWith(bounds) && segment.IntersectsWith(bounds))
                        count++;
                }
            }

            foreach (var room in rooms)
            {
                if (room.InnerBounds.IntersectsWith(bounds)) count++;
                if (room.ObjectListBounds is { } list && list.IntersectsWith(bounds)) count++;
            }

            foreach (var label in labels)
                if (label.IntersectsWith(bounds))
                    count++;
            return count;
        }

        return (Clashes, labels.Add);
    }

    /// <summary>How far around a room an automatic object list looks for things in its way.</summary>
    private const float ObjectListSearch = 320;

    /// <summary>
    ///     What an automatic object list near a room must keep clear of: the segments of the joins, and the other rooms
    ///     and their object lists (where they were last drawn), within <see cref="ObjectListSearch" /> of it.
    /// </summary>
    private static Func<Room, (IReadOnlyList<Trizbort.Domain.Misc.LineSegment> Segments, IReadOnlyList<CoreRect> Obstacles)>
        ObjectListObstaclesFor(IReadOnlyList<Element> elements)
    {
        var segments = new List<(Trizbort.Domain.Misc.LineSegment Segment, CoreRect Box)>();
        foreach (var connection in elements.OfType<Connection>())
        {
            foreach (var segment in connection.GetSegments())
            {
                var left = Math.Min(segment.Start.X, segment.End.X);
                var top = Math.Min(segment.Start.Y, segment.End.Y);
                segments.Add((segment, new CoreRect(left, top,
                    Math.Max(1, Math.Abs(segment.End.X - segment.Start.X)),
                    Math.Max(1, Math.Abs(segment.End.Y - segment.Start.Y)))));
            }
        }

        var rooms = elements.OfType<Room>().ToList();
        return room =>
        {
            var near = room.InnerBounds;
            near.Inflate(ObjectListSearch, ObjectListSearch);
            var nearSegments = segments.Where(item => item.Box.IntersectsWith(near)).Select(item => item.Segment).ToList();
            var obstacles = new List<CoreRect>();
            foreach (var other in rooms)
            {
                if (ReferenceEquals(other, room)) continue;
                if (other.InnerBounds.IntersectsWith(near)) obstacles.Add(other.InnerBounds);
                if (other.ObjectListBounds is { } list && list.IntersectsWith(near)) obstacles.Add(list);
            }

            return (nearSegments, obstacles);
        };
    }

    /// <summary>
    /// Renders the map to an Avalonia drawing context at the given origin and scale.
    /// </summary>
    public static void RenderMap(
        AvaloniaDrawingContext context,
        Project project,
        CoreVector origin,
        double zoomFactor,
        double width,
        double height,
        IReadOnlyCollection<Element>? onlyElements = null)
    {
        if (project == null || width <= 0 || height <= 0) return;

        // 1. Fill Canvas Background
        var canvasBrush = DrawingAdapters.ToBrush(CoreColors.Canvas);
        context.DrawRectangle(canvasBrush, null, new AvaloniaRect(0, 0, width, height));

        // 2. Setup Matrix Transform
        var halfWidth = width / 2.0;
        var halfHeight = height / 2.0;
        var transformMatrix = Matrix.CreateTranslation(-origin.X, -origin.Y)
                              * Matrix.CreateScale(zoomFactor, zoomFactor)
                              * Matrix.CreateTranslation(halfWidth, halfHeight);

        using (context.PushTransform(transformMatrix))
        {
            var sorted = (onlyElements ?? (IReadOnlyCollection<Element>)project.Elements).ToList();
            sorted.Sort();
            DrawElements(context, sorted);
        }
    }

    /// <summary>
    /// Renders the full map extent of the project to a RenderTargetBitmap.
    /// Returns null if the map is empty or has zero extent.
    /// </summary>
    public static RenderTargetBitmap? RenderToBitmap(Project? project, double scale = 1.0)
    {
        if (project == null || project.Elements.Count == 0) return null;

        var plan = Trizbort.Export.ImageExportPlanner.Plan(
            project,
            null,
            null,
            new Trizbort.Export.ImageExportOptions { Scale = scale > 0 ? scale : 1.0 },
            Trizbort.Domain.AppSettings.ApplicationSettingsController.AppSettings);
        return RenderToBitmap(project, plan);
    }

    /// <summary>
    /// Renders the area and elements described by an image export plan (see <c>ImageExportPlanner</c>).
    /// Returns null when the plan is empty.
    /// </summary>
    public static RenderTargetBitmap? RenderToBitmap(Project? project, Trizbort.Export.ImageExportPlan? plan)
    {
        if (project == null || plan == null || plan.IsEmpty) return null;

        var bitmap = new RenderTargetBitmap(new PixelSize(plan.Width, plan.Height), new AvaloniaVector(96, 96));
        using (var ctx = bitmap.CreateDrawingContext())
        {
            RenderMap(ctx, project, plan.Bounds.Center, plan.Scale, plan.Width, plan.Height, plan.Elements);
        }

        return bitmap;
    }

    #endregion
}
