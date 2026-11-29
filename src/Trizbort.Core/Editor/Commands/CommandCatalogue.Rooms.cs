using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Trizbort.Automap;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Editor.Input;

namespace Trizbort.Editor.Commands;

public sealed partial class CommandCatalogue
{
  /// <summary>Room commands: darkness, start/end, shapes, swaps, add room.</summary>
  private static void RegisterRoomCommands(CommandCatalogue catalogue)
  {
    var primary = ModifierKeys.Primary;

    // Lighting (025). Bare K needs no modifiers, so Primary+K never falls through to Toggle.
    catalogue.Register(new EditorCommand
    {
      Id = "room.toggleDark",
      ContextOrder = 50, ContextGroup = "5-room",
      Title = "Toggle _Darkness",
      MenuPath = "Edit/Rooms",
      Group = "1-lighting",
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(InputKey.K, ModifierKeys.None) },
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(room => !room.IsReference),
      IsCheckedFunc = s => s.PrimaryRoom != null && s.PrimaryRoom.IsDark,
      ExecuteAsyncFunc = s => Run(() => s.ToggleDarkness())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.toggleAutomapPause",
      ContextOrder = 62, ContextGroup = "5-room",
      Title = "_Disable Automap on This Room",
      DynamicTitle = s => s.PrimaryRoom != null && s.PrimaryRoom.AutomapPause
        ? "_Enable Automap on This Room"
        : "_Disable Automap on This Room",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(room => !room.IsReference),
      ExecuteAsyncFunc = s => Run(() =>
      {
        var rooms = s.Selection.Rooms.ToList();
        var on = !(s.PrimaryRoom ?? rooms[0]).AutomapPause;
        s.Execute(on ? "Disable automap on " + (s.PrimaryRoom ?? rooms[0]).Name : "Enable automap on " + (s.PrimaryRoom ?? rooms[0]).Name, () =>
        {
          foreach (var room in rooms) room.AutomapPause = on;
        });
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.toggleMoves",
      ContextOrder = 64, ContextGroup = "5-room",
      Title = "This Room M_oves",
      // says what choosing it does: a room that moves offers to stop it moving
      DynamicTitle = s => s.PrimaryRoom != null && (s.PrimaryRoom.Moves || s.PrimaryRoom.IsStop)
        ? "This Room Doesn't M_ove"
        : "This Room M_oves",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(room => !room.IsReference || room.IsStop),
      ExecuteAsyncFunc = s => Run(() =>
      {
        var rooms = s.Selection.Rooms.Select(room => room.IsStop ? room.ReferenceRoom : room)
          .Where(room => room != null && !room.IsReference).Distinct().ToList();
        if (rooms.Count == 0) return;
        var on = !rooms[0].Moves;
        s.Execute(on ? "This room moves" : "This room doesn't move", () =>
        {
          foreach (var room in rooms) room.Moves = on;
        });
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.addStop",
      ContextOrder = 65, ContextGroup = "5-room",
      Title = "Add Another _Stop",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && RoomCopies.CanAddStop(s.SelectedRooms[0]),
      ExecuteAsyncFunc = s => Run(() =>
      {
        var room = s.SelectedRooms[0];
        Room stop = null;
        s.Execute("Add another stop for " + room.Name, () => stop = RoomCopies.AddStop(s.Project.Elements, room));
        // selected, ready to drag to where the room goes
        if (stop != null) s.Selection.Set(new Element[] { stop });
      })
    });
    // copies of rooms: portals and a moving room's stops
    catalogue.Register(new EditorCommand
    {
      Id = "room.copy.goTo",
      ContextOrder = 66, ContextGroup = "5-room",
      Title = "_Go to the Room It Stands For",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && s.SelectedRooms[0].IsReference,
      ExecuteAsyncFunc = s => Run(() => s.JumpToReferencedRoom(s.SelectedRooms[0]))
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.copy.moveJoins",
      ContextOrder = 67, ContextGroup = "5-room",
      Title = "Move _Joins to the Room It Stands For",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && s.SelectedRooms[0].IsReference,
      ExecuteAsyncFunc = s => Run(() =>
      {
        var copy = s.SelectedRooms[0];
        var room = copy.ReferenceRoom;
        s.Execute("Move joins to " + room.Name, () => RoomCopies.MoveJoinsToRoom(s.Project.Elements, copy));
        s.Selection.Set(new List<Element> { room });
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.copy.ownRoom",
      ContextOrder = 68, ContextGroup = "5-room",
      Title = "Make It a Room of Its _Own",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && s.SelectedRooms[0].IsReference,
      ExecuteAsyncFunc = s => Run(() =>
      {
        var copy = s.SelectedRooms[0];
        s.Execute("Make " + copy.ReferenceRoom.Name + " a room of its own", () => RoomCopies.MakeRoomOfItsOwn(copy));
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.newArea",
      ContextOrder = 65, ContextGroup = "5-room",
      Title = "Move to a New _Area...",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => NewArea.CanMove(s.SelectedRooms),
      ExecuteAsyncFunc = MoveToNewAreaAsync
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.merge",
      ContextOrder = 63, ContextGroup = "5-room",
      Title = "_Merge Rooms",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Skip(1).Any(),
      ExecuteAsyncFunc = s => Run(() =>
      {
        // the room selected last is kept
        var rooms = s.Selection.Rooms.ToList();
        var keep = s.PrimaryRoom ?? rooms[^1];
        s.Execute("Merge rooms into " + keep.Name, () => RoomMerge.Merge(s.Project.Elements, keep, rooms));
        s.Selection.Set(new List<Element> { keep });
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.split",
      ContextOrder = 63, ContextGroup = "5-room",
      Title = "S_plit Room...",
      MenuPath = "Edit/Rooms",
      Group = "6-automap",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && !s.SelectedRooms[0].IsReference &&
                            RoomSplit.JoinsOf(s.SelectedRooms[0]).Count > 0,
      ExecuteAsyncFunc = SplitRoomAsync
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.forceDark",
      Title = "_Force Darkness",
      MenuPath = "Edit/Rooms",
      Group = "1-lighting",
      Gestures = new[] { new KeyGesture(InputKey.K, primary) },
      CanExecuteFunc = s => s.Selection.Rooms.Any(),
      ExecuteAsyncFunc = s => Run(() => s.ForceDarkness())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.forceLit",
      Title = "Force _Lighted",
      MenuPath = "Edit/Rooms",
      Group = "1-lighting",
      Gestures = new[] { new KeyGesture(InputKey.K, primary | ModifierKeys.Shift) },
      CanExecuteFunc = s => s.Selection.Rooms.Any(),
      ExecuteAsyncFunc = s => Run(() => s.ForceLighted())
    });

    // Start / end room (026).
    catalogue.Register(new EditorCommand
    {
      Id = "room.setStart",
      ContextOrder = 51, ContextGroup = "5-room",
      Title = "_Start Room",
      MenuPath = "Edit/Rooms",
      Group = "2-markers",
      Gestures = new[] { new KeyGesture(InputKey.F5, primary) },
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 1 && !s.SelectedRooms[0].IsReference,
      IsCheckedFunc = s => s.PrimaryRoom != null && s.PrimaryRoom.IsStartRoom,
      ExecuteAsyncFunc = s => Run(() => s.SetStartRoom())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.setEnd",
      ContextOrder = 52, ContextGroup = "5-room",
      Title = "_End Room",
      MenuPath = "Edit/Rooms",
      Group = "2-markers",
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(InputKey.F5, ModifierKeys.Shift) },
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(room => !room.IsReference),
      IsCheckedFunc = s => s.PrimaryRoom != null && s.PrimaryRoom.IsEndRoom,
      ExecuteAsyncFunc = s => Run(() => s.ToggleEndRoom())
    });

    // Shapes (027). Primary+E is Ellipse (the legacy canvas wrongly set square corners).
    RegisterResetObjectList(catalogue);
    RegisterShape(catalogue, "room.shape.square", "S_quare Corners", InputKey.H, RoomShape.SquareCorners, 53);
    RegisterShape(catalogue, "room.shape.ellipse", "_Ellipse", InputKey.E, RoomShape.Ellipse, 54);
    RegisterShape(catalogue, "room.shape.rounded", "_Rounded Edges", InputKey.R, RoomShape.RoundedCorners, 55);
    RegisterShape(catalogue, "room.shape.octagonal", "_Octagonal Edges", InputKey.D8, RoomShape.Octagonal, 56);

    // Swaps (029): exactly two rooms; distinguished by exact modifiers.
    RegisterSwap(catalogue, "room.swap.objects", "Swap _Objects", new KeyGesture(InputKey.W, ModifierKeys.None),
      CommandScope.Canvas, 57, s => s.SwapRoomObjects());
    // not Ctrl+W, which closes (Lee, 29 Nov 2026)
    RegisterSwap(catalogue, "room.swap.names", "Swap _Names", new KeyGesture(InputKey.W, ModifierKeys.Alt | ModifierKeys.Shift),
      CommandScope.Window, 58, s => s.SwapRoomNames());
    RegisterSwap(catalogue, "room.swap.formats", "Swap _Formats", new KeyGesture(InputKey.W, ModifierKeys.Shift),
      CommandScope.Canvas, 59, s => s.SwapRoomFormats());
    RegisterSwap(catalogue, "room.swap.regions", "Swap _Regions", new KeyGesture(InputKey.W, ModifierKeys.Alt),
      CommandScope.Canvas, 60, s => s.SwapRoomRegions());

    // Tidy Map...: asks which rooms and which way, works it out in the background, then applies it as one undo step.
    catalogue.Register(new EditorCommand
    {
      Id = "map.tidy",
      ContextOrder = 61, ContextGroup = "5-room",
      Title = "_Tidy Map...",
      MenuPath = "Edit/Rooms",
      Group = "5-tidy",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Project.Elements.OfType<Room>().Skip(1).Any(),
      ExecuteAsyncFunc = s => TidyAsync(s)
    });
  }

  /// <summary>The way Tidy Map tidied last time, offered first next time.</summary>
  private static TidyMethod _lastTidyMethod = TidyMethod.Quick;

  /// <summary>
  ///   Tidy Map...: asks which rooms (the whole map, or the selected rooms when more than one is selected) and which
  ///   way to tidy them, works the layout out off the UI thread with a progress bar, then moves the rooms as one undo
  ///   step. Tidied rooms lose their placed-by-hand mark. Cancelling at either step changes nothing.
  /// </summary>
  private static async Task TidyAsync(EditorSession session)
  {
    var selected = session.SelectedRooms.Count;
    var choice = await session.Prompts.ChooseTidyAsync(new TidyChoice(selected > 1, _lastTidyMethod), selected);
    if (choice == null) return;
    _lastTidyMethod = choice.Value.Method;

    var elements = session.Project.Elements.ToList();
    var rooms = choice.Value.SelectedOnly && selected > 1
      ? session.SelectedRooms.ToList()
      : elements.OfType<Room>().ToList();
    var plan = LayoutTidy.PlanTidy(elements, rooms, choice.Value.Method);
    var title = choice.Value.SelectedOnly && selected > 1 ? "Tidy selected rooms" : "Tidy map";
    var moves = await session.Prompts.RunWithProgressAsync(title, "Tidying the map...", plan.ExpectedMs, plan.Run);
    if (moves == null || moves.Count == 0) return;

    var before = RoomGlide.Positions(session.Project.Elements);
    session.Execute(title, () =>
    {
      // asked to tidy them, so they're no longer where the user put them by hand
      foreach (var room in plan.Rooms) room.PlacedByHand = false;
      LayoutTidy.TidyPlan.Apply(moves);
      GuessedEnds.Face(session.Project.Elements, plan.Rooms.ToList());
    });
    // the rooms slide to their new places on screen rather than jumping
    RoomGlide.Start(before);
  }

  private static void RegisterShape(
    CommandCatalogue catalogue, string id, string title, InputKey key, RoomShape shape, int contextOrder)
  {
    catalogue.Register(new EditorCommand
    {
      Id = id,
      ContextOrder = contextOrder, ContextGroup = "5-room",
      Title = title,
      MenuPath = "Edit/Rooms/Room Shape",
      Group = "3-shape",
      Gestures = new[] { new KeyGesture(key, ModifierKeys.Primary) },
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(),
      IsCheckedFunc = s => s.PrimaryRoom != null && s.PrimaryRoom.Shape == shape,
      ExecuteAsyncFunc = s => Run(() => s.SetRoomShape(shape))
    });
  }

  private static void RegisterSwap(
    CommandCatalogue catalogue,
    string id,
    string title,
    KeyGesture gesture,
    CommandScope scope,
    int contextOrder,
    System.Action<EditorSession> swap)
  {
    catalogue.Register(new EditorCommand
    {
      Id = id,
      ContextOrder = contextOrder, ContextGroup = "5-room",
      Title = title,
      MenuPath = "Edit/Rooms/Swap",
      Group = "4-swap",
      Scope = scope,
      Gestures = new[] { gesture },
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Count == 2,
      ExecuteAsyncFunc = s => Run(() => swap(s))
    });
  }

  /// <summary>
  ///   Split Room...: the room is two places with one name. Asks which joins go to the new room (the newest, automap's
  ///   way in, to start with) and, while automapping, which room the player is in; then splits it, in one undo step.
  /// </summary>
  /// <summary>Reset Object List Position: the selected rooms' object lists go back to automatic.</summary>
  private static void RegisterResetObjectList(CommandCatalogue catalogue)
  {
    catalogue.Register(new EditorCommand
    {
      Id = "room.resetObjectList",
      Title = "Reset Object List _Position",
      MenuPath = "Edit/Rooms",
      Group = "3-shape",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.SelectedRooms.Any(room => room.ObjectsPlaced),
      ExecuteAsyncFunc = s => Run(() =>
      {
        var rooms = s.SelectedRooms.Where(room => room.ObjectsPlaced).ToList();
        s.Execute("Reset object list position", () =>
        {
          foreach (var room in rooms) room.ResetObjectListPosition();
        });
      })
    });
  }

  /// <summary>
  ///   Move to a New Area...: the rooms selected, with the branches of the map hanging off them the user picks, move
  ///   together to clear space beside the map.
  /// </summary>
  private static async Task MoveToNewAreaAsync(EditorSession s)
  {
    var rooms = s.SelectedRooms.ToList();
    if (!NewArea.CanMove(rooms)) return;
    var names = rooms.Count == 1 ? "'" + rooms[0].Name + "'" : rooms.Count + " rooms";
    var branches = NewArea.Branches(s.Project, rooms);
    var chosen = branches.Count == 0
      ? branches
      : await s.Prompts.ChooseAreaBranchesAsync("Move " + names + " to a New Area", rooms, branches);
    if (chosen == null) return;

    var moving = rooms.Concat(chosen.SelectMany(branch => branch.Rooms)).Distinct().ToList();
    s.Execute("Move " + names + " to a new area", () => NewArea.Start(s.Project, moving));
    s.Selection.Set(moving.Where(s.Project.Elements.Contains).Cast<Element>().ToList());
    s.EnsureVisible(rooms[0]);
  }

  /// <summary>
  ///   Bring 'X' to 'Y': the room at one end of a split join (with the branches hanging off it the user picks) moves
  ///   beside the room at the other end, and the join is whole again.
  /// </summary>
  internal static async Task BringAcrossAsync(EditorSession s, bool end)
  {
    var join = s.Selection.Connections.Count() == 1 ? s.Selection.Connections.First() : null;
    if (join == null || !join.IsDrawnSplit) return;
    var room = end ? join.GetTargetRoom() : join.GetSourceRoom();
    var to = end ? join.GetSourceRoom() : join.GetTargetRoom();
    var branches = NewArea.Branches(s.Project, new[] { room }, to);
    var chosen = branches.Count == 0
      ? branches
      : await s.Prompts.ChooseAreaBranchesAsync("Bring '" + room.Name + "' to '" + to.Name + "'", new[] { room },
        branches);
    if (chosen == null) return;

    var with = chosen.SelectMany(branch => branch.Rooms).Distinct().ToList();
    s.Execute("Bring " + room.Name + " to " + to.Name, () => NewArea.Bring(join, room, with));
    s.Selection.Set(new List<Element> { room });
    s.EnsureVisible(room);
  }

  private static async Task SplitRoomAsync(EditorSession s)
  {
    var room = s.SelectedRooms.Count == 1 ? s.SelectedRooms[0] : null;
    if (room == null || room.IsReference) return;
    var joins = RoomSplit.JoinsOf(room);
    if (joins.Count == 0) return;
    var suggested = RoomSplit.Suggested(room);
    // where the player is matters only when automap has them in the room being split
    RoomSplitWhere? where = s.Automap.IsRunning && s.Automap.CurrentRoom == room ? RoomSplitWhere.New : null;
    var choice = await s.Prompts.ChooseRoomSplitAsync(room, RoomSplit.SplitName(s.Project, room.Name), joins,
      suggested == null ? new List<Connection>() : new List<Connection> { suggested }, where);
    if (choice == null) return;

    Room second = null;
    s.Execute("Split " + room.Name, () => second = choice.Exits != null
      ? RoomSplit.Split(s.Project, room, choice.Exits)
      : RoomSplit.Split(s.Project, room, choice.Moving));
    if (second == null) return;
    if (s.Automap.IsRunning)
    {
      if (choice.Where == RoomSplitWhere.New) s.Automap.SetCurrentRoom(second);
      else if (choice.Where == RoomSplitWhere.Original) s.Automap.SetCurrentRoom(room);
    }

    s.Selection.Set(new List<Element> { second });
  }
}
