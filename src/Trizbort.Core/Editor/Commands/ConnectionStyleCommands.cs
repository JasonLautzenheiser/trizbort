using System.Linq;
using System.Threading.Tasks;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Editor.Input;

namespace Trizbort.Editor.Commands;

/// <summary>Plain / Dotted / One Way, Reverse Line and Rotate Connector commands.</summary>
public static class ConnectionStyleCommands
{
  private static readonly KeyGesture[] _plainGestures = { new KeyGesture(InputKey.P, ModifierKeys.None) };
  private static readonly KeyGesture[] _dottedGestures = { new KeyGesture(InputKey.T, ModifierKeys.None) };
  private static readonly KeyGesture[] _oneWayGestures = { new KeyGesture(InputKey.A, ModifierKeys.None) };
  private static readonly KeyGesture[] _reverseGestures = { new KeyGesture(InputKey.V, ModifierKeys.None) };

  /// <summary>A join between two different rooms, which can be drawn split.</summary>
  private static bool CanSplit(Connection connection)
  {
    var source = connection.GetSourceRoom();
    var target = connection.GetTargetRoom();
    return source != null && target != null && source != target;
  }

  /// <summary>The split join selected, alone: the one Bring 'X' to 'Y' works on.</summary>
  private static Connection SplitJoin(EditorSession s) =>
    s.Selection.Connections.Count() == 1 && s.Selection.Connections.First() is { IsDrawnSplit: true } join ? join : null;

  private static void RegisterBring(CommandCatalogue catalogue, string id, bool end)
  {
    // "Bring 'Cellar' to 'Kitchen'...", naming the rooms when a split join is selected
    UiText Title(EditorSession s)
    {
      var join = SplitJoin(s);
      if (join == null) return new UiText("command." + id);
      var room = end ? join.GetTargetRoom() : join.GetSourceRoom();
      var to = end ? join.GetSourceRoom() : join.GetTargetRoom();
      return new UiText("command." + id + ".named", room.Name, to.Name);
    }

    catalogue.Register(new EditorCommand
    {
      Id = id,
      DynamicTitle = Title,
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      ContextTargets = ContextTargets.Connection,
      CanExecuteFunc = s => SplitJoin(s) != null,
      ExecuteAsyncFunc = s => CommandCatalogue.BringAcrossAsync(s, end)
    });
  }

