# Automap layout: plan for a clearer, self-organising map (5 Nov 2026)

> Plan with Lee's decisions. Much of it has been built since (scored placement, tidy as you go, Tidy Map, the solver);
> see [`tidy-neatness-rules.md`](tidy-neatness-rules.md) for the later target and `06-automap.md` for how it works now.

## Why it gets messy now

Automap places each room once, at the moment it is found, and almost never reconsiders:

- **One room at a time.** A new room goes in the grid cell in the direction you moved. Since PR #26 it tries nearby clear cells first, but it still picks the *first* acceptable cell, not the best one.
- **Shoving instead of rearranging.** When nothing nearby is clear, `ShiftMap` pushes everything on that side of the map along. That opens a gap but stretches every join that crosses the cut, and those stretched joins then cut through other rooms.
- **No second look.** A room placed early in an awkward spot stays there, even when later moves show where it really belongs. The only exception is the "compass beats up/down" move from PR #26.
- **Games aren't grids.** Curved paths (the Hollywood Hijinx gardens), up/down, one-way exits, teleports and mazes can't all be drawn as straight unit-length grid joins. Some rule has to give, and today that happens by accident rather than by choice.
- **The map starts in the corner.** The first room goes at the map's origin, which the window shows at its top-left. Rooms to the north or west then pile up against the edge of the view (see "Start in the middle" below).

Measured on the scenario transcripts: the old Hollywood Hijinx transcript has 4 rooms sitting on joins that aren't theirs (5 before PR #26).

## What "clear" should mean

In priority order:

1. **No rooms overlap, and no join runs through a room.** These are hard rules.
2. **A join leaves each room from the side its direction says** (north from the top, and so on).
3. **Joins are short and straight.** One grid step is ideal. Longer, bent or curved joins are acceptable when the geography demands it.
4. **Few joins cross each other.**
5. **The map stays stable while you play.** Rooms don't jump around after every move, and anything you moved yourself stays where you put it.
6. **Every layout change is one undo step.**

## The approach

Rather than one big rewrite, build it in layers. Each layer is useful on its own.

### 1. Measure first

Extend the scenario harness so every transcript reports layout scores alongside the map summary:

- overlaps and rooms on joins (already reported),
- join crossings,
- joins leaving from the wrong side,
- total and longest join length,
- how far rooms moved per move (stability).

Record a baseline for Hollywood Hijinx and add a few new transcripts: Colossal Cave with its maze, a multi-floor house, and a long linear game. Each later layer then has to improve the numbers without breaking the maps.

### 2. Pick the best spot for a new room, not the first acceptable one

Replace first-fit with scoring. For each candidate cell within a few steps of the expected one, score:

- how close it is to the direction moved,
- join length,
- crossings it would create,
- whether it blocks an unexplored exit stub of a neighbouring room.

Take the lowest score. If no candidate is good, try **moving a small group** rather than the whole half-map: the new room's own neighbourhood, a short chain of rooms with few joins elsewhere. That is the same idea as the cliff and beach move, generalised.

### 3. Auto tidy after each move (on by default)

After each automap step, run a short, time-limited improvement pass on the rooms near the change, for example everything within two joins:

- Treat each join as a "spring" that wants its far room one grid step away in its direction. Compass joins are stiff; up/down/in/out are soft; teleports barely pull at all.
- Penalise overlaps, rooms on joins and crossings heavily, and penalise moving a room away from where it already is. That penalty is what keeps the map stable.
- Search by trying moves (shift a room or a small group by one cell, swap two rooms) and keep only those that lower the total. A few hundred tries is enough for a neighbourhood.
- Rooms you placed by hand are **pinned** and never move.
- The tidy is part of that move's undo step, so one Undo takes back the move and the tidy together.

### 4. Tidy on demand: all rooms, selected rooms, a region

Run the same optimiser for longer, over a chosen scope:

