# Settings

[Back to the guide](index.md)

There are two kinds of settings:

- **App settings** (Edit > Application Settings..., **Ctrl+,**) are yours: they apply to every map you open.
- **Map settings** (Edit > Map Settings..., **Ctrl+Shift+,**) are saved in the map, so anyone who opens it sees it the
  same way. A new map starts with the defaults; **Edit > Restore Default Map Settings** puts them back (one undo
  step). That also takes away the map's regions and clears its Map Details.

## App settings

![Application Settings, General tab.](images/app-settings-general.png)

**General:**

- **Language**: the language Recast is in. English (UK) is built in; choose another, such as English (US), and Recast
  downloads it (see [Languages](#languages)).
- **Save images at 100%**: export pictures at full size, whatever the zoom.
- **Open .trizbort files with Recast** (on by default, Windows and Linux): double-clicking a map opens it in Recast.
  On a Mac, Finder does this once Recast is in Applications.
- **Open last project on start**, and **Keep a recovery copy of unsaved changes** (on by default) in case Recast
  closes before you save. Next time it starts, even to open another map, Recast says it didn't close properly and
  offers to **Recover** the unsaved changes, **Delete** them, or **Ask Me Next Time**.
- **Invert Mouse Wheel Zoom**, and **Scroll wheel / trackpad scroll**: **Automatic** zooms with a mouse wheel and pans
  with a trackpad, or choose **Always zoom** or **Always pan**. **Ctrl** with the wheel always zooms.
- **Show Full Path in Title Bar.**
- **Port Adjust Detail**: how many ports **Adjust Ports** (**;**) chooses from: the four sides, the corners too, or all
  sixteen.
- **Smart Save**: whether **Smart Save** (**Ctrl+Alt+S**) also saves a PDF and an image, and which image type. **Save
  TADS to ADV3Lite** writes TADS exports for the adv3Lite library.
- **App defaults**: the font for new maps, and margins round exported pictures (unless a map sets its own).

**Tooltips:** whether hovering over the map shows tooltips, and whether they include objects and descriptions (and how
many letters of a description).

![Application Settings, Map tab: the token chooser.](images/app-settings-map.png)

**Map:**

- **Apply style to new rooms** makes each new room copy the look of the last room you selected.
- **Where you are**: the token that marks where you are while automapping: a wooden disc, a brass coin, a pawn, a
  "you are here" sign, painted or pewter figures, or **your own** (a PNG with a transparent background, or an SVG).
  Untick **Token on the room** to hide it. **Glow around the room** sets the colour of the glow.

### Languages

Recast is written in English (UK), and that's all it comes with. Choose another language under **General > Language**
and Recast downloads it, a small file for this version of Recast, and uses it from the next time it starts. If you're
offline, it says so: choose **Try Again** when you're back. Each new version of Recast fetches the language again, in
the background, so its words match.

So far there's English (UK) and English (US). Nearly all of Recast's text is translated; Map Settings, Map Theme and
Room Properties stay in English (UK) for now. Want Recast in your language? [Translating Recast](https://github.com/leeoades/trizbort/blob/master/lang/README.md)
says how.

### Updates

When a new version of Recast is out, a bar appears under the toolbar a few seconds after Recast starts. **Help >
Check for Updates...** looks straight away. **Updates**, on the **General** tab, chooses what happens:

- **Check for updates, but let me choose whether to download and install them**: the bar says a new version is
  out, with **Download** and **What's New** (the release notes).
- **Download updates, but let me choose when to install them** (the default): it downloads in the background, then
  offers **Restart to Update**. That closes Recast as usual (asking to save your map first), installs the new version
  and opens it again. Nothing is installed until you choose it: close Recast or choose **Later**, and the bar offers
  it again next time.
- **Install updates automatically**: it downloads in the background and installs the new version when you close
  Recast. **Restart Now** on the bar does it straight away.

**Get test versions (betas)** gets new versions before they're released, with the newest features and sometimes
problems. Without it you get full releases only. Until you choose, a beta gets betas and a full release gets full
releases, so a beta moves on to the full release when it's out. Turn it off while on a beta and Recast offers to go
back to the last full release (**Restart to Go Back** on the bar), or you can stay on the beta until the next full
release.

Only installed copies update themselves (see [Getting started](getting-started.md#download-and-install)). In a plain
copy from a zip, the Updates settings say it can't update itself and which download to install on your computer, as
does **Check for Updates**. Install Recast from there and your settings come with you.

## Map settings

### Map Details

The map's **title**, **author**, **description** and **history**. They're saved in the map, and game source exports
use them: the title and author for the game's name and byline, the description as its headline, and the history as
the text of an `ABOUT` command in the game.

### Lines & Grid

![Map Settings, Lines & Grid: the join labels, with a preview.](images/map-settings-lines.png)

- **Preferred Distance Between Rooms**: how far apart automap and **Ctrl+arrow** put new rooms.
- **Join labels:** whether to write the direction at the end of a join leaving from a side (N, E, S, W) or a corner
  (NE, SE, SW, NW) when it has no label of its own, and whether to show up and down. **Direction words** draws
  directions "n" or "north" (or as written), whichever way each label was typed. Only the drawing changes. The
  preview shows the result.
- **Grid:** shown or not, its size, whether rooms and joins **snap to** it, and a faint cross at the middle of the
  map (**Show Origin**).

### Rooms & Editing

![Map Settings, Rooms & Editing.](images/map-settings-rooms.png)

- **Default Room Text**, the name a new room starts with.
- **Rooms grow to fit objects inside them:** a room whose object list is inside it is drawn tall enough for it. Its
  size stays as you set it.
- **Long object lists inside rooms go in columns:** up to three, as the room's width allows.
- **Advanced:** the size of handles and ports, and how near you must click to pick something
  (**Snap to Element Distance**). Make it bigger if things are hard to pick up.
- **Margins:** **Wrap Text at Dashes**, and margins round this map's exported pictures.

The map's colours, fonts, line widths, arrows, room shape, where object lists go and the hand-drawn style are part of
its [theme](#themes).

### Regions

**Add Region**, **Delete Region** (its rooms go to No Region), and each region's name, fill and text colour. **No
Region** can't be renamed, but you can change its colours. Region names can't differ only in capitals. A dark fill
needs a light text colour: Recast leaves that to you.

### Styles

![Map Settings, Styles: Subtitle is based on Title.](images/map-settings-styles.png)

The map's label styles. Every map has **Default**. **New Style** makes one **based on** the
style that's selected: it looks the same until you change something. What it doesn't set comes from the style it's
based on, and the tab says where ("from Title"). **Reset** takes a value from there again. Delete a style and its
labels take the style it was based on.

Styles are saved in the map. Older versions draw each label as it looks now.

### Room properties

A map's room properties belong to the map: spores only make sense in a game with spores. The page shows a sample room
for each: Dark, Underwater, Light source, Dangerous and any you add with **+ New property**. Click one to change how
it's marked: a **corner**, a **band** along an edge (waves, solid or dotted), a **pattern** over the room (dots,
hatching, a grid or stars) or a **badge** with a letter or symbol. Click a corner of the little room to choose where a
badge or corner goes.

![Map Settings, Room properties: Underwater chosen, a band of waves along the bottom.](images/map-settings-properties.png)

Marks are drawn over the room and never change its fill or border, so regions and colours still show. Leave the colour
unset to use the theme's border colour, so the mark suits whichever theme the map has. **Map Theme** sizes Dark's
corner and can make every mark bolder or fainter, with the rest of the look. Rename a property and its rooms follow;
delete one and its rooms lose it (on **OK**). Dark can't be renamed or deleted. Tick properties for a room in its
**Room Properties**, for one room or several. A theme never changes a map's properties or their marks.

## Themes

A theme is the whole look of a map: its colours, fonts, lines, room shape and the marks on rooms' properties. Choose
**Edit > Map Theme...**. On the left are **My themes**, then the **Built-in** themes (Classic, Parchment, Dark, High
contrast and Sketch), with the one your map uses chosen and in view. If you've changed the map's look since, it's listed first as
**Custom**, and stays there while the dialog is open so you can go back to it. On the right is the chosen theme on a
sample map; **Apply Theme** puts it on your map, as one undo step.

![Map Theme: one of your themes, with the room name chosen and its toolbar beside it.](images/map-themes.png)

- **A theme** sets the map's look. It never changes your rooms, joins, names or layout. Regions are matched by name.
  Rooms with the map's usual shape take the theme's.
- **If some rooms, lines or labels have their own colours or shapes**, Apply asks whether to change them to the
  theme's too or keep them. Once changed, it doesn't ask again. Labels keep their label style, so a label on a
  coloured style isn't asked about.
- **Duplicate** copies the chosen theme into My themes, ready to change and rename. It's how you change a built-in
  theme. **Delete** takes one of your themes out of the list.
- **Import Theme...** adds a `.trizbort-theme` file to My themes, for every map. **Export Theme...** saves the chosen
  theme to a file to share. A theme needs its fonts installed.
- **When a map opens**, styling most of its rooms share (at least three quarters, in the same region) becomes the map's
  default, and the rooms stop carrying their own copy. The map looks the same, but now a theme reaches those rooms too.

### Changing a theme

Your themes and **Custom** can be changed on the sample map. Click a room's name, its subtitle, the
object list, a join, its label, a room, the dark room's corner (or the key under the rooms, which says what the
Cellar's marks mean), **Hover over** (the room under the mouse), **Selected Room**, **End Room**, or the map itself, and a small toolbar appears beside it, off the rooms. A room's name and border are every
room's, so clicking the Cellar's chooses them too, and both rooms show what you're changing:

- **Text:** the font, **−** and **+** for its size, bold, italic and colour. Room names take their colour from the
  map's default region.
- **Object list:** drag it round the room. While you hold it, a grey dot marks every place it can go: above
  and below the room, lined up with its left edge, middle or right edge; either side, lined up with its top, middle or
  bottom; and inside it along the bottom. The sample's objects go in columns, and its room grows to fit them, as your
  map's settings say. It snaps to the one nearest where you hold it, and sits there as it will on
  your map. **−** and **+** set its gap from the room.
- **Join:** thickness, arrow size, how far it goes straight out of a room before turning, and its colour. A join's
  label has its gap from the join.
- **Room:** the shape, **Hand-drawn** (rooms and joins), its fill and its border colour.
- **End room, Selected, Under the mouse:** the glow around the end room, and the colours for what you've selected
  and what's under the mouse (they don't show in exports).
- **Room property marks** (click the Cellar's dark corner): the size of the dark corner, and **All marks**, **−** and
  **+** to make every room property's mark fainter (smaller and lighter) or bolder (bigger and heavier) than designed.
- **The map:** the canvas and grid colours, and **Hand-drawn** for a sketched look.

**Undo** and **Redo** (Ctrl+Z, Ctrl+Y) step through the changes to the chosen theme. Changes to your themes are saved
when you apply; **Cancel** throws them all away (it asks first).

Next: [Exporting](exporting.md)
