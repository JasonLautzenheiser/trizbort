# What a neat map looks like (13 Nov 2026)

> Design note: the target for automap's tidy as you go and for Tidy Map. The tables are measurements from 13 Nov 2026;
> the tidy has changed since.

These rules come from Lee's hand-tidied maps: Hollywood Hijinx (HH-Lee.trizbort, 13 Nov 2026) and five small puzzles, A–E. All of them are in the repository under `tests/automap/neat-layouts`, with rough and neat versions of A–E.

## Principles (Lee, 13 Nov)
- **Neat is a judgement, not one right answer.** A layout different from Lee's can still be acceptably neat. Tests should measure neatness (a score built from the rules below), not demand his exact positions.
- **Layout needs refactoring as the map grows.** A spot that was right for three rooms may be wrong for ten, so the tidy must be willing to rearrange a part of the map, not just nudge it.
- **Some maps are chaotic** (Colossal Cave). Make as much of the map logical as possible, and be flexible where it can't be.
- **What may bend, and what may not:**
  - Compass directions shouldn't bend.
  - Up and down may join wherever is neatest, if putting the room above or below gets messy.
  - Joins should never run across rooms.
  - Give busy rooms more space if that makes the map neater.
- **Ask Lee** when a layout question comes up. Lee will tidy more test maps on request.

## Grid and spacing
1. Every room sits on the 32-unit grid. A standard room is 96×64.
2. Rooms joined in a row or column are 64 apart vertically (one room height). Horizontally they are 64 apart (the roof) or 96 apart (the house).
3. A wider gap is fine when it lines rooms up with others, or keeps a spot clear (see rule 9). Example: the backyard ring has 192 gaps so its corners line up with the garden.
22. **One grid for straight and diagonal neighbours** (puzzle E). Neighbours sit one step apart: 160 across and 128 down (a room plus a 64 gap). A diagonal neighbour lands on a grid cell too, so its join runs exactly corner to corner at 45°. Straight and diagonal exits from the same room fit together on one 3×3 block.
23. **A busy room gets more space round it** (puzzle B). The hub with seven exits has 96 gaps on every side instead of 64, so the extra joins and their labels fit.
26. **Joined rooms sit closer than unjoined ones** (puzzle A, confirmed by Lee). The Library and Chapel aren't joined, so they are 96 apart, while joined rooms are 64 apart. Equal spacing would make it easy to miss that a join is absent. Closeness also shows that rooms are related. When two rooms want the same spot, the row stretches: the Hall–Study join was lengthened so the Library, Chapel and Gallery share one row and every join stays straight.

## Joins
4. **Compass joins are perfectly straight.** The two room centres share a row or a column, and the ports match the direction (n↔s, e↔w).
5. **Diagonal joins run at exactly 45°.** They go corner to corner, with the same gap across and down (64 and 64). The garden is a diamond: North, East, South and West around a centre.
6. **Up and down are drawn upright, with up towards the top of the page.** They use the off-centre ports (nnw on the lower room, s or ssw on the upper room) so they don't look like north or south. They are labelled "u" and "d" at the ends. Examples: the Kitchen and Cellar, and the chimney stack up to the roof. If above or below gets messy, up and down may go wherever is neatest.
7. **An exit that is both a compass direction and up or down** uses the compass port and is labelled with both, e.g. "north / down" and "south / up" at the Cliff and the beach stairs.
8. **A path that bends keeps truthful ports.** When "east" from South Junction arrives at Southeast Junction from the south, the join leaves by the east port and arrives at the south port, drawn slanted. The rooms are not moved to pretend the path is straight.
24. **One-way exits that don't lead back make a triangle** (puzzle D). The Thicket's south exit to the Stream stays dead straight. The Clearing sits off to one side, about halfway up. Each join leaves by its true port (north from the Clearing, west from the Stream) and arrives on the side of the room facing it (the Thicket's south-west corner, the Clearing's east side). An arrival port the game never named is chosen to face the join.
25. **Long straight runs stay straight** (puzzle C). A corridor of eight rooms is not folded.

## Rooms in relation to each other
9. **Room positions imply exits.** An unconnected room never sits at the standard spacing in a compass direction from another room, because it would read as an exit. Examples: the Cellar sits two rows below the Kitchen rather than beside the Living Room, and the Fireplace is pushed far west so the Kitchen and Cellar column doesn't look like the Living Room's west neighbour.
10. **Loops make rectangles with long, straight sides.** The backyard ring, with the garden inside it, is preferred over a compact layout with bends.
11. **Rows and columns are shared across the whole area,** not just between pairs of rooms. Where the game is symmetric, so is the map: the ring and the garden mirror each other about the centre column.
12. Rooms keep their geographic sense: north is up, and the game's description is respected (the fireplace is on the west wall).

