# Join ways: design note (10 Nov 2026)

> Implemented in PR #33 (November 2026). Where the code says otherwise, the code is right; `06-automap.md` is the
> reference for automap as a whole.

## The model

Each `Connection` keeps a list of **ways** (`Connection.AutomapWays`, managed by `Trizbort.Automap.JoinWays`).

A way (`JoinWay`) records:
- which end of the join it leaves from (start or end);
- its kind:
  - **Direction**: north, up, in... It keeps the word it was first written with, such as "n" or "north".
  - **Command**: something the player typed, such as "climb up chimney".
  - **Label**: words the user wrote on an end, such as "through the arch".
- **Seen**: whether the player was seen going that way, or automap only assumed it (the assumed way back, a guessed far end).

## Labels are drawn from the ways

`JoinWays.Write`:
- **End label:** that end's ways. Compass directions come first, then the rest in the order learnt.
  - A single compass direction that the side already says is left off (except on loops).
  - Loops keep the order learnt.
- **Commands:** in the middle, unless the player was **seen** going back from the other end by a direction. Then they go on their own end's label, beside any directions there ("in / enter closet" at the foyer, with "north" seen back). A way back that's only assumed leaves commands in the middle.
- **Older attributes:** `AutomapCommand` (set on command-only joins), `StartTravelled` and `EndTravelled` (seen directions, plus "command" when that end's commands are on its label) are kept in step for GuessedEnds, LayoutTidy and older versions.

## The assumed way back

With two-way joins assumed, a new direction adds its opposite at the far end as an unseen way. That's skipped when the far room already has that direction leading elsewhere (`RoomsAlong`). Example: north out of the closet doesn't make the foyer's south lead to the closet when south from the foyer is the front porch. Similarly, a far end with no compass way of its own isn't moved to the opposite side if another join already leaves the room there (`AutomapCanvas.SideInUse`).

## The side of a room

`ConnectionEndLabels.SideDirection` decides when an end's side gives it a direction: when the end sits on one of the eight main sides **and its label names no direction**. So a join on the right of a room with no label goes east, but one drawn on the south side labelled "down" is down, not south as well.

The side never counts for:
- a command's join;
- an end left by a command;
- a loop;
- the far end of a one-way join (no way out of its room).

Join Properties shows that implied direction ("east") in the end's label box, so the user can see and change it. Left as it is, it's stored empty and stays hidden on the map.

## The user's edits win

`AutomapWaysFor` stamps what the ways were drawn as:
- the three labels;
- the side of any end whose label was left off because the side said it.

`JoinWays.Of` returns the stored ways only if the stamp still matches. Otherwise it reads the join from its labels and sides (`FromLabels`), the way automap read every join before this change. `FromLabels` works like this:
- an end's side counts as above;
- non-direction words on an end become Label ways (or Command ways if that end was left by a command);
- the middle label gives Command ways.

## Several rooms with one name

When a heading names a room, automap decides which room it means in this order:
1. **The map.** A join the way the player went (by its ways, wherever it leaves the room) leads to a room by that name. Or the player is going back the way a one-way join came (down after coming up), so it's the room that join came from. This is checked before the name search, so no question is asked when the map says.
2. **The description.** Of the rooms with that name, the one whose description starts the same way.
3. **Ask.** Asked only when several rooms share the name, or it's the room just left. A name only one room has is that room, whatever a later visit shows.

## One way, several rooms

A way (a direction, or a command written on joins) can lead to more than one room, as after Keep Both: "enter closet" from the cellar goes to the shaft, or into the closet once it has come down. Automap doesn't track conditions. It goes by what the game shows: the room the heading names, then the one whose description starts the same way (`Automap.OneOf`). If the reply has no heading, automap waits for the next one and joins nothing.

A game's question in brackets ("[Which peg do you mean, ...?]") counts as a question, so the answer ("second") is added to the command ("pull peg") when following labelled joins.

## Copies of rooms

Reference rooms (`Room.ReferenceRoomId`) are an existing Trizbort feature (#370). There are two kinds:
- **Stops** of a moving room (`Room.Moves`, saved as `moves`; `Room.IsStop` when the referenced room moves). A stop keeps the room's own name and stands for the room at another place it goes to (a lift's lower floor). Drawn with a blue up/down badge.
- **Portals** (`Room.IsPortal`: any other reference room), drawn "To Front Porch". Automap treats a portal as the room it refers to (`Automap.Real`). It joins through a portal that's next to the current room, rather than across the map (`Automap.Near`).

Both are drawn in the look of the room they stand for (`RoomDrawingAdapter.Look`). Room Properties shows only the name, subtitle and reference, with a note. The menu has Go to the Room It Stands For, Move Joins to the Room It Stands For, and Make It a Room of Its Own (`Editor.RoomCopies`). The room-only toggles are off for copies.

Automap rules:
- Copies are never found by name (FindRooms skips reference rooms). The map finds them.
- In a moving room, a way out known to lead somewhere other than the heading means the player is at another stop. That's the stop where that way does lead to the heading, or else a new stop joined by the last command (`ChangeStopAsync`). No question is asked.
- The same-direction question offers **'X' moves**. It marks the room as moving and adds the first stop.
- Going into a moving room by name from a room joined to one of its stops ("enter closet" in the cellar) means that stop (`AtStop`).

## Where you are

While automap runs, its current room is drawn with a blue dashed ring (`RoomDrawingAdapter.AutomapRoom`, set by the map before drawing). The ring is separate from the selection, so clicking about the map doesn't lose it.

## Split joins

`Connection.Split` (saved as `split`) draws a join as a stub out of each room, labelled with the room at the other end ("to Building", "xyzzy: to Building", or "from Debris Room" at the far end of a one-way join). It stays one join, so automap needs nothing special. `GetSegments` returns the two stubs, so hit-testing, bounds and the minimap follow. Curve waypoints are off while it's split.

To jump to the far room, click a stub's label (`Connection.SplitLabelBounds`, recorded by the drawing; `EditorSession.JumpFromSplitLabel`), or Ctrl-click the stub (`EditorSession.JumpAlongSplitJoin`).

**Start a New Area Here** (`Editor.NewArea`) moves a room clear of the map and splits its joins to the rooms it leaves. It used to make portal rooms instead; split joins replaced that.

## Saved

The ways are saved as two optional attributes: `automapWays` (ways separated by `;`, each `end,kind,direction,seen,escaped-text`) and `automapWaysFor`. They are carried by copy/paste (CopyController) and undo (snapshots save the map XML).

## Not done yet (possible follow-ups)

- Code export (Inform, TADS...) still reads labels. It could export each way as its own exit, including commands.
- `Automap.LabelledJoinEnd` (following commands written on joins) still reads label text. That's deliberate, since labels the user typed count there.
- Editing a join's ways directly (seen or assumed, commands) in Join Properties. Today it shows labels plus the side's implied direction.
- New areas: naming a region for the area, and a button for it in the automap panel.
- Split joins: a checkbox in Join Properties; bends on a split join are ignored, not removed.
