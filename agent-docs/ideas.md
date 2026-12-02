# Ideas waiting

Ideas Lee has raised that aren't being built yet. Talk them through with Lee before starting. When one is built,
take it off this list in the same PR.

## To fix next

- **Close map (Ctrl+W) should clear and close the navigation panel** (Lee, 30 Nov 2026).

## Tried exits (Lee, 30 Nov 2026, still thinking)

- **Problem:** in a maze, LOOK and EXITS don't list the ways out, so it's hard to know which exits have been tried.
- **Now:** nothing is recorded. When a move fails, automap only removes that way's stub.
- **Idea:**
  - Each room keeps a list of ways tried that go nowhere.
  - A display option shows or hides them as a small cross at or near each exit point.
  - Up and down (and in/out) need a mark of their own, e.g. small ↑ ↓ marks with a cross, inside the room's corners.
- **Open question:** should it be switched on for a selected area only (e.g. the maze), rather than the whole map?
- **Later:** a "which exits haven't I tried?" check.

## Other ideas

- Label styles in the theme and its designer.
- Translate the built-in theme names (they're in `core-text-allowed.txt` for now).
- A map key.
- Inform export: the question about custom room properties.
- Separate install id for betas (e.g. `TrizbortRecastBeta`), so a beta can be installed beside the stable version,
  optionally with its own settings folder.
- Joins on a room drawn taller for its objects: meet the drawn edge, and let a click on the grown part select the room.