  public static void Register(CommandCatalogue catalogue)
  {
    catalogue.Register(new EditorCommand
    {
      Id = "connection.plain",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      Gestures = _plainGestures,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 50, ContextGroup = "5-connection",
      ExecuteAsyncFunc = s => Run(() => s.ApplyPlainConnectionSettings())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "connection.toggleDotted",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      Gestures = _dottedGestures,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 51, ContextGroup = "5-connection",
      ToolbarOrder = 66, ToolbarGroup = "2-edit", ShowInToolbar = true, IconKey = "IconDotted",
      IsCheckedFunc = s => CurrentStyle(s) == ConnectionStyle.Dashed,
      ExecuteAsyncFunc = s => Run(() =>
        s.SetConnectionStyle(CurrentStyle(s) == ConnectionStyle.Dashed ? ConnectionStyle.Solid : ConnectionStyle.Dashed))
    });
    catalogue.Register(new EditorCommand
    {
      Id = "connection.toggleOneWay",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      Gestures = _oneWayGestures,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 52, ContextGroup = "5-connection",
      ToolbarOrder = 67, ToolbarGroup = "2-edit", ShowInToolbar = true, IconKey = "IconOneWay",
      IsCheckedFunc = s => CurrentFlow(s) == ConnectionFlow.OneWay,
      ExecuteAsyncFunc = s => Run(() =>
        s.SetConnectionFlow(CurrentFlow(s) == ConnectionFlow.OneWay ? ConnectionFlow.TwoWay : ConnectionFlow.OneWay))
    });
    catalogue.Register(new EditorCommand
    {
      Id = "connection.reverse",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      Gestures = _reverseGestures,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 53, ContextGroup = "5-connection",
      CanExecuteFunc = s => s.Selection.Connections.Any(),
      ExecuteAsyncFunc = s => Run(() => s.ReverseSelectedConnections())
    });

    catalogue.Register(new EditorCommand
    {
      Id = "connection.toggleSplit",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 54, ContextGroup = "5-connection",
      CanExecuteFunc = s => s.Selection.Connections.Any(CanSplit),
      IsCheckedFunc = s => s.Selection.Connections.FirstOrDefault(CanSplit) is { Split: true },
      ExecuteAsyncFunc = s => Run(() =>
      {
        // a long join drawn as a stub out of each room, labelled with the room at the other end ("to Building")
        var joins = s.Selection.Connections.Where(CanSplit).ToList();
        if (joins.Count == 0) return;
        var on = !joins[0].Split;
        s.Execute(on ? new UiText("undo.splitJoin") : new UiText("undo.joinUpSplitJoin"), () =>
        {
          foreach (var join in joins) join.Split = on;
        });
      })
    });

    catalogue.Register(new EditorCommand
    {
      Id = "connection.toggleUnreliable",
      MenuPath = "edit/joins",
      Group = "3-connection",
      Scope = CommandScope.Canvas,
      ContextTargets = ContextTargets.Connection,
      ContextOrder = 55, ContextGroup = "5-connection",
      CanExecuteFunc = s => s.Selection.Connections.Any(),
      IsCheckedFunc = s => s.Selection.Connections.FirstOrDefault() is { Unreliable: true },
      ExecuteAsyncFunc = s => Run(() =>
      {
        // it doesn't always lead where it's drawn (at random, or by the state of the game): directions take it only
        // when there's no other way
        var joins = s.Selection.Connections.ToList();
        if (joins.Count == 0) return;
        var on = !joins[0].Unreliable;
        s.Execute(on ? new UiText("undo.markJoinUnreliable") : new UiText("undo.markJoinReliable"), () =>
        {
          foreach (var join in joins) join.Unreliable = on;
        });
        if (s.Directions.HasRoute) s.Directions.Go();
      })
    });

    // a split join: bring the room at one end across to the other, and join them whole again
    RegisterBring(catalogue, "connection.bringEnd", true);
    RegisterBring(catalogue, "connection.bringStart", false);

    // Rotation has no menu entry in the reference, so these are key-only.
    RegisterRotate(catalogue, "connection.rotate.cw", InputKey.OemOpenBrackets, ModifierKeys.None, true, false);
    RegisterRotate(catalogue, "connection.rotate.ccw", InputKey.OemCloseBrackets, ModifierKeys.None, false, false);
    RegisterRotate(catalogue, "connection.rotate.ctrlCw", InputKey.OemOpenBrackets, ModifierKeys.Primary, true, true);
    RegisterRotate(catalogue, "connection.rotate.ctrlCcw", InputKey.OemCloseBrackets, ModifierKeys.Primary, false, true);
  }

  private static void RegisterRotate(
    CommandCatalogue catalogue, string id, InputKey key, ModifierKeys modifiers, bool clockwise, bool ctrlFlag)
  {
    catalogue.Register(new EditorCommand
    {
      Id = id,
      Hidden = true,
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(key, modifiers) },
      CanExecuteFunc = s => s.Selection.Count == 1 && s.Selection.Primary is Connection connection &&
                            connection.ConnectedRoomToRotate(!ctrlFlag) != -1,
      ExecuteAsyncFunc = s => Run(() => s.RotateSelectedConnector(clockwise, ctrlFlag))
    });
  }

  /// <summary>The style the toggle shows: the primary selected connection's, otherwise the new-connection default.</summary>
  private static ConnectionStyle CurrentStyle(EditorSession session)
  {
    return session.Selection.Primary is Connection connection ? connection.Style : session.NewConnection.Style;
  }

  private static ConnectionFlow CurrentFlow(EditorSession session)
  {
    return session.Selection.Primary is Connection connection ? connection.Flow : session.NewConnection.Flow;
  }

  private static Task Run(System.Action action)
  {
    action();
    return Task.CompletedTask;
  }
}
