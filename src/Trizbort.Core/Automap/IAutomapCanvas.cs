using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;

namespace Trizbort.Automap;

// No default members: a wrapper (AvaloniaAutomapCanvas) that forgot one would silently do nothing in the app while the
// tests, on AutomapCanvas itself, pass.
public interface IAutomapCanvas
{
  /// <summary>
  ///   Find rooms matching the given name and, if the given description isn't null, the given description.
  ///   Never prompts; the caller decides what to do with ambiguous matches.
  /// </summary>
  RoomSearchResult FindRooms(string roomName, string roomDescription, RoomMatcher matcher);

  /// <summary>The one room on the map with this name; null if there's none, or more than one (a maze).</summary>
  Room OnlyRoomNamed(string name) => null;

  Room CreateRoom(Room existing, string name);

  Room CreateRoom(Room existing, MappableDirection directionFromExisting, string roomName, string line);

  /// <summary>
  ///   True while the map tidies itself after each move (<see cref="TidyAround" />): a new room whose spot is taken
  ///   goes there anyway and the tidy moves the other rooms aside, rather than the new room being put further away.
  /// </summary>
  bool MakeSpaceForNewRooms { get; set; }

  /// <summary>Label joins with short directions ("n / u / in") rather than whole words.</summary>
  bool AbbreviateDirections { get; set; }

  /// <summary>
  ///   Record that <paramref name="direction" /> leads from <paramref name="room" /> straight back to it ("north" in
  ///   the forest returns to the forest), as a loop from the room to itself.
  /// </summary>
  void ConnectLoop(Room room, MappableDirection direction);

  void Connect(Room source, MappableDirection directionFromSource, Room target, bool assumeTwoWayConnections);

  /// <summary>
  ///   Join two rooms the player travelled between by something other than a compass direction (a magic word, "enter
  ///   boat"). The join is one-way and dotted, labelled with <paramref name="command" />, and leaves each room on the
  ///   side facing the other. Using the same command the other way makes it two-way.
  /// </summary>
  void ConnectByCommand(Room source, Room target, string command);

  /// <summary>
  ///   As <see cref="ConnectByCommand" />, between two stops of a room that moves: a command join already leading the
  ///   other way ("pull first peg" down) becomes two-way, with this command at its other end ("pull second peg").
  /// </summary>
  void ConnectStops(Room source, Room target, string command);

  void AddExitStub(Room room, MappableDirection direction);

  void RemoveExitStub(Room room, MappableDirection direction);

  /// <summary>
  ///   Let the rooms near <paramref name="room" /> rearrange themselves so they don't get in each other's way
  ///   (<see cref="LayoutTidy" />). Called after the move's batch: a tidy is an undo step of its own, so undoing one
  ///   that went wrong keeps the new room.
  /// </summary>
  void TidyAround(Room room);

  /// <summary>
  ///   Automap is starting on the map as it is now (perhaps a map laid out already): the tidy after each move compares
  ///   the layout with this one, rather than with an empty map, so walking around it leaves it alone.
  /// </summary>
  void BeginRun()
  {
  }

  /// <summary>
  ///   <see cref="TidyAround" />, letting the window carry on (drawing the move, answering clicks) while the tidy is
  ///   worked out. Automap waits for it before the next move.
  /// </summary>
  Task TidyAroundAsync(Room room)
  {
    TidyAround(room);
    return Task.CompletedTask;
  }

  void SelectRoom(Room room);

  /// <summary>Automap is now in <paramref name="room" />: the view follows it, without selecting it.</summary>
  void FollowRoom(Room room) => SelectRoom(room);
  void RemoveRoom(Room otherRoom);

  /// <summary>
  ///   Start a group of map changes that is recorded as one undo step titled <paramref name="title" />. Dispose the
  ///   result to end the step. Keep it short: do not await anything while it is open, because the user cannot undo
  ///   or redo while a step is open. Returns null, starting nothing, while the user is part-way through a change of
  ///   their own (such as a drag); try again shortly.
  /// </summary>
  IDisposable BeginBatch(UiText title);

  /// <summary>
  ///   Find the room in the current project that is <paramref name="room" />, or null when it no longer exists. Undo
  ///   and redo replace room objects, so remembered rooms must be looked up again; a new room that reused a deleted
  ///   room's id doesn't count.
  /// </summary>
  Room ResolveRoom(Room room);

  /// <summary>
  ///   The rooms the map shows <paramref name="direction" /> leading to from <paramref name="room" />, by the joins'
  ///   labels or the sides they leave from.
  /// </summary>
  IReadOnlyList<Room> RoomsAlong(Room room, MappableDirection direction);

  /// <summary>
  ///   The rooms the map shows <paramref name="command" /> ("enter closet") leading to from <paramref name="room" />:
  ///   joins with that command among their ways out of the room.
  /// </summary>
  IReadOnlyList<Room> RoomsByCommand(Room room, string command) => System.Array.Empty<Room>();

  /// <summary>
  ///   <paramref name="direction" /> from <paramref name="from" /> doesn't lead to <paramref name="to" /> after all: it
  ///   comes off the join between them (and the join goes if nothing else leads along it).
  /// </summary>
  void ForgetWay(Room from, MappableDirection direction, Room to);

  /// <summary>
  ///   Where a new room reached from <paramref name="existing" /> going <paramref name="direction" /> (null: by a
  ///   command) would go, without adding it: for a preview. Null when not known.
  /// </summary>
  Trizbort.Domain.Misc.Rect? NewRoomBounds(Room existing, MappableDirection? direction);
}

public delegate bool? RoomMatcher(string roomName, string roomDescription, Room room);

/// <summary>
///   Result of searching for a room: a certain match (if any) and otherwise the possible (ambiguous) matches.
/// </summary>
public readonly record struct RoomSearchResult(Room Certain, IReadOnlyList<Room> Maybes);
