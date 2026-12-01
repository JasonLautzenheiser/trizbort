# What's new

[Back to the guide](index.md)

The highlights of each release, newest first. Every change is listed in the [changelog](../changelog.md).

## 0.17 (1 December 2026)

- **Change a theme by clicking it**: in **Edit > Map Theme...**, click a room name, join or room in the sample map and
  change its font, size, colours or line thickness right there. **Duplicate** a theme to make your own. Each theme
  shows as a picture, the one your map uses is highlighted, and the themes you import or export stay in a
  **My themes** list for every map. See [Changing a theme](settings.md#changing-a-theme).

    ![Map Theme: one of your themes, with the room name chosen and its toolbar beside it.](images/map-themes.png)

- **Room properties**: rooms can be underwater, a light source, dangerous, or anything you add, each with its own mark
  on the map. Add and change them in Map Settings; tick them in Room Properties.

    ![Map Settings' Room properties: Dark, Underwater, Light source and Dangerous, each with its mark.](images/map-settings-properties.png)

- **Object lists** line up with their room's edges, or go inside it along the bottom, in columns when they're long,
  with the room drawn taller to fit. See [Objects](map.md#objects).

    ![Object lists inside rooms, in columns.](images/objects-inside.png)

- **Languages.** Choose the language Recast is in, in [App settings](settings.md#languages). English (UK) is built
  in; English (US) is the first to download, and more can follow: each is a small download, so Recast doesn't carry
  them all.

    ![The Language setting in Application Settings.](images/language.png)

- **Automap** gives each way that leads straight back into a room its own loop.

    ![A maze room where west, south and up each loop back.](images/loops.png)

- Styling most rooms share becomes the map's default as a map opens, so themes reach rooms that were styled one by one.

## 0.16 (26 November 2026)

0.16.1 (27 November) adds updates for Macs, and 0.16.2 a disk image (`.dmg`) to install them from: open it and
drag Trizbort Recast to Applications. See [Getting started](getting-started.md).

0.16.3 (28 November) brings everything useful from the original Trizbort help into this guide, as it works in Recast:
[ports and handles](map.md#ports-and-handles), [room borders](map.md#borders),
[right-click menus](map.md#right-click-menus), [checking a map](map.md#checking-the-map) and
[every shortcut](keyboard.md). Application Settings' General tab now scrolls on smaller screens.

0.16.4 (28 November) has fixes from testing on a Mac: Control-click opens the right-click menu, Room Properties opens
with the name selected, and the Edit menu is shorter, with the join commands in **Edit > Joins**. The keyboard page
explains the [keys a Mac laptop doesn't have](keyboard.md).

0.16.5 (29 November) makes keys and the mouse work as each platform's own apps do. On a Mac, the menus are in the menu
bar at the top of the screen. Everywhere, **Ctrl+click** (**Cmd+click** on a Mac) adds to the selection or takes away,
**Alt+drag** (**Option+drag**) drags a copy, and automap's **Next Move** and **Previous Move** are **Alt+Right** and
**Alt+Left**. There's also **View > Full Screen** and **File > Close Map**. See [Keyboard shortcuts](keyboard.md).

- **Recast updates itself.** It tells you when a new version is out and, if you like, downloads it in the background
  and installs it when you restart. Choose how in [App settings](settings.md#updates), including whether to get test
  versions (betas). Install it with the new Setup (Windows), AppImage (Linux) or `-Portable.zip` (Mac) to get updates.
- **Double-click a map** to open it in Recast (Windows and Linux; on a Mac, once it's in Applications).
- **Label styles.** Choose a style for each label, such as "Title" or "Note", with its font and size, colours,
  outline, background, shape and where the text sits. A style can be based on another. Change a style and its labels
  change too. See [Labels](labels.md#styles).
- **This guide, online**: **Help > Online Help** (F1) opens it at https://leeoades.github.io/trizbort/.
- **Several rooms' properties at once**: select some rooms and choose **Properties...**. See
  [Drawing the map](map.md).
- **Backgrounds**: coloured shapes behind parts of the map, to set them apart. Select some rooms and press **B**.
  See [Drawing the map](map.md#backgrounds).

![Backgrounds behind The Lighthouse.](images/backgrounds.png)

- **Add New Region...** on a room's **Set Region** menu makes a region for the selected rooms, and the default region
  is called **No Region**.
- **Directions** know a magic word back once you've used it both ways ("xyzzy" there and back).
- **Automap's guesses** read more plainly: an untried way is "unexplored", a way that comes back says it looks like
  a loop, and **Wrong Room: Choose...** shows a new room beside the room you left.
- **Assume joins go both ways** is the new name for "Always assume two-way connections", and each option in the
  automapping dialog has an **ⓘ** to hover over for more about it.
- **A shorter automapping dialog.** The game screen is shown or hidden on the automap panel, and join labels follow
  the map's **Direction words** setting.

![The automapping dialog.](images/automap-dialog.png)

## 0.15 (22 November 2026)

**You are here.** The room automap has you in carries a token, like a playing piece on a board, and glows. Drag the
token to put automap right. Choose your token in App Settings, or load your own.

![The token chooser in App Settings.](images/app-settings-map.png)

**Markdown labels.** Headings, bold, lists, tables, and links to rooms you can click. A toolbar puts the marks in for
you, and the label grows to fit.

![The label editor with a table of treasures and the Add a Link panel.](images/label-editor.png)

**Automap says when it guessed.** When it picks a room for you and it could be another, the panel says what it
guessed and why, with **Wrong Room: Choose...** to fix it.

![Automap guessed where you are.](images/automap-guess.png)

Also: **Unreliable joins** for ways that don't always lead the same place, and **Split Room** now draws both rooms
as the map does.

![Split Room.](images/split-room.png)

## 0.14 (16 November 2026)

**Directions**, like a satnav: right-click a room and choose **Navigate to Here**. The route glows on the map, and
follows you as you play.

![Directions from the Beach to the Lamp Room.](images/directions.png)

Also: **Automap Settings** can be changed while automap runs (the ⚙ on the panel), **Play to the End** shows its
progress, and each tidy is an undo step of its own.

## 0.13 (15 November 2026)

**The map rethinks itself.** When a move shows the map was laid out the wrong way round, automap lays it out again,
and the rooms slide to their new places. Layouts are tidier and better balanced, and rooms you placed yourself stay
put.

**Split Room...** for a room that turns out to be two places with one name, and a bigger game screen in the automap
panel.

## 0.12 (10 November 2026)

**The automap panel** gathers automap's controls beside the map: where you are, the transcript, and mapping or
tracking only.

![The main window with the automap panel.](images/main-window.png)

Also: **rooms that move** (lifts, cars), **Merge Rooms**, **Split Join** to tidy away long joins, darkness, and
**Which room does it mean?** showing the room you pick on the map behind it.

![Which room does it mean?](images/which-room.png)

## 0.11 (8 November 2026)

**Renamed Trizbort: Recast.** Rooms **tidy themselves** as you explore, and **Tidy Map...** tidies the whole map.
Play a transcript **move by move**, and watch the game on a small **game screen**.

## 0.10 (2 November 2026)

**Recovery copies** of your unsaved work after a crash, and plainer error messages. Automap follows magic words
(`xyzzy`) and lists several ways between two rooms on one join.

## 0.9 (31 October 2026)

**The first beta of Recast**: the same app on Windows, Linux and macOS. **Undo and redo** for every change, trackpads
and touchscreens, and sharp, searchable PDF export.

## Before Recast

Trizbort 2 added map labels, curved joins and themes to the original Windows app. See
[the original guide](../legacy/Docs/index.md).

![Map themes.](images/map-themes.png)