## Floors (levels)
18. **Each floor is its own group.** Rooms reached by going up or down belong to a different floor and are kept apart from the floor they came from. They are not squeezed in among the ground-floor rooms, even when there's room. Going up or down is a move out of the floor's plane, so drawing it within the floor misleads. Examples: the Cellar and the Closet's floor -1 stop sit together, apart from the ground floor; the fireplace, chimney stack and roof form their own column, apart from the house.
19. **Joins between floors are long upright joins or split joins.** Once several floors are mapped, each floor will be laid out as its own cluster, and the stairs, lifts and chimneys between them are drawn as long upright lines or split joins.
20. **A floor with only a room or two can sit close by,** like the two floor -1 rooms. It gets its own layout once it has more rooms.
21. A crossing caused by keeping floors apart is acceptable (Kitchen–Cellar crosses Living Room–Fireplace). Keeping the floors separate matters more than avoiding that crossing.
27. **Up and down from a busy room go out past its neighbours** (puzzle B). With all four compass sides used, the Belfry (up) sits up and to the left, beyond the compass ring, and the Crypt (down) sits down and to the right. Both joins leave by the off-centre ports (nnw going up, sse going down) and run slanted. The In room (the Well) takes the nearest free diagonal corner, close in (north-east, with a 32 gap).

## Areas, stubs and labels
13. A building's interior is its own area, kept well apart from the outside and joined to it by a split join (Front Porch to Foyer).
14. Unexplored exits show as stubs on the right side of the room.
15. In, out and command joins sit wherever reads well, with the commands as end labels. The closet's two stops sit side by side for now, joined by a dashed line labelled "Pull first peg" and "Pull second peg". Once the upper floors are mapped, the stops will probably sit with their own floors, joined across floors as in rule 19.
16. Object lists stay clear of joins (moved by hand on Front Porch, Cliff and Garden West).
17. Lines don't pass through rooms, and crossings are avoided, except as in rule 21.

## Measuring neatness
Each rule that can be checked becomes a count. These counts are all zero, or close to it, on Lee's maps:
- rooms overlapping;
- joins running across a room;
- joins crossing;
- compass joins that aren't straight;
- diagonal joins that aren't at 45°;
- unjoined rooms as close as joined ones (rule 26);
- rooms on different floors side by side without a join between them (rule 18).

On Lee's 13 November map, every count is zero except one crossing, which rule 21 allows. A prototype measure exists as a Python script used while investigating; it is to be ported into the C# tests.

### Automap with tidy as you go (13 Nov, `AutomapLayoutRuns`)
| Transcript | Overlaps | Over rooms | Crossings | Bent compass | Off-45 diagonals | Unjoined as close | Floors mixed |
|---|---|---|---|---|---|---|---|
| Lee's ideal (Nov 6) | 0 | 0 | 0 | 0 | 0 | 2 | 0 |
| Nov 6 transcript | 0 | 0 | 0 | 1 | 1 | 5 | 1 |
| Old transcript | 0 | 0 | 2 | 5 | 2 | 3 | 1 |

In the old transcript, South Junction (the start room) lands in the middle of the garden. The Patio sits below the garden instead of between the junctions, and long slanted joins cross the map.

## What the tidy did to the neat maps (13 Nov, after the split-join fix)
All placed-by-hand marks were cleared, so the tidy was free to move any room. "Quick" is step by step; "Thorough" is the solver.

| Map | Quick | Thorough |
|---|---|---|
| A neat | leaves it | closes the Library–Chapel gap to 64 |
| B neat | pushes the four compass rooms and the floors further out; moves the Well onto an exact diagonal | rearranges it, breaking one join |
| C | leaves it | leaves it |
| D neat | stretches the triangle tall | stretches it and moves the Stream |
| E neat | leaves it | leaves it |
| Hollywood Hijinx | moves 6 rooms: the Cannon and Cliff up, the Foyer east, and the Cellar and Closet floor -1 up towards the Kitchen (breaks rule 18) | leaves it |

## Proposed approach
The step-by-step tidy can only nudge. Refactoring a layout needs the solver (CP-SAT, metro-map style), which already exists but doesn't model several of Lee's rules. The proposal:
1. **One neatness score**, built from the counts above with priorities, used both by the tests ("acceptably neat") and by the tidy.
2. **Extend the solver to Lee's rules:**
   - rule priorities:
     - hard: no overlaps, and no joins across rooms (not modelled today);
     - very strong: compass joins straight;
     - strong: unjoined rooms not at joined spacing, and floors kept apart;
     - weaker: crossings, length, and staying put;
   - up and down may take any direction, preferring above and below;
   - finer spacing (half steps), so unjoined rooms can sit 96 apart and busy rooms get more room.
3. **Refactor as you play:** the quick tidy after each move, and when it can't keep the hard and strong rules, the solver re-lays the neighbourhood within a time limit. The slide animation shows what moved.
4. **Tests:** Lee's neat maps must stay neat under the tidy, and the rough versions and transcripts must come out with near-zero counts.
