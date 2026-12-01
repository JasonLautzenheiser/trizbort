using System;

namespace Trizbort.Editor.Commands;

// How the right-click menus are laid out: a few items at the top, the rest grouped in submenus (Room, Shape, Swap,
// Rooms, Automap, Add, Arrange for a room; Line and Label for a join). Kept in one place so the whole menu can be
// seen at once; the commands themselves say only which targets they apply to.
public sealed partial class CommandCatalogue
{
  private void ArrangeContextMenus()
  {
    // a room
    // directions (satnav), near the top: where you'd look for them while playing
    Arrange("directions.to", null, 12, "1b-directions");
    Arrange("directions.from", null, 13, "1b-directions");
    Arrange("room.toggleDark", "room", 50, "5-room");
    Arrange("room.setStart", "room", 51, "5-room");
    Arrange("room.setEnd", "room", 52, "5-room");
    Arrange("room.toggleMoves", "room", 53, "5-room");
    Arrange("room.addStop", "room", 53, "5-room");
    Arrange("room.resetObjectList", "room", 53, "5-room");
    Arrange("room.shape.square", "shape", 54, "5-room");
    Arrange("room.shape.ellipse", "shape", 55, "5-room");
    Arrange("room.shape.rounded", "shape", 56, "5-room");
    Arrange("room.shape.octagonal", "shape", 57, "5-room");
    Arrange("room.swap.objects", "swap", 58, "5-room");
    Arrange("room.swap.names", "swap", 59, "5-room");
    Arrange("room.swap.formats", "swap", 60, "5-room");
    Arrange("room.swap.regions", "swap", 61, "5-room");
    Arrange("room.join", "rooms", 62, "6-rooms");
    Arrange("room.merge", "rooms", 63, "6-rooms");
    Arrange("room.split", "rooms", 64, "6-rooms");
    Arrange("room.newArea", "rooms", 65, "6-rooms");
    Arrange("room.setRegion", "rooms", 66, "6-rooms");
    Arrange("map.tidy", "rooms", 67, "6-rooms");
    Arrange("room.toggleAutomapPause", "automap", 68, "6-rooms");
    Arrange("automap.imHere", "automap", 69, "6-rooms", plainTitle: true);
    // only on a copy of a room, so they stay where they're seen
    Arrange("room.copy.goTo", null, 71, "7-copy");
    Arrange("room.copy.moveJoins", null, 72, "7-copy");
    Arrange("room.copy.ownRoom", null, 73, "7-copy");

    // a join
    Arrange("connection.plain", "line", 50, "5-connection");
    Arrange("connection.toggleDotted", "line", 51, "5-connection");
    Arrange("connection.toggleOneWay", "line", 52, "5-connection");
    Arrange("connection.reverse", "line", 53, "5-connection");
    Arrange("connection.label.up", "label", 54, "5-connection");
    Arrange("connection.label.down", "label", 55, "5-connection");
    Arrange("connection.label.in", "label", 56, "5-connection");
    Arrange("connection.label.out", "label", 57, "5-connection");
    Arrange("connection.toggleSplit", null, 58, "6-split");
    Arrange("connection.bringEnd", null, 59, "6-split");
    Arrange("connection.bringStart", null, 60, "6-split");

    // anything
    Arrange("project.addRoom", "add", 80, "8-add", contextTitle: true);
    Arrange("project.addLabel", "add", 81, "8-add", contextTitle: true);
    Arrange("element.sendToBack", "arrange", 82, "8-add");
    Arrange("element.bringToFront", "arrange", 83, "8-add");
  }

  /// <summary>
  ///   Puts a command in the right-click menu: in the submenu with id <paramref name="submenu" /> (null: at the top).
  ///   <paramref name="contextTitle" />: it has its own title there ("command.&lt;id&gt;.context", as "Room" under
  ///   Add); <paramref name="plainTitle" />: it uses its menu bar title there, not the one it has.
  /// </summary>
  private void Arrange(string id, string submenu, int order, string group, bool contextTitle = false,
    bool plainTitle = false)
  {
    if (!_byId.TryGetValue(id, out var command)) return;
    var arranged = command with
    {
      ContextSubmenu = submenu,
      ContextOrder = order,
      ContextGroup = group,
      ContextTitleKey = plainTitle ? null : contextTitle ? command.TitleKey + ".context" : command.ContextTitleKey
    };
    _byId[id] = arranged;
    _commands[_commands.IndexOf(command)] = arranged;
  }
}
