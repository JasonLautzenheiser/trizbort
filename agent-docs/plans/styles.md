# Room and label styles: plan (24 Nov 2026)

> Design note. Phase 1 (label styles) shipped; the theme designer (0.17, see [`theme-designer.md`](theme-designer.md))
> took over parts of phases 3 and 4. Where the code or the user guide says otherwise, they're right.

Lee, 24 Nov 2026. Style templates for rooms and labels (Forest, Dirt Track, Cave; Title, Note), kept centrally so
changing one restyles everything that uses it, in place of styling rooms one at a time.

## Status (25 Nov 2026)

- **Phase 1, label styles: done, in PR #72.**
  - Default label style sets nothing of its own, so labels look as before. A theme sets Default's colours.
  - Themes don't yet carry label style sets (phase 3).
- Phases 2 to 4: not started.

## Decisions

- **Styles first; per-room tweaks discouraged.** Room and label properties lead with a style picker. Overriding a single
  room's look stays possible, but behind a setting, and shown as "(modified)" with **Reset to style**.
- **Styles are based on other styles.** Each style names the style it's **based on** and sets only what differs;
  everything else comes from its base, and its base's base, up to Default. Change the font in a base and every style
  below it follows, unless one along the line sets its own. See "Based on" below.
- **Regions group, styles colour.** A region becomes a grouping (select, Set Region, export). A map setting can still
  colour rooms by region. Precedence: style, then region (if colouring by region), then the map default.
- **Region stripe**: a styled room shows its region as a thin coloured stripe, a map option that can be turned off. Its
  fill comes from its style, not its region.
- **Styles live in the map** (saved in the .trizbort file, edited in **Map Settings > Styles**). Each theme brings a set;
  applying a theme restyles the map's styles by name and adds the ones it lacks.
- **The old apps still see the look.** Recast writes each room's and label's resolved colours and shape alongside its
  style, so Trizbort and Trizbort 2 show the map the same way. On load, the style wins over those written values.
- **A room style can set everything**: shape and corners, border style and colour, lines (hand-drawn or straight),
  fill and second fill, text colours, the three fonts, the default size and where the object list goes.
- **Styles also carry room properties**: choosing Cave ticks Dark. That's a default; a room can untick it.
- **A label style**: font, size, bold and italic, text colour, outline, background and shape.
- **Markdown tick box stays** for now.
- **Old maps' per-room colours**: Recast analyses them when the map opens and, if the groups are clear (rooms sharing
  the same overrides), offers to make them styles based on Default (named after their shared region where there is
  one, else "Style 1"...), so nothing changes on screen and the overrides go. If they're not clear, it doesn't offer.
- **Automap**: new rooms get the default style for now. Rules (by name, or like the room you came from) can come later.

## "Based on"

- Each map has a **Default** room style and a **Default** label style at the top: complete, with every value set
  (what Map Settings' room colours and fonts are today). Every other style is based on Default or on another style.
- Each value in a style is either **its own** or **from its base**. The editor shows a value from the base greyed,
  with where it comes from ("from Underground"); changing it makes it the style's own, and a reset button by it
  returns it to the base's.
- The chain is followed upwards for each value: the first style along it that sets the value wins.
- A style can't be based on itself or on one below it (the list of bases leaves those out).
- Deleting a style: the styles based on it are based on its base instead, keeping what they set; its rooms move to its
  base too (or a style you choose).
- The Styles tab shows them as a tree: Default, then Underground, then Cave and Mine below it, and so on.
- A room's own overrides (behind the setting) are the last link in the same chain.
- Applying a theme sets its styles' values by name and keeps the map's "based on" links where the theme doesn't say.

## Later: custom properties (Lee's idea)

Map-defined room conditions beyond Dark: Underwater, Spores, Vacuum. Each one has a marking: a symbol in a corner, a
wavy border, a pattern fill. A style can set conditions by default, and Room Properties ticks them. These are listed in
the map (like regions), and themes can bring them. (Built as room properties in 0.17.)

## Phases (one PR each, tests and guide pictures with each)

1. **Label styles.** The Styles tab and its editor (tree, "based on", live preview); label fonts and sizes; the label's
   Style tab becomes a picker with **Edit styles...**; Default label style; themes carry label styles; old-app colours
   written.
2. **Room styles.** Room Properties leads with the style picker (and the several-rooms dialog too); the Default room
   style takes over the map's room defaults; style-carried properties (Dark); overrides behind the setting; analyse
   old per-room colours and offer styles when clear; regions as grouping, the region stripe option.
3. **Themes.** Each built-in theme gains a set of room and label styles; applying a theme restyles by name.
4. **Custom properties and markings.**
