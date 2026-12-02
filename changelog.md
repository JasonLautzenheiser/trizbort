# Trizbort: Recast change log

Trizbort: Recast is a cross-platform rebuild of [Trizbort](https://github.com/JasonLautzenheiser/trizbort), the
interactive fiction map editor first written by [Genstein](https://github.com/genstein) and continued by
[Jason Lautzenheiser](https://github.com/JasonLautzenheiser) and contributors. It opens and saves the same `.trizbort` maps.

This file lists what Recast changes compared with Trizbort 1.7.4.1, the last release before this fork. The Windows-only
app's own history, from Trizbort 1.x through this fork's 2.x releases, is in [legacy/changelog.md](legacy/changelog.md).

Recast version numbers start again at 0.9 and follow [semantic versioning](https://semver.org/). Releases are tagged
`recast-vX.Y.Z`; headings here leave out the prefix.

## [Unreleased]

### Fixed

- Closing a map now clears and closes the Directions panel, so an old route cannot remain when a new or closed map is open.

## [0.17.2-beta] - 2026-12-01

### Fixed

- Windows called Recast "Trizbort.Avalonia" (in Task Manager, Open with and the program's details). It's now
  **Trizbort: Recast** there, with Lee Oades as the publisher in installed apps. Windows may remember the old name
  for a while.

## [0.17.1-beta] - 2026-12-01

0.17.0-beta was tagged but not published: GitHub couldn't build its Mac downloads. This is the same release.

### Added

- Object lists line up with their room: above or below it by its left edge, middle or right edge, either side by its
  top, middle or bottom, or inside it along the bottom, to the left, middle or right. Older maps' lists move to the
  nearest of these. A list inside a room goes under its name, in up to three columns when it's long, and the room can
  be drawn taller to fit it: Map Settings sets both for the map, and each room can choose for itself.

  ![Object lists inside rooms, in columns.](https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/objects-inside.png)

- **Change a theme by clicking it**: in **Map Theme**, click a part of the sample map (a room name, subtitle, object
  list, join, its label, a room, the dark corner, the end room, a selected room, the room under the mouse, the map)
  and a small toolbar appears beside it, off the rooms, with its font, size (− and +), colours, line thickness, arrow
  size, how far joins go straight out of rooms, and room shape. Drag the object list round the room: a grey dot marks
  each place it can go. Undo and Redo work as you go.

  ![Map Theme: one of your themes, with the room name chosen and its toolbar beside it.](https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/map-themes.png)

- **Duplicate** a theme in Map Theme to make your own copy to change and rename; it's how you change a built-in theme.
- **Room properties**: as well as Dark, a room can be **Underwater**, a **Light source** or **Dangerous**, or have
  properties you add yourself. Tick them in Room Properties, for one room or several. Each has a mark drawn over its
  rooms (a corner, a band along an edge, a pattern or a badge). The properties and their marks belong to the map:
  add and change them on Map Settings' Room properties page. A theme leaves them alone, but says how prominent marks
  are: Map Theme makes them all bolder or fainter.

  ![Map Settings' Room properties: Dark, Underwater, Light source and Dangerous, each with its mark.](https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/map-settings-properties.png)

- **Languages.** Choose the language Recast is in under **Application Settings > General > Language**. English (UK)
  is built in; other languages are downloaded when you choose them (so Recast doesn't carry every language) and used
  from the next start. English (US) is the first. Nearly all of Recast's text can be translated: the menus, messages,
  windows, panels and tooltips. Translators: everything to translate is in `lang/`, with a sheet saying what each
  piece of text is and where it's shown.

  ![The Language setting in Application Settings.](https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/language.png)

### Changed

- **Map Settings** no longer has Colours and Fonts tabs, or the line width, arrow, stalk, label gap, room shape,
  dark-corner, object list position and hand-drawn settings: they're all in Map Theme.
- **Applying a theme reshapes rooms that had the map's usual shape**, so a theme's room shape shows on the map.
- **The selection's glow** uses the theme's selected colour (it was always yellow).
- **Map Theme** shows a picture of each theme, in the list and larger beside it, so you can see a theme before you
  apply it. The theme the map uses is chosen; a map changed since its theme is listed first as Custom.
- **Imported themes stay**: **Import Theme...** adds the theme to a My themes list for every map. **Export Theme...**
  saves the chosen theme to a file. Rename your themes in place or **Delete** them.
- **Applying a theme asks** whether to change rooms and lines that have their own colours or shapes, only when the
  map has some. The checkbox for this has gone.
- **Infer Default Room Style has gone**: it now happens as a map opens. Styling most rooms share becomes the map's
  default, so the map looks the same and themes and Map Settings changes reach those rooms.
- Wording: **Center on Current Room**, **Select Room Nearest Center** and the label alignment **Center** (the middle,
  as in English everywhere), and **Glow around the room** in Application Settings.
- **Automap:** each way that leads straight back into the room you're in gets a loop of its own on its own side. Going
  west and then south in a maze room used to give one loop on the left labelled "w / s".

  ![A maze room where west, south and up each loop back.](https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/loops.png)

### Fixed

- **Room Properties:** the **Object syntax** hint stayed on screen over other apps when you switched away from
  Trizbort. It's now part of the dialog.
- **Map Statistics** fits a small window (a tiling desktop's quarter of the screen): its buttons were out of reach
  below it.
- **Reset View** (Home) goes to the middle of the whole map, at 100%, as in the original Trizbort, and **Reset Zoom**
  (Ctrl+0) zooms to 100% where you are. Both used to jump to the map's starting point, usually its top-left corner.

## [0.16.5-beta] - 2026-11-29

### Added

- **On a Mac, the menus are in the menu bar at the top of the screen**, as in other Mac apps, with **About**,
  **Settings...** and **Quit** in the Trizbort Recast menu and a **Window** menu (**Minimize**, Cmd+M). Cut, copy,
  paste and undo there work on a text box when you're typing in one.
- **Alt+drag** (**Option+drag** on a Mac) drags a copy of what's selected.
- **View > Full Screen**: F11, or Control+Cmd+F on a Mac.
- **File > Close Map** (Ctrl+W, Cmd+W on a Mac) closes the map, asking to save it first.
- **Shift+F10** or the Menu key opens the right-click menu for what's selected, on Windows and Linux.
- On a Mac, **Cmd+I** opens Properties (Get Info, as in the Finder), and **Cmd+9** fits the whole map in the window.

### Changed

- **Ctrl+click** (**Cmd+click** on a Mac) adds a room to the selection or takes it out, as in a file manager. It used
  to only take away. **Ctrl** with a box does the same for each thing in the box.
- **Next Move** and **Previous Move** in automap are **Alt+Right** and **Alt+Left** (Option on a Mac), like Forward
  and Back in a browser. F10 and F9 open the menus and side panels on Windows and Linux.
- **Swap Names** is **Alt+Shift+W**, as Ctrl+W now closes the map.
- **Exit** is called **Quit** on Linux and Mac, as each calls it.
- **On Linux**, where Ctrl+Shift with a letter A to F or a number types special characters, Select Rooms in Regions is
  **Ctrl+Alt+R**, and saving Inform 6 or 7 source has no key (Ctrl+Alt+6 and 7 still copy it).

## [0.16.4-beta] - 2026-11-28

### Changed

- **The Edit menu is shorter**, so it fits on a laptop's screen: the commands for joins (plain, dotted, one way, reverse,
  split, unreliable, bring a room across, and up, down, in and out) are in **Edit > Joins**, and **Select Start Room**
  and **Select Rooms in Regions** are in **Edit > Select Special**.
- **Label Properties:** **Save as a New Style...** and **Reset to Style** are at the top of the label's own appearance,
  by its heading, so they're in view without scrolling.
- The guide explains the keys a Mac laptop doesn't have (fn+Left for Home, and so on) and the symbols the menus show
  for them, and why macOS may ask again for permission to open your files after an update.

### Fixed

- **On a Mac, Control-click is a right-click**, opening the menu, as in other Mac apps. It used to take the room out of
  the selection, and holding Control showed a pointer with a minus sign. Cmd-click still takes a room out.
- **Room Properties opens with the name selected**, so typing replaces it. The same goes for the first box of any
  dialog with a one-line box at the top.
- **On a Mac, Recast is called Trizbort Recast** in the menu bar and Force Quit, not "Avalonia Application".
- **Export Image** fits its window to what's in it, so OK and Cancel are no longer cut off on a Mac.
- **Check for Updates** keeps saying "You have the newest version": just after Recast started, the check Recast makes
  at start-up could finish after it and close the bar.

## [0.16.3-beta] - 2026-11-28

### Changed

- **The user guide now has everything useful from the original Trizbort help**, written for Recast, with new pictures:
  ports and handles, room borders, automap's guessed exits, the right-click menus, checking a map with Validation,
  every keyboard shortcut, and where your settings are kept. It also now covers Recast's own additions that were
  missing: undo in full, touchscreens, image export sizes, what happens when something goes wrong, and the map gliding
  and re-laying itself out while automapping. The Help menu's **Original Trizbort v1 Help** link has gone.
- **Each release starts with a Download table**: the one file to download for Windows, an Apple Silicon or Intel Mac,
  or Linux, linked, and what to do with it. The other files are portable copies and Recast's own update files.

### Fixed

- **Application Settings' General tab scrolls** when the window is shorter than its settings, so Updates and the
  options below it can be reached; the window also opens shorter, to fit smaller screens.

## [0.16.2-beta] - 2026-11-27

### Added

- **A disk image for Macs**: `TrizbortRecast-osx-arm64.dmg` (Apple Silicon) or `TrizbortRecast-osx-x64.dmg` (Intel).
  Open it and drag Trizbort Recast to Applications, the usual way to install a Mac app. It updates itself, like the
  `-Portable.zip`.

## [0.16.1-beta] - 2026-11-27

### Fixed

- **Macs can update themselves.** 0.16.0-beta left out the Mac update packages. To get updates, install
  `TrizbortRecast-osx-arm64-Portable.zip` (Apple Silicon) or `TrizbortRecast-osx-x64-Portable.zip` (Intel) from this
  release: unzip it and drag Trizbort Recast to Applications. Updating on a Mac is new and hasn't been tried on one
  yet, so reports are very welcome.

## [0.16.0-beta] - 2026-11-26

This beta is about **looking after itself, and labels that look the part**. Recast now **updates itself**: it says when
a new version is out and, if you like, downloads it and installs it when you restart, from the new Windows installer,
the Linux AppImage or the Mac app (betas get betas until you choose). **Double-clicking a map** opens it in Recast.
**Label styles** give labels a shared look (font, colours, outline, background, shape and where the text sits) that
changes everywhere at once. **Backgrounds** shade parts of the map, several rooms' properties can be set together, and
there's a **new user guide**, online and in Help.

### Added

- **Double-click a map to open it in Recast.** The Windows installer sets this up, and on Windows and Linux any copy
  does it at start-up while **App Settings > General > Open .trizbort files with Recast** is on (the default). Turn
  it off to leave `.trizbort` files to another app. On a Mac, Finder does it once Recast is in Applications.
- **Label styles.** A label's look (font and size, bold and italic, text colour, outline, background, shape, and where the
  text sits: left, centre or right, and top, middle or bottom)
  comes from a style kept in the map. Choose it on the label's **Style** tab, which shows the label's text in each
  style; **Manage Styles...** there, or Map
  Settings > **Styles**, makes and changes them. A style is **based on** another and sets only what differs, the rest
  coming from the style above it, up to **Default** (each value says where it comes from, with **Reset** to take it
  from there again). Deleting a style moves its labels to the style it was based on. One label can still be changed
  on its own with **Modify this label's appearance...** (and **Reset to Style**), but a style is the better way:
  **Save as a New Style...** there makes a style with the label's look, and the label uses it. Labels in
  older maps keep how they look. Labels can now have their own font and size. Older versions open the map with each
  label drawn as it is now. A theme sets the Default style's colours. Choosing a style keeps a label's size and
  where its text wraps; it only grows taller if a bigger font needs it.
- **Several rooms' properties at once**: select some rooms and choose **Properties...** (Alt+Enter, or right-click).
  It has the same tabs as one room's properties, without what only one room can have: set darkness, Moves, Don't
  automap from here, where the object lists go, shape, border, lines, region and colours for all of them; anything
  they differ on shows as mixed and stays as each room has it unless you change it. One undo step.
- The region list in **Room Properties** (one room or several) ends with **Add New Region...**: it opens Map Settings
  at a new region, and the room takes it when you press OK.
- **Backgrounds**: coloured shapes behind parts of the map, to set them apart whatever regions the rooms are in.
  Select some rooms and press **B** (or right-click, **Add Background**) and one is drawn round them; with nothing
  selected, it goes where the mouse is. Inside one is map like any other, for clicking and boxing the rooms on it:
  pick the background up by its edge, or Alt+click inside it, to move it (on its own), resize or delete it.
  Its properties are its colour, border, shape (as rooms') and hand-drawn or straight lines. Older versions open
  the map without them.
- **A new user guide for Recast** (Help > Online Help, F1): short pages on drawing the map, labels, automap,
  settings, exporting and keyboard shortcuts, with pictures, and a
  [What's new](https://github.com/leeoades/trizbort/blob/master/Docs/whats-new.md) page with the highlights of each
  release. The guide to the original app and Trizbort 2 is still there, in `legacy/Docs`.
- **Add New Region...** at the foot of a room's **Set Region** menu, and **New Region...** in **Change Region**,
  open Map Settings at the Regions tab with a new region to name. Press OK and the selected rooms are put in it (one
  undo step); Cancel and nothing changes, with the rooms still selected. These work before a map has any regions,
  too.
- **Recast updates itself.** It checks for a new version a few seconds after it starts (and on **Help > Check for
  Updates...**) and shows a bar under the toolbar. **App Settings > General > Updates** chooses what happens:
  *Check for updates, but let me choose whether to download and install them*; *Download updates, but let me choose
  when to install them* (the default), which waits for **Restart to Update**; or *Install updates automatically*,
  which installs it when you close Recast. **Get test versions (betas)** gets betas too; until it's chosen, a beta gets betas and moves
  on to the full release when it's out. Turn it off on a beta and Recast offers to go back to the last full release. This works for copies installed from `TrizbortRecast-win-x64-Setup.exe`, the Linux `.AppImage`, and
  the Mac app from `TrizbortRecast-osx-*-Portable.zip`, which each release now includes. The plain zips and
  tar.gz still work as before, but don't update themselves. (The Mac updates are untested so far.)

### Changed

- A **selected label** has the same yellow glow behind it as a selected room, rather than a thick outline over its
  border, so you can still see its border.
- **Help > Online Help** opens the user guide as a website, https://leeoades.github.io/trizbort/, with a menu, search
  and a dark mode. It's the guide for the latest release.
- **Automap's guesses** read more plainly. A way you hadn't tried is "unexplored" (not "isn't on the map yet",
  which jarred once it was drawn); one that comes back to the same room says it looks like it loops back; and
  where other rooms share the name, it says so ("Another room on the map is also called Maze"), rather than that
  they look alike.
- The default region is called **No Region** on screen, rather than "NoRegion". (Maps still save it as before, so
  the original Trizbort reads them.)
- **Always assume two-way connections** in the automapping dialog is now **Assume joins go both ways**, with **J**
  as its shortcut. Each option in the dialog has an ⓘ: hover over it (or tab to it) for more about what the option
  does.
- The automapping dialog is shorter. **Show the game screen** is gone: show or hide it on the automap panel.
  **Label directions in short** is gone: the map's **Direction words** setting draws join labels as you like. **Rooms
  with the same name** is gone: automap always tells such rooms apart by the map and their descriptions, asking when
  it can't. **Don't ask again** in **Which room does it mean?** now lasts until automap stops, rather than until it
  was turned off in the dialog.

### Fixed

- After Recast **didn't close properly**, the question about your unsaved changes now says when recovering them is instead of
  the map you were opening, and its buttons are **Recover**, **Delete** and **Ask Me Next Time**. If you recover them,
  the status bar says the other map wasn't opened.
- **Add Link…** in a label links the words you'd selected, to a room or to an object's room. They were lost when
  the link panel opened, so the link went in beside them.
- **Directions** take a magic word back once you've used it both ways ("xyzzy" from the debris room to the building,
  then back). Automap drew the join both ways but only wrote down the first, so directions didn't know the way back.
- **Map Theme** names a theme's room shape as the rest of the app does ("Straight Edges", not "SquareCorners").
- **Application Settings** no longer says Smart Save's options aren't used: it says what Smart Save does with them.

## [0.15.0-beta] - 2026-11-22

This beta is about **mazes, and knowing where you are**. In a maze of rooms all alike, automap now says when it
guessed which room you're in, and why, and lets you put it right straight away; Split Room draws both rooms, so you
click the ways that belong to the other; and rooms that share a name keep it, with their description, so automap
knows them when you come back. A token on the map, like a playing piece, shows where you are. Labels can be written
in Markdown, with tables and links to rooms, and grow to fit as you type. Joins can be marked unreliable, and join
labels written one way across the whole map. This is still a beta: keep backups and
[report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **Automap guessed where you are**: when automap decides which room you came into without asking, and it could
  be another, a box under Where You Are says what it guessed and why ("West from Maze (coins) leads to Maze (keys)
  on the map, so automap took you there. Rooms called Maze look alike, so it may be another."), as soon as you've
  made the move. **Wrong Room: Choose…** puts it right: pick the room you're really in, of the others with its name,
  or a new one, and the way you came moves there. **That's Right** puts the box away. It shows for a way followed on
  the map into a room that shares its name, a room already on the map reached a new way, and a new room made where
  others have its name (with Don't Ask Again on): pick the room it was, described differently now.
- **Where you are** is a token on the room automap has you in, like a playing piece on a board:
  a wooden disc with a hurricane lantern burnt into it, a brass coin, a wooden pawn, a "You are here" sign, painted
  and pewter figures (an adventurer, a detective, a valkyrie, a wizard), or your own
  picture (a transparent PNG, or an SVG). It slides to the next room as you move, stays big enough to find however
  far you zoom out, and you can drag it onto the room you're really in. Choose it in **App Settings**, **Map**, under
  **Where you are**, where the tokens are shown side by side, with **Load Your Own…**.
- **Markdown labels**: tick **Markdown** in a label's properties to format its text: headings, **bold** and
  *italic*, lists, rules, tables, and links. `[[Room Name]]` links to a room: click it on the map to select the room
  and glide to it (`[[Room Name|other words]]` to show other words, `[[Maze#42]]` for one of several rooms with a
  name; **Copy Room Link** on a room's right-click menu copies its link). `[text](https://...)` opens a web page.
- The label properties have a bigger text box, with a toolbar: select some words and press **B** (Ctrl+B) for bold
  or **I** (Ctrl+I) for italic (again to take it off), make lines a heading or a list, **Insert Table** for a table
  to fill in, and **Add Link…** (Ctrl+K) for a panel listing the map's rooms or objects alphabetically, narrowed as you
  type in its search; click a room on the map to choose it there. The outline, background, shape and text colour are
  on a **Style** tab.
- A label grows to fit its text as you type: taller for more lines, and wider for a long line of plain text or a
  Markdown table (a Markdown paragraph wraps at the label's width). Delete text and it shrinks back, but no smaller
  than it was. The label on the map shows what you type while its properties are open; **Cancel** puts it back as it
  was.
- **Unreliable joins**: a join that doesn't always lead where it's drawn, because the game picks at random
  (Bedquilt in Colossal Cave) or it depends on what you've done (a closet left on another floor). Directions take it
  only when there's no other way, and say so. Mark one with **Unreliable** in the join's properties, **Unreliable
  Join** on its right-click menu, or **Mark Join Unreliable** on a step in the directions. A command the map shows
  leading from one room to more than one place counts as unreliable without marking.
- Room properties list the other ways the game has described a room, under **Also described as** below its
  description (the Twopit Room once the beanstalk has grown). Unlock the room to remove one.
- Directions: right-click a step and choose **Avoid This Route** to get there another way (without the PLOVER
  spell, say). The ways avoided are listed in the panel, each with **Allow** to take it again.
- The join properties have a **Split** tick box, as **Split Join** on the join's right-click menu.
- **Which room does it mean?** shows, under each room's name, its subtitle and, after a small box, the objects in it;
  when those don't tell it apart from another with that name, the ways out of it and where they lead. The description
  is shown beside the list, not in it. In a maze of rooms all alike
  the list no longer reads "Maze", "Maze", "Maze".
- **Which room does it mean?** shows the objects in the room picked in an **Objects** box beside the list, side by side
  as pills, so many long ones take only a few lines.
- Clicking one of the rooms asked about on the map, while **Which room does it mean?** is open, picks it in the list.
- The automap panel shows the transcript it's reading under its title (the full path on hover), with **Open Folder**
  and **Copy Full Path** buttons.
- Joins that go the same way out of the same side of a room to different rooms ("enter closet" from the Foyer, to the
  Closet and to the Top of Closet) are drawn as one join out of that room, with one label, forking near the rooms
  they lead to. They're still separate joins: only the drawing changes.
- **Add Current Room** shows on the automap panel only when you're somewhere not on the map.
- Drag a split join's label ("to Debris Room") to move it. The stub runs on to it, drawn as any join is, and it keeps
  its place beside its room as the room moves; dragged back to the tip, it snaps home. A click still goes to the room it
  names. Saved with the map.
- Map Settings, Lines & Grid, has a **Join labels** section: always label N, E, S, W; always label NE, SE, SW, NW;
  always label Up, Down; and **Direction words**, to draw the directions in every join label as written, abbreviated
  (n, u) or in full (north, up), so a map with a mix of "u" and "up" reads one way. A sample room shows the result.
- The join properties have a compass button beside the Start and End text: press the directions (and Up or Down) to
  pick them, with a Custom box for anything else, and the label is written for you ("n / up / xyzzy").

### Changed

- **Automap: This Is a Different Room** is no longer on a room's right-click menu: **Wrong Room: Choose…** in the
  automap panel does it.
- In Split Room, a join that goes both ways is two ways, out and back in, as each can belong to a different room;
  the way you just came in is chosen to start with. Moving one half splits the join into two one-way joins (west from
  the gold room to the rod room stays; east from the rod room goes, one way, into the new room). Rooms that share a
  name are told apart by their objects ("west → Maze (rod)"), and the rooms are headed Original and New.
- In a join's properties, ticking **One Way Arrow** points the arrow from the Start room to the End room, and
  **Flip** beside it turns it round.
- **Split Room** draws both places as the map does, the original on the left and the new one on the right, each
  way in and out a line from its side with an arrow and labels: click a line to move it across. A loop back into
  the room is drawn as a loop; moved across, it becomes a one-way join from the original into the new room. Split
  Room no longer asks where you are: while automap has you in the room, you're in the new one ("New: you are
  here").
- The other of two rooms with one name, from Split Room or automap, has the same name and description ("Maze", not
  "Maze (2)"), so automap recognises it when you come back.
- The room automap has you in glows (teal, unlike the yellow of the selection) instead of having a dotted blue ring.
  Change the colour, or turn the glow off, in **App Settings**, **Map**.
- The Windows and Linux downloads keep the app's graphics libraries as files beside it, instead of unpacking them
  to a temporary folder each time it starts, which some antivirus tools took for malware. Keep the files from the
  download together.
- **Centre on Current Room** only moves the map: it no longer selects the room you're in.
- Ctrl + mouse wheel zooms a full step a notch, as the wheel alone does, instead of 1%. **View > Zoom In 1%** and
  **Zoom Out 1%** still zoom finely.
- The join properties no longer say which way a one-way arrow points beside **One Way Arrow**: the rooms are named
  above the Start and End boxes.
- In a room automap made, the room dialog shows the name and description read-only, with a padlock beside each:
  automap knows the room again by them. Clicking a padlock asks, then lets you edit them.
- Join Properties name the room above each end's box, and Start is always the room on the left (or the upper one,
  when they're more one above the other), whichever end the join was drawn from. With One Way Arrow ticked, it says
  which way the arrow points ("from Garden to Hall").
- When a way out you've already mapped leads somewhere new (east from the Hall to the Pantry, and now to the Kitchen),
  automap asks a simpler question: **Both Are Right** (both joins stay, a new room beside the one the way led to
  before, a room already on the map staying where it is), **'Hall' Moves**, or **A Different 'Hall'**. Keep Room 1,
  Keep Room 2, Keep Both and Cancel are gone: both rooms are things you saw. Automap waits for the answer before mapping
  on, playing to the end or live too.
- A way automap only assumed (the way back along a join) that turns out to lead somewhere else is put right without
  a fuss, rather than counted as a way out leading somewhere new.
- Shift-click adds to the selection and Ctrl-click (Cmd-click on macOS) takes away from it; a marquee does the same.
  Before, Ctrl added and Shift toggled. While you hold Shift the pointer shows a +, and while you hold Ctrl a −.
- The directions stop when you arrive: the route stops glowing and Stop reads Go again. Asking for directions to
  where you already are says so, with nothing to stop.

### Fixed

- A join automap took to go both ways, whose way back turned out to lead elsewhere (north from the maze room looping
  back into it), no longer comes into the room on top of the new way: drawn split, its end in the room was only a
  guess, so it moves to a free side facing where it comes from.
- Going into a room whose name three or more rooms share, each described its own way (Colossal Cave's maze of passages
  all different), with a description none of them has (the maze all alike), adds a new room instead of asking which.
- Dialogs spell directions in full ("east to Maze", not "e to Maze"); only the map abbreviates them.
- The other room made by Split Room, or by automap, has the room's description, not an empty one.
- Starting automap at the end of a transcript, it knows where you are straight away: the last room the transcript
  names, when only one room on the map has that name.
- After playing a game live, **Previous Move** goes back to the right place in the transcript, and **Next Move** plays
  on from there. Each move played live put automap a line further on than it was, so going back could land past the
  end of the transcript ("Move 75 of 75" at a move in the middle) and Next Move did nothing.
- **Previous Move** (F9) goes back through a transcript automap started at the end of, as it does after playing
  one through. The transcript so far shows in the automap panel, and automap works out which room you were in from
  the room names in it.
- **Tidy Map** tidies maps automap made: rooms touching, or a join running across a room, were left as they were
  when the rooms counted as placed by hand, which every automapped room does, so often nothing moved.
- The join properties show a one-way join the way its arrow points: Start is the room it leaves, End the room it
  goes to (Bedquilt to the Large Low Room showed the Large Low Room first).
- A split join's stub leaves its room on the side its label is on: "d" with its label below and right of the Brink of
  Pit no longer leaves from the top left (facing the far room) with its line crossing the room to the label.
- A room the game describes differently as play goes on (the Twopit Room as the beanstalk grows) is asked about once:
  picking it in **Which room does it mean?** keeps its new description with it, now while **Tracking only** too, and
  the question says so. The other descriptions are saved with the map (as `otherDescription` elements; older versions
  keep only the first), so you aren't asked again after opening it again, and editing the room's description in its
  properties keeps them.
- While the map follows you (tracking round a maze), join end labels no longer jump from one side of a room to the
  other as the view moves: they keep clear of everything on the map, not only of what's in view.
- **Quick Find** (Ctrl+F) opens with the caret in its text box, ready to type.
- The room dialog's tick boxes under **Reference** wrap onto a second line in a narrow window,
  instead of cutting off **Don't automap from here**.
- A way out that leads to different rooms at random (north from Bedquilt, in Colossal Cave) is asked about once:
  once the map shows it leading to both, automap no longer asks whether to keep both each time you go that way.
- Words you write in the middle of a join ("random chance") stay in the middle when you go through it and back.
  Before, automap moved them onto an end label ("n / random chance").
- Marking some joins as a door closed the app ("Automap direction vector should not be zero"): the door icons went
  by the middle piece of the line, which can have no length. They now go by its longest piece.
- Back in a room in brief mode, where the game shows only what's lying about ("There is an enormous clam here"),
  automap no longer takes that for a new description and asks which room it is: it isn't a description.
- Going the way a loop shows ("s" drawn from a maze room back into it) keeps you in that room. Before, in a maze of rooms with the same name, it asked which room it was every time.
- A dotted **?** join (a way through automap didn't map) that you've labelled with directions ("east") now leads that way. Before, going east still asked which room it was, and choosing the room at its end added a second join east and took "east" off your label.
- **Which room does it mean?** shows nothing on the map until a room is picked: before, it showed the outline of a new room with none picked. The outline goes when the question is answered, not at the next click on the map.
- While automap is **Tracking only**, **Which room does it mean?** offers **<Somewhere not on the map>** instead of **<Add a new room>**, with no outline, and says to switch to **Mapping** to add a room. Before, it offered a new room that tracking only never added.
- Without the game's descriptions (not a verbose transcript), going a way the map doesn't show into one of several rooms with the same name (a maze of rooms all alike) asks which room it is. Before, automap took the first room with that name on the map without asking, and joined the room you left to it.
- In a maze of rooms all alike (every room "Maze", with the same description), **Tracking only** follows the map,
  as mapping does: the way you went from the room you're in says which room you're in now. Before, it stayed in the
  first of them.
- Answering **Which room does it mean?** with a room keeps the view on it, where automap now has you, instead of
  going back to where it was.
- Going a way the map doesn't show into one of a maze of rooms all alike asks which room it is (or, making a best
  guess, makes a new room), instead of joining the way to the first of them.
- A command typed in a room before that leads somewhere new (`enter closet` from the Foyer led to the Top of Closet,
  and now to the Closet) asks, as a direction does, instead of quietly making a new room.
- A join's end label with no room beside its line goes in a corner beside where the join meets the room, rather than
  across another join ("enter closet / in" out of the Foyer's corner, not across the join out of its south side).
- Walking around a map you've laid out yourself no longer tidies it into a mess. Rooms you've placed by hand are left
  as you placed them against each other, side by side or with a join across one, rather than counting as clutter
  that the tidy pushed the whole map aside to clear; and automap starts from the map as it is, so the first moves
  don't lay out a map that was laid out already.
- Merge Rooms joins a way there and a way back that each of the merged rooms had one of: `enter fireplace` from the
  Living Room into one Fireplace, and east out of the other back into the Living Room, become one join, with
  `enter fireplace` at the Living Room end and east at the Fireplace end, instead of two one-way joins.
- A command on a join that the game refused ("The closet door is closed.") no longer moves you along the join. With
  no room name in the reply, automap only moves you inside a room that moves; anywhere else you're still where you
  were, so the next move is mapped from there (not from the closet, making a Top of Closet off it).

## [0.14.0-beta] - 2026-11-16

This beta is about **finding your way, and playing without waiting**. Directions work like a satnav along the map's
joins, with the route glowing on the map, and follow you as you play. Next Move no longer freezes the window while
the map is tidied, and each tidy is an undo step of its own. Automap Settings open from the panel while you play,
Play to the End shows how far it's got, automap keeps track of you when you cancel or LOOK, and a moving room can be
given another stop by hand. This is still a beta: keep backups and
[report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **Add Another Stop** on a moving room's right-click menu (Room). When automap didn't see the room move (the
  closet went down to the cellar, and you walked out without going back), it adds a copy of the room, a stop of the
  same room, beside it, joined from the room you right-clicked by a dashed one-way join labelled **?** (automap
  replaces it with what moved the room the first time it sees it happen), for you to drag to where it went.
- **Best guess which room** can be turned off again. Ticking **Don't ask again** when automap asks which room you're
  in used to last until automap stopped, with no way back. It's now a setting in Automap Settings, remembered between
  runs. Untick it to be asked again. The question says where to find it, and is now **Don't ask again: make a best
  guess**.
- **Automap Settings while automapping**: the ⚙ on the automap panel opens them. Changes take effect from the next
  move, and are kept for next time. **Tidy the map as I go** and **Show the game screen** have moved there from the panel,
  which is less cluttered.
- **Rooms with the same name** is a group of its own in Automap Settings: **Don't ask which one you're in: make a
  best guess**, and **Ignore descriptions: a room's name alone says which room it is**, which replaces "Treat
  transcript as VERBOSE" (the same setting, the other way round, and rarely needed).
- **Play to the End shows its progress.** While automap plays through the moves left, a progress bar in the automap
  panel shows how far it's got, so it's clear when it has finished; the map is locked (you can look around it, not
  change it) until then, or until you pause.
- **Add Current Room** in the automap panel. When you cancel the question about a way that now leads somewhere new,
  and the room is new, automap still knows you're there: the panel shows "Room C (not on the map)", and Add Current
  Room puts it on the map beside the room you came from (not joined) and maps on from there.
- **Directions**, like a satnav. Right-click a room and choose **Navigate to Here**: while automapping, a Directions
  panel beside the map lists the commands to type to get there from where you are, following the joins on the map.
  As you play, each step drops off the top; go another way and it reroutes; and it says when you've arrived, or that
  the map shows no way there. **Navigate from Here...** chooses where to start instead, so you can get directions
  without automapping. The route glows blue on the map. Ways automap only assumed are marked, and ways you've been
  are preferred. **Copy Commands** copies them to paste into the game. While directions are showing, **Go** reads
  **Stop**: it clears them and keeps From and To. **From Where You Are** shows only while automapping.

### Changed

- **A tidy after a move is an undo step of its own.** The move goes on the map first, then the tidy ("Tidy the map"),
  so undoing a tidy that went wrong keeps the new room.
- **Automap no longer selects the room you're in.** The blue ring shows where you are; the selection stays whatever
  you chose, so a stray Delete or arrow key no longer acts on your room. **Centre on Current Room** still selects it.
- **Room Moves** is now **This Room Moves**, or **This Room Doesn't Move** when it already does.

### Fixed

- **Next Move no longer freezes the window while the map is tidied.** Every few moves, laying the map out again
  held up the window for a second and a half (automap runs alongside the window, and the solver ran there too). The
  new room now shows straight away; the tidying is worked out in the background and follows a moment later.
- **A side taken by a split join stays taken.** In Hollywood Hijinx, going north from the Closet back to the Foyer
  pulled the Closet right underneath the Foyer, though south from the Foyer is the Front Porch (drawn far off, with a
  split join). Tidying now keeps rooms off a side a split join leaves by.
- **A way between areas set apart with a split join is split too.** With the house drawn away from its grounds and
  a split join to the front porch, finding another way out (onto the patio) no longer draws a long join right across
  the map, and tidying no longer drags the house over towards the gardens.
- **The view keeps your room in the middle while automapping.** When tidying the map moved the room you're in,
  the view only scrolled far enough to bring it back inside the edge, or (after the map was laid out again in the
  background) not at all, so the room could end up stuck at the side. It now follows the room back to the middle.
- **Cancel no longer loses track of where you are.** Cancelling the question about a way that now leads somewhere
  else, when you've come to a room already on the map, maps no join but carries on from that room, so the next move
  is joined to it.
- **LOOK checks where you are by the description too.** In a maze where every room has the same name, looking about
  in a room automap had wrong (its description is another room's) now puts automap in that room, before the next
  move is joined to the wrong one.

## [0.13.0-beta] - 2026-11-15

This beta is about **neater maps as you play**. Tidying as you go now lays the map out again when it learns it was
wrong, balances symmetric places, keeps rooms that aren't joined further apart, and slides rooms into their new
places instead of making them jump, all without holding up the game. Rooms you've placed by hand make way rather
than being pulled back. Automap also keeps track of you in mazes whose rooms share a name but not a description.
This is still a beta: keep backups and [report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **The map rethinks itself when it learns it was wrong.** When a move shows that rooms were laid out the wrong way
  round (going back south reaches a room automap had drawn above you), tidying as you go now lays the map out again
  instead of nudging rooms a step at a time, and the rooms slide to their new places. It works this out in the
  background, so the window stays responsive.
- **Balanced layouts.** A room with ways out on opposite sides now sits halfway between the rooms they lead to (the
  Patio between the south-west and south-east junctions, the Cannon Emplacement between the north ones), so
  symmetric places come out symmetric. Rooms that aren't joined keep further apart than joined ones, so it's clear
  there's no way between them. While automapping, the map is laid out again every few new rooms or joins, and the
  quick tidy after each move only clears up rooms that clash, so it no longer undoes the neat layout.
- **Tidier layouts from Tidy Map and the rethink.** Rooms near each other now line up in rows and columns even when
  they aren't joined. A straight join never runs across a room, and a slanting one keeps rooms out of its way. A
  path that bends (east from one room arriving from the south at the next) is drawn slanting, and no longer pushes
  rooms apart to make itself an exact diagonal at the cost of straight joins elsewhere.
- **Rooms you've placed by hand make way.** Tidying never moves a room you put somewhere yourself back to where it
  thinks the room should go, but it can now slide it aside, with the rooms around it, when a new room needs the
  space. Before, such a room never moved, so new rooms had to go somewhere awkward around it.
- **Tidied rooms slide into place.** When automap tidies the map as you go, or you use Tidy Map, the rooms that move
  slide to their new places, with their joins following, instead of jumping.
- **A bigger game screen, and a cursor after the next command.** Drag the automap panel's left edge to widen it; the
  game screen grows with it (double-click the edge for the usual width). While paused before a command, a cursor
  flashes after it, so it reads as typed but not yet played. The full transcript window shows the same cursor.
- **Join end labels out of the way.** A label at the end of a join ("n", "pull peg") that would sit on another join,
  a room, an object list or another label moves across to the other side of its line, or slides along the line away
  from the room, to the first clear place.
- **Object lists out of the way, and draggable.** A room's object list goes at the map's default spot unless that
  would cross a join, another room or another object list, when it moves to the first clear side. Drag a list on the
  map to put it anywhere (inside the room too, once it's selected); **Reset Object List Position** makes it automatic
  again. The default spot is set in Map Settings by dragging a sample list round a Default Room. Room Properties'
  Position and Custom Position settings are replaced by this. Older maps keep any list placed away from the default.
- **Move to a New Area...** (was Start a New Area Here) works on all the rooms selected, which move together keeping
  their layout, and offers to take along the parts of the map joined to the rest only through them (the house beyond
  the foyer), highlighting on the map every room that will move.
- **Bring 'X' to 'Y'...** on a split join's right-click menu: moves the room at one end beside the other, joined whole
  again, with the parts of the map hanging off it if you like.
- The right-click menus are grouped into submenus: Room, Shape, Swap, Rooms, Automap, Add and Arrange for a room; Line
  and Label for a join. Map Settings and Map Theme are only on the empty map's right-click menu, not a room's or
  a join's, and Application Settings is on no right-click menu (it's on the Edit menu). Don't Automap From Here is now **Automap > Disable Automap on This Room** (or Enable, once
  it's off).
- **Tidy the map as I go** in the automap panel: switch automap's tidying on or off while it runs (it was only in
  the Start Automap settings). The choice is remembered for the next run.
- **What Moved It?**: when a room that moves turns up somewhere new, automap asks which of the commands you typed in
  it moved it (a question and your answer listed as one, "pull peg → second"), with its best guess picked; or
  **Nothing I did** (a bus that moves by itself: the join is labelled "(by itself)" and never followed), or something
  else you type. It asks once for each new way between stops (down, then the first time back up), then follows the
  labelled joins as you play.
- **Go Live**: stepping through move by move to the end of the transcript, then playing on in the game, no longer
  leaves automap silently paused. A bar in the automap panel says the game has gone on, with a Go Live button to map
  each move as you play.
- **Automap: This Is a Different Room** (the room's right-click menu, or Project > Automap): when automap took you
  to be in a room already on the map but it's another with the same name (its exits go elsewhere), it adds the
  room ("Maze (2)") the way you went, moves the way you came in over to it, and carries on from there. It works for
  a way automap took for a loop back into the same room, too. One undo step.

- **This is a different 'X'** in the question automap asks when a known way out leads somewhere new: the room you
  left is another with its name, so automap adds it, moves the way you came in over to it, and joins the new room to
  it.
- **Split Room...** (Edit > Rooms, or the room menu): for a room that turns out to be two places with one name,
  even several moves later. Tick the joins that belong to the other place; they move to a new room ("Maze (2)") at
  the same sides. The newest join (automap's way in) is ticked to start with. When automap has you in that room,
  you also say where you are now (the new room, the original, or somewhere else). A way taken for a loop (up from
  "In the Chimney" to what automap took for the same chimney) arrives in the new room. One undo step.
- **Disambiguate Rooms** shows the room you pick on the map behind it, with the rooms around it, and puts the view
  back afterwards; **<Add a new room>** shows a faint dashed room where automap would put it. The dialog opens on the
  right of the window to leave the map in view.
- **The same place at different times** in the question automap asks when a known way out leads somewhere new (a dry
  riverbed that becomes a river once the dam is opened): both joins stay, and the two rooms go side by side.

### Changed

- **Previous Move**, **Next Move** and **Play to the End** are greyed out when there's nothing to go back to or
  play, and the automap panel shows where you are in the transcript: "Move 12 of 4,567" (moves are the commands in
  the transcript, not the game's own turn count).
- The question automap asks when a known way out leads somewhere new lists its answers on the left and explains the
  one picked on the right, with OK and Cancel. **'X' moves** and **Split** are now one answer: a copy of the room
  at each stop, joined by what moved it, with automap keeping track of which stop you're at. **Cancel** maps nothing for that move, where
  it used to stop automapping.
- While automapping, the map keeps your room near the middle of the view, rather than just inside the edge, so you
  can see its exits and it isn't hidden by the minimap.

### Removed

- The automap option **Assume no two rooms have the same name.** Automap now always tells rooms with the same name
  apart by the map, then by description, asking when it can't tell; with a transcript that isn't verbose it still
  takes a name to mean that room. The setting is ignored if it's in your settings file.

### Fixed

- **Mazes whose rooms share a name keep track of where you are.** In Colossal Cave's maze of twisty little
  passages, all different, every room is called "Maze". Automap used to follow a join the map already had, often
  only the assumed way back, to whichever "Maze" was at its end, whatever the game's description said; in a maze the
  way back often leads somewhere else, so from the first wrong guess it followed its own mistakes and lost track of
  you. With a verbose transcript the description now decides which room you're in, and a way back that was only
  assumed goes as soon as you find that way leads somewhere else.
- **Laying out one area no longer drags another across the map.** Going east on the roof moved the chimney, the
  roof and the living room over into the grounds. Automap now only lays out the area you're in (the rooms joined to
  it, a split join leading into another area), and rooms only line up with others in the same area.
- **No lag between a move in the game and the map.** Automap laid the map out again while you waited, for up to
  a second every few moves; it now works the new layout out in the background and carries on, and the rooms slide
  into place when it's ready (as an undo step of its own).
- **The full transcript window stays at the end when going back a move.** It used to jump to the top.
- **Relaying out the map no longer throws a room far away.** Going down from the Cannon Emplacement to the Cliff
  sent the Front Porch above the Cannon, on a long slanting line across the map. A join that's north at one end and
  south at the other now only counts as pointing its way when it's straight, and a relayout is thrown away if it
  leaves more lines crossing or running across rooms than before.
- **A way back that turns out to be wrong no longer holds rooms in place.** Two-way joins assume the way back
  (east there, so west back). When west from that room actually leads somewhere else, the tidy now stops treating
  the assumed way back as fixed, so the path can bend around the house as it does in the game.
- **Tidying no longer drags rooms towards the far end of a split join.** A split join leads somewhere drawn apart
  on purpose (often another area), so the tidy now leaves its rooms where they are.

## [0.12.0-beta] - 2026-11-10

This beta is about **automap understanding the places games play tricks with**: rooms that share a name, rooms
that move (lifts, vehicles), ways that lead to different rooms at different times, darkness, and joins you draw
yourself. Joins now remember each way along them, so their labels say exactly what you did. A long join can be
**split** into two labelled stubs, and **Start a New Area Here** gives a part of the game (inside the house) room
of its own. While automapping, a **panel** beside the map shows where you are, the transcript and the mapping. This
is still a beta: keep backups and [report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **Automap panel.** While automapping, its controls are in a panel docked beside the map, in three parts:
  **Where you are** (the room automap thinks you're in, with a green, amber or grey dot for mapping, not changing
  the map, or in the dark, and Centre on Current Room); **Transcript** (Previous Move, Next Move, Pause, and the
  game screen); and **Mapping** (Mapping or Tracking only, and why automap isn't mapping when it isn't). **Play to
  the End** is at the bottom, away from the step buttons, and asks first when there are 20 or more moves left.

- **Don't automap from here.** Mark a room (Room Properties, or the room's right-click menu) where automap has no
  chance, such as a maze or a cupboard that turns out to be a lift. While you're in it, automap maps nothing; when you
  come out it carries on from there, jumping to a room it knows or adding the new one joined by a dotted "?" join
  for the way through. The room shows a small amber "no entry" sign in its top-left corner; hover over it for what
  it means. Saved with the map; older versions ignore it.
- **Darkness.** A heading that says it's too dark to see ("Darkness", "It is pitch black") isn't mapped as a room.
  Automap remembers how you got there, and when you light the lamp maps the room you see as reached that way, with
  no "light lamp" join, and marks it Dark.
- **Merge Rooms** (Edit > Rooms, or the room menu, with two or more rooms selected) makes them one room: the one
  selected last is kept, and gets the others' joins, descriptions and objects. Joins between them, and joins and
  stubs left doubled, go. One undo step.
- **Joins you draw are followed.** Type a command that a join from your room is labelled with ("pull first peg"),
  and automap moves you along it once the game replies, unless the reply shows you somewhere else. A question and
  your answer count together ("pull peg", "Which peg?", "first"), words in any order. A heading naming a copy of
  a room ("Cupboard" in "Cupboard (-1)") means that copy when you're in it, or when your way there is known.
- **Split a room in two.** When a way out you've mapped leads somewhere new, the question automap asks now also
  offers **Split 'Cupboard' into separate rooms**: for a room that is really two places alike, such as a lift.
  Automap adds "Cupboard (2)", joined from the cupboard by the last thing you did there ("pull peg, first"), and
  joins the new room to it.
- **Rooms that move** (a lift, a car, a train). The same question offers **'Closet' moves (a lift, a vehicle)**:
  the room is marked as moving, and a copy of it with its name stands for it at the new stop, joined from it by what
  you did there ("pull peg"). Automap then works out which stop you're at from the way you go out, asking nothing
  more as you ride up and down, and adds a stop for a new place. A moving room and its stops show a blue sign with
  up and down arrows; Ctrl-click a stop to go to the room. Set it yourself with **Moves** in Room Properties or
  **Room Moves** on the room menu. Saved as an optional `moves` attribute; older versions ignore it.
- **Start a New Area Here** (the room menu, or Edit > Rooms) moves a room, such as the foyer on going into a house,
  to clear space beside the map, so the area beyond it can be mapped on its own, and splits its joins to the rooms
  it leaves behind. One undo step.
- **Split Join** (the join menu, or Edit) draws a long join as a short stub out of each room, labelled with the
  room at the other end ("to Building", "xyzzy: to Building", "from Debris Room" at the far end of a one-way join),
  instead of a line across the map. It's still one join, so automap goes along it as usual. Click a label ("to
  Debris Room") to move the map to that room, or Ctrl-click a stub. Saved as an optional `split` attribute; older
  versions draw the whole line.
- **Copies of rooms** (reference rooms, and a moving room's stops) are drawn in the look of the room they stand
  for, and their properties show only their name and that room. New on their menu: **Go to the Room It Stands
  For**, **Move Joins to the Room It Stands For**, and **Make It a Room of Its Own**. Darkness, start and end room
  and the automap settings are greyed out for them. Automap goes through a copy to the room it stands for, and
  never matches a copy by name.
- **One way, two rooms.** A way out (a direction, or a command such as "enter closet") that leads to more than one
  room, as after Keep Both, takes you to the one the game's heading names, then the one whose description starts
  the same way. With no heading, automap waits for the next one instead of guessing.
- **Where you are stays shown.** While automap runs, the room it thinks you're in has a blue dashed ring of its
  own, so clicking about the map (which changes the selection) no longer loses it.
- **Same name, different place?** Going a direction to a room with the same name as the one you left, when the
  game shows a description that starts unlike any of that room's, automap asks whether it's a new room (a second
  "In the Chimney" further up) or the same one. A way already mapped as looping back never asks, and once you say
  it's the same room, its new description is kept, so it won't ask again.
- **Automap: I'm Here** (the room's right-click menu, or Project > Automap > I'm Here, while automapping) tells automap which room you're in, when
  it has lost track or got it wrong. It maps on from there.
- **The map glides** when automap moves on to another room, and for Current Room, easing in and out so you can see
  which way it went. Panning or zooming yourself stops it.
- **Tracking only** (the automap panel, or Project > Automap > Tracking Only): automap follows you through rooms it
  knows but changes nothing, so you can step back and forward through the transcript to check it, and fix the map.
  Switch back to Mapping and it maps on from the next room it sees, joined to nothing.

### Changed

- A command used from one end alongside a direction ("in" and "enter closet" into the closet, with "north" seen
  back) is written on that end's label ("in / enter closet") instead of in the middle, since it works from that end.
  A command stays in the middle while the way back is only assumed.
- **Disambiguate Rooms** lists the rooms with that name and then **<Add a new room>** (showing the description the
  transcript gives), with **OK** and **Cancel**. Cancel maps nothing for it. **Auto-Choose the Rest**, which always
  took the first room, is now **Don't ask again while automapping: guess**: the room whose description starts the
  same way; if none does, a new room when you moved there, or the room you're in when you didn't.
- A join's side gives its direction only when its label names none: drawn on the south side and labelled "down",
  it's down, not south too. On the right of a room with no label, it's still east. **Join Properties** shows that
  direction ("east") in the end's label box, so you can see it and change it; left as it is, the map still leaves
  it off.
- **Joins remember their ways.** Each join keeps a list of the ways along it: every direction or command, from
  which end, and whether you were seen going that way or automap only assumed it. Its labels are drawn from that
  list ("north / up" at one end, "climb ladder" in the middle), so automap no longer has to guess from the label
  text or from the side a join leaves a room. Change a join's labels, or move an end whose side gave its
  direction, and automap goes by what you changed. Saved with the map; older versions keep the labels as before.
- Going a way the map already shows leading somewhere else now asks, wherever the join leaves the room: up from a
  room with a join drawn "n / up" on its north side.
- The start room is shown by a small green "play" sign in its top-left corner, instead of a green glow round the
  room. Hover over it for what it means.
- The automap items in the Project menu are now together in a **Project > Automap** submenu, named as in the
  automap panel: Start Automap..., Stop Automap, Play to the End, Pause, Next Move, Previous Move, Tracking Only, Centre on
  Current Room and I'm Here.

### Fixed

- In the app (not the tests), the new-room preview in Disambiguate Rooms and the single two-way join between a
  moving room's stops did nothing: the app's automap canvas didn't pass them on. They do now.
- Clearing the label of a join between a moving room's stops (or deleting the join) now makes automap ask what moved
  it again next time; before, a cleared label still counted as the old command.
- Disambiguate Rooms: choosing **<Add a new room>** scrolls the map to where it would go too (or to the room you
  came from, when automap can't say), and the map behind the question can be dragged, scrolled and zoomed while you
  decide. It can't be changed, and the menus, toolbar, automap panel and shortcuts are off, until you answer.
- A moving room's way back ("pull second peg") goes on the other end of the join between its stops, which becomes
  two-way, rather than on a second join.
- A dashed join for a command meets each room on the side facing the other, and turns as the rooms move, rather than
  running across both rooms.
- **The same place at different times** keeps the two rooms side by side: joining them no longer moves one away, and
  tidying leaves the pair where it is.
- Opening a map shows the whole map again: the view fitted to it, then jumped back to the map's origin, which can
  be well away from the rooms.
- The faint preview of a new room in Disambiguate Rooms is where automap would actually put it, the way you went.
- A moving room's join to its stop is labelled with what moved it (`pull first peg`), not the last thing typed in
  it (`open closet door`, typed after the closet stopped). What moves it back (`pull second peg`) gets a join the other
  way, so pulling either peg later moves your location to the other stop.
- Coming back north out of the closet no longer assumes the foyer leads south to it when south from the foyer is
  already the front porch, and the join's end doesn't move onto the side another join uses.
- A game's question in brackets (Infocom's "[Which peg do you mean, ...?]") counts as a question, so "pull peg"
  then "second" follows a join labelled "pull second peg".
- Going back a move while automap waited for a live game's next line no longer crashes when you carry on.
- **Room Properties** fits a small screen (Linux, laptops): everything but OK and Cancel scrolls, and the dialog opens
  no taller than the screen, so the buttons stay in reach.
- Going a way you've been seen to go somewhere else, into a room already on the map (out of the closet led to the
  foyer; after pulling the peg it leads to the cellar), now asks, as it does for a new room: keep the old way,
  the new one, both, or split the room you left ("Closet (2)", reached by "pull peg"). Keeping the new way takes
  it off the old join.
- A command's join ("enter closet") leaving a room's corner is no longer labelled with the corner ("se") when the
  map labels diagonal exits: its side only faces the other room.
- Several rooms with one name (Hollywood Hijinx has three "In the Chimney"): the map says which first. A join the
  way you went leads to its room, and going back the way a one-way join came (down, after coming up) leads back to
  the room it came from, until you find otherwise. Otherwise the room whose description starts the same way is
  the one; if none does, automap asks which, or whether it's a new room, offering them all. A name only one room
  has is that room, whatever the game shows on a later visit.
- A game that answers a move into the dark with a sentence ("It is pitch black.") rather than a heading is
  understood as dark: lighting the lamp maps the room as reached by the move, not by "turn on flashlight".
- A join's end moves to the side of a compass direction learnt later, when the side it was on only faced the
  other room (a command's join, or a guess): north from the Front Porch now leaves from its top.
- Dying no longer joins rooms: "yes" to "Do you want to be reincarnated?" isn't taken for a magic word, and a room
  shown after "You have died" or "*** The End ***" isn't joined to the room before.
- A command into a room and a direction back out are one join: "enter closet" from the foyer and "north" back
  from the closet make a single two-way join, labelled "enter closet" at the foyer and north at the closet, not two
  one-way joins. A command's join is no longer labelled with the corner it happens to leave from ("NW").
- Going up into a room that mentions a way down (or any way back the way you came) no longer adds a stub beside
  the join: automap assumes that way leads back, and labels the join's end with it. The join stays one-way until
  you go that way. A way out already drawn on a join gets no stub either, wherever the join leaves the room.
- Previous Move works after Play to the End: automap goes back to before the last move it played and pauses there.
- Going back a move keeps the end of the transcript at the bottom of the game screen, with the lines played since
  gone, instead of showing the top of the screen.
- Two rooms with the same name, one beyond the other ("In the Chimney", and up to another "In the Chimney"): when
  the map has a join that way to a room by that name, automap follows it, rather than taking you to be back in the
  room you left and adding a loop. A join counts by its label ("n / up") wherever it leaves the room.
- The label of a join leaving straight up or down from a room no longer overprints the room's objects listed on
  that side: it goes on the other side of the line, as was intended.
- Tracking only no longer changes the map at all: "see" (add object) and region commands in the transcript, and
  ways that lead nowhere removing their stubs, are left alone too.

## [0.11.0-beta] - 2026-11-08

This beta is about **Automap keeping your map tidy as you play**, and **playing a transcript a move at a time**.
Rooms now move aside to keep joins pointing the way their directions say, never across a room, and crossing as
little as possible. **Tidy Map...** tidies a whole map or the rooms you select, and rooms you place by hand stay
where you put them. The app is now called **Trizbort: Recast**. This is still a beta: keep backups and
[report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **Rooms tidy themselves as you explore.** After each automap move, the rooms nearby shift so that joins point the
  way their directions say (north up the map, east to the right), lined up in rows and columns where they can be.
  Automap makes space for a new room by moving whole parts of the map, keeps groups of neatly joined rooms in shape,
  moves a room up or down when a join would run across it, and avoids joins crossing. It only tidies when the map
  changed.
- **Rooms placed by hand stay put.** A room you drag or nudge is left where you put it by the tidy as you play. This
  is saved with the map (older versions ignore it), and Tidy Map clears it from the rooms it tidies.
- **Tidy Map...** (Edit > Rooms, and the room right-click menu) tidies the whole map, or the selected rooms. Choose
  **step by step**, which keeps the map familiar and takes a few seconds, or the **solver** (Google OR-Tools), which
  lays everything out again and can untangle what step by step can't. It works in the background with a progress bar
  and Cancel, and is one undo step.
- **Play a transcript move by move.** Choose it when you start Automap, then use **Next Move** (F10), **Play to End**
  (F5), **Pause** and **Previous Move** (F9) on the automap bar. Previous Move goes back in the transcript without
  undoing the map, so you can step through a part again; the room you were in then is selected.
- **Game monitor.** A small monochrome screen in the corner of the map shows the game so far. Click it for a larger window you
  can copy from, which floats beside the map without blocking it (the map's keys and Ctrl+Z still work). Hide it from
  the automap bar.
- **Current Room** on the automap bar selects the room automap thinks you're in and centres the map on it.
- **Loops.** An exit that leads straight back into the same room is drawn as a small curl with an arrow, and counts
  as explored.
- **Map Settings > always label diagonal exits** (on by default) and **always label straight exits**.
- Automap labels several directions in short, "n / u / in" (a setting, on by default), and commands that lead to the
  same room share one label ("light lamp / turn on lamp"), with a compass direction first.

### Changed

- **Renamed Trizbort: Recast.** Download and file names stay as they were (`TrizbortRecast-...`,
  `trizbort-recast`, `Trizbort Recast.app`), as file names can't contain a colon.
- **One-way arrows** from a move automap hasn't seen the way back from arrive on the side of the room facing where
  they came from, keep off the room's known exits, and follow the room as you drag it. Going west into a new room
  arrives at its east side, taken to be the way back until you find otherwise.
- A join labelled with several directions ("n / e") moves to the side that faces the other room as you drag, and join
  ends move to wherever their line crosses fewest other joins.
- Up and down joins move round their rooms to keep from crossing other joins. Up rooms are placed above and down
  rooms below, but move aside when something's in the way.
- Double-clicking an empty part of the map always adds a room; the setting for it has gone (#28).
- Automap treats rooms with the same name as the same room when the first sentence of their descriptions matches, so
  text a game adds afterwards ("The door is open.") no longer makes it ask (#29).
- Dialogs scroll when a tiling window manager makes them smaller than they need, with OK and Cancel kept in view.
- The automap bar's Back button is now Previous Move, and the status bar no longer shows the pointer's coordinates.

### Fixed

- Joins and unexplored-exit stubs no longer touch or run into each other.
- Trying an exit that goes nowhere removes its stub as soon as the game replies, not when you next type a command.
- Carrying on from the end of a game that's still running now reads the command you type next, so automap finds the
  room you're in.
- Automap keeps headings such as `At "Y2"` and lowercase qualifiers such as `Garden, north` (#29).
- Inform 7 export declares a door once, however many directions lead through it (#30).
- F5, F9 and F10 work wherever the focus is, and Undo works while the transcript window is open.
- The automap bar's buttons no longer miss clicks when the status text changes.

## [0.10.0-beta] - 2026-11-02

This beta focuses on **more reliable Automap and recovery of unsaved work**. Automap now follows magic-word
journeys, remembers multiple directions between rooms, and records each move as its own undo step. Recovery copies
and clearer error reports help protect your maps and diagnose problems. This is still a beta: keep backups and
[report problems](https://github.com/leeoades/trizbort/issues).

### Added

- **Automap joins teleports.** When a command that isn't a direction takes you somewhere (a magic word such as
  `xyzzy`, or `enter boat`), automap joins the two rooms with a dotted one-way line labelled with what you typed. Using
  the same command back makes the join two-way. Undo, restore, restart and `look` don't create joins.
- **Recovery copies.** Recast keeps a recovery copy of the open map and offers to restore it after a crash or power
  cut. It is on by default; turn it off in Application Settings.
- **Error logs.** When something goes wrong, Recast writes a log you can send in, and shows a plain message saying
  where it is, instead of a technical error.
- Automap opens `.scr` transcripts (the Frotz default) as well as `.txt` and `.log`.
- **Several ways to the same room.** When more than one direction leads from one room to another (down to the beach,
  and north too), automap lists them all on one join ("north / down") instead of moving it. Compass directions decide
  where the join and the room go: a room first placed below by `down` moves above when `north` also leads there.

### Fixed

- Automap now maps the first room of a game correctly, including when the first command is `look`.
- Automap keeps room names with a comma or dash (`Garden, East`, `Hall - Upstairs`) as separate rooms.
- Each automap move is one undo step, and Undo while automap is running no longer crashes (GitHub #24).
- Automap no longer crashes with "Sequence contains no matching element" when it re-routes an exit.
- With "assume two-way connections" off, automap no longer asks about a room in the way, or moves exits it already
  knows.
- Automap carries on correctly when a transcript holds more than one play session.
- Automap no longer loses a move typed while you play live.
- Room names such as `Y2` are no longer mistaken for shouted text.
- Automap puts a new room in a clear spot nearby when its usual place is taken, instead of on top of an existing
  join.
- Automap no longer thinks the game started again when you type `version` (or `about`, `credits`...), which
  printed the opening banner and could lose the next room.
- Walking out of a room you teleported into no longer clashes with the teleport's join and drops the new room.
- Undoing an automap move also brings back the unexplored-exit stub it used.
- The error message only says your unsaved changes were kept when a copy was actually written; otherwise it asks you
  to save. A recovered map's copy is kept until the map is saved, even with recovery copies turned off.
- Show Grid is saved with the map, so turning it on or off now marks the map as changed and can be undone.
- Code export includes every direction of a join labelled with several ("north / down"), and doesn't turn
  teleport joins into compass exits.
- Inform 6 export writes each door only once, even when its join lists several directions.
- An automap move that arrives while you are dragging waits for the drag to finish, so cancelling the drag no
  longer loses it.
- Saving to a file name without a folder no longer reports a failure after saving, and Undo and Redo are no
  longer left greyed out after an automap step that changed nothing.
- After recovering unsaved changes, Recast watches the original file for changes made elsewhere; turning
  recovery copies on now copies a map that already has unsaved changes.
- All compiler warnings are fixed, including a broken binding in Map Settings.

### Changed

- The grid is drawn as lines again, and **View > Show Grid** and **Map Settings > Grid > Visible** now control
  the same setting.
- The New Map toolbar button uses a page icon rather than a plus sign.

## [0.9.0-beta.1] - 2026-10-31

This is the **first beta of Trizbort: Recast**, for testing. It has everything the Windows app has, and more, but it has
not been used much yet. Keep backups of your maps. The Windows-only Trizbort 2.x is still available from the
[releases page](https://github.com/leeoades/trizbort/releases) (tags `legacy-v*` and the older `v2.*`).

### Runs on Windows, Linux and macOS
- Rebuilt on .NET 10 and [Avalonia](https://avaloniaui.net/), so the same app runs on Windows, Linux and macOS.
  Downloads are self-contained, so no separate .NET install is needed: Windows x64 (`TrizbortRecast.exe`), Linux x64
  (`trizbort-recast`), and macOS for Apple Silicon and for Intel (`Trizbort Recast.app`).
- The macOS app opens `.trizbort` files from Finder. It is new and hasn't been tested on a Mac yet.
- A new app icon, based on the original's rooms and connections.
- Linux: a desktop entry and MIME type are included so `.trizbort` files open in Recast from your file manager. A
  Windows registry file for the file association is in the repository (`packaging/`).
- Settings are kept in your per-user folder: `%APPDATA%\Trizbort` on Windows, `~/.config/trizbort` on Linux and
  `~/Library/Application Support/Trizbort` on macOS. A damaged
  settings file no longer stops the app from starting; it is set aside and the defaults are used.

### New in Recast
- **Undo and redo** for every change: moving, resizing, adding and deleting, dialog edits, automap and more. Use
  Ctrl+Z and Ctrl+Y (or Ctrl+Shift+Z), up to 200 steps. The Edit menu names the step, and each dialog's OK is one step.
  The window title shows `*` for unsaved changes and clears it when you undo back to the saved map.
- **Esc cancels** a room drag, resize or connection drag on the first press and puts everything back.
- **Trackpads and touchscreens** (#21): two-finger scrolling pans in any direction; Ctrl + two-finger scroll zooms
  smoothly; on a touchscreen, one finger selects and drags, and two fingers pan and pinch-zoom. A new
  **App Settings > Scroll wheel / trackpad scroll** option chooses *Automatic*, *Always pan* or *Always zoom*.
- **More ways to pan:** right-drag or hold Space and drag, as well as middle-drag.
- **Duplicate** the selection with Ctrl+D.
- **Zoom shortcuts** Ctrl+=, Ctrl+- and Ctrl+0 (100%), as well as + and -.
- **Backspace** deletes, as well as Delete.
- **PDF export** draws the whole map as one vector page, so it stays sharp at any zoom and its text can be selected and
  searched. Rooms with descriptions still get a note you can open.
- **Image export** keeps the map's proportions when a very large map has to be scaled down, and the scale option says
  plainly that "current zoom" scales the whole map.
- **Code exports** keep accented and other non-English characters that the Windows app mangled.
- **Every save asks before overwriting** an existing file, including image, PDF, theme, statistics and log saves.
- **Room Properties:** an *Object syntax* button shows how to write object lists without moving the text box.
- **Dialogs** have been rebuilt to a consistent layout: Alt+letter access keys, Enter for OK, Esc for Cancel, a
  sensible Tab order, a font picker with a live sample, and a colour picker with a clear "no colour" choice.
- **Code export** remembers the last folder and file name for each language.

### Carried over from this fork's Trizbort 2.x releases
These were added to the Windows app after the fork (versions 2.0 to 2.3) and are all in Recast too.
- **Map labels:** free-standing notes with a choice of shapes, outlines, backgrounds and colours, which can be
  connected to rooms. Press L or use **Edit > Add Label**.
- **Curved connections:** drag a selected connection's midpoint handle to bend it, with up to three waypoints.
- **Themes:** built-in Classic, Parchment, Dark, High contrast and Sketch themes, plus import and export of
  `.trizbort-theme` files, and **Infer default room style from rooms**.
- **Hand-drawn style** as a map setting, with a per-room override, for every room shape.
- **Containers in object lists:** start a line with `-` to put an object inside the one above it (`- Pouch`, `-- Gem`).
  The map indents contained objects, and exporters treat them as contents.
- **Apply style to new rooms** and **Double click to add room** preferences.
- Room Properties remembers the last tab you used.
- Room tooltips appear after a normal hover delay and stay out of the way while you work.
- The automatic update checker has been removed; download new versions from GitHub Releases.

### Changed from Trizbort 2.x
- **Object lists:** Tab now moves to the next field instead of indenting. Type `-` at the start of a line to put an
  object inside the one above it; Enter still continues the current level.
- **Ctrl+arrow** (add or connect a room in that direction) makes plain connections: it no longer applies the Up, Down,
  In or Out label last chosen for new connections. That choice also resets when you start or open a map.
- **Shortcuts** that clashed or broke common conventions have changed:

  | Command | Trizbort 2.x | Recast |
  |---|---|---|
  | Save As | Ctrl+Alt+S | Ctrl+Shift+S |
  | Smart Save | Ctrl+Shift+S | Ctrl+Alt+S |
  | Export ZIL to file | Ctrl+Shift+Z | Ctrl+Shift+I (Ctrl+Shift+Z is Redo) |
  | Delete all connections of a room | Ctrl+D | Alt+Delete (Ctrl+D is Duplicate) |
  | Map Settings | Ctrl+, | Ctrl+Shift+, |
  | Application Settings | Alt+Shift+S | Ctrl+, |
  | Exit | Alt+F4 | Alt+F4 on Windows, Ctrl+Q on Linux |
  | Pan | Shift+right-drag or middle-drag | Right-drag, middle-drag or Space+drag |

- Debug tools (FPS counter, coordinates and rendering toggles) are only available when you start the app with
  `--debug`.

### Known limitations
- Pinch on a Linux touchpad does nothing, because the UI toolkit doesn't pass touchpad pinches through on Linux yet.
  Use Ctrl + two-finger scroll to zoom. Pinch works on touchscreens.
- The macOS app isn't signed with an Apple Developer ID or notarised, so the first time you open it macOS refuses: go
  to **System Settings > Privacy & Security** and choose **Open Anyway**.
- Downloads are unsigned, so Windows may show a SmartScreen warning.
- Recast keeps its own settings, so preferences from Trizbort 2.x may need setting again.
- Older versions of Trizbort open Recast maps but ignore labels and draw curved connections straight, as with 2.x.

### Beta testing
- Open, edit, save and reopen copies of your existing maps, and check they look and export as before.
- Try undo and redo after every kind of edit, and Esc during drags.
- Try a trackpad, a mouse and a touchscreen if you have them.
- Run Automap on a transcript, and stop and restart it.
- Export images, PDFs and code, and compile the code in your IF system.
- Report problems at https://github.com/leeoades/trizbort/issues with the version (Help > About), your operating
  system, what you did and, if you can, a small map or transcript that shows it.

### Under the hood
- The map model, editing, automap, exporters and file handling are a separate, UI-free library (`Trizbort.Core`), so
  the app's behaviour can be tested without a screen. About 1,700 automated tests run on Windows, Linux and macOS
  for every change, with code coverage recorded.
- Rendering and exports are checked side by side against the Windows app on 123 test maps.