- **Tidy map:** every room.
- **Tidy selection:** only the selected rooms. Rooms outside the selection stay put, and joins to them still pull.
- **Tidy region:** every room in a Trizbort region (the room's own region from its context menu, or a region chosen in the panel).

Each press is one undo step. This is the answer for a map that is already a mess, including maps made before these changes.

### 5. Route joins instead of moving rooms when the geography demands it

When rooms can't all sit one step apart, as with curved paths or long corridors, draw the join around obstacles rather than through them. Use bends on a simple grid path (Trizbort already supports curve waypoints and extra vertices), and accept longer joins in preference to moving many rooms.

### 6. Structure that games actually have

- **Floors:** treat up/down as soft, so upstairs can sit beside the floor below, and optionally offset whole floors in their own band of the map.
- **Separate areas:** rooms reached only by teleport, or after a session break, form their own cluster placed in free space rather than squeezed next to where you were.
- **Mazes:** keep same-named maze rooms together in a compact block.
- **Regions:** keep rooms of one Trizbort region together when the layout allows.

### 7. Start in the middle, and room to grow in every direction

- **The first room goes in the middle of what you can see**, not at the map's corner, so the map has space to grow in all directions from the start.
- **Room positions can be negative.** The map already allows that (automap's own shifting relies on it), so north and west are no different from south and east.
- **Scrolling reaches a margin beyond the rooms in every direction**, about one screen or a fixed number of grid cells, so you can always pan out to the side the map is growing. The margin is limited, so you can't wander so far away that a stray room is lost several screens off.
- **Automap keeps the current room in view**, as it already does, and also keeps a little space around it.
- **"Find" for stray rooms:** fit-to-map (already there) shows everything, and the minimap marks rooms that are far from the rest.

## Controls

### Layout panel (beside the map, can be docked or hidden)

The buttons act straight away while you keep working on the map. There is no separate preview mode.

- **Auto tidy while automapping:** on/off (on by default), with **strength**: *Gentle* (small radius, few moves; default) or *Thorough*.
- **Tidy map**, **Tidy selection**, **Tidy region** (with a region picker), each one undo step.
- **Pin / unpin** the selected rooms, and **Unpin all**. Pinned rooms show a small pin badge.
- **What to respect** (advanced): keep exits on their compass side, keep floors apart, keep regions together.
- A one-line result after each tidy, for example "Moved 12 rooms, removed 3 crossings".

### Elsewhere

- Room context menu: Tidy around this room, Pin/Unpin, Tidy this region.
- The tidy commands also go in the menus and the command palette, with shortcuts.
- Moves made by the layout are animated briefly, so you can see what changed.

## Preview, or just Undo?

**No preview mode is needed.** Every tidy is a single undo step, so trying a tidy and pressing Undo already works as a preview, and a separate accept/cancel mode would be one more thing to learn.

Two small touches cover what a preview would have given:

- **The rooms that moved stay highlighted** briefly (or until the next action), with the result line in the panel, so you can see what changed before deciding to undo.
- **Hold to compare** (optional, later): hold a key to see the map as it was before the last tidy, and let go to return.

## Order of work

| Step | Work | Size |
|---|---|---|
| 1 | Layout scores in the scenario harness, baseline transcripts | Small |
| 2 | First room in the middle of the view; scroll margin around the map | Small |
| 3 | Scored placement and small-group moves | Medium |
| 4 | Pinned rooms (model plus saving in the file) | Small |
| 5 | Tidy engine; Tidy map / selection / region commands | Medium–large |
| 6 | Auto tidy after each move (time-limited, part of the move's undo step) | Medium |
| 7 | Layout panel, highlight of moved rooms | Medium |
| 8 | Join routing around rooms | Medium |
| 9 | Floors, separate areas, mazes, regions | Medium |

Steps 1–4 should already remove most of the "rooms in each other's way" mess.

## Decisions

Made:

1. **Auto tidy while playing: on by default** (*Gentle*), and can be turned off.
2. **Tidy map, Tidy selection and Tidy region**, all on demand, each one undo step.
3. **No preview mode:** Undo is the preview, plus highlighting of moved rooms.
4. **Start in the middle** with a limited scroll margin in every direction.

Still open (5 Nov 2026):

5. **Pinning:** should a room you drag be pinned automatically? (Suggested: yes, with Unpin all.)
6. **Floors:** beside each other (compact) or in separate bands (clearer, but bigger)?
7. **Existing maps:** should the tidy commands work on any map, including hand-drawn ones? (Suggested: yes; pinning protects anything you want kept.)
8. **Scroll margin:** one screen, or a fixed number of grid cells?
