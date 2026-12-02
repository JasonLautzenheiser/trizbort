# More help and resources

[Back to the guide](index.md)

## Something wrong, or an idea?

Report problems and ask for features on [GitHub Issues](https://github.com/leeoades/trizbort/issues). Have a quick
look to see whether it's there already, but don't worry about searching hard. A map, or a transcript for automap
problems, helps a lot.

## Maps of games

- The [IF Archive's maps](https://ifarchive.org/indexes/if-archive/solutions/maps) hold maps of many games, plenty of
  them `.trizbort` files. Copy the link to one and open it straight from the web with **File > Open Map from Web...**
  (**Ctrl+Shift+O**). Maps often give away puzzles, so look only if you want to know.
- [CASA, the Classic Adventures Solution Archive](https://solutionarchive.com/), has maps and solutions for thousands
  of games, many of them from the 1980s.
- [David Welbourn's walkthroughs](https://plover.net/~davidw/sol/index.html) come with clear box-and-line maps.
- If you've mapped a game, you can send your map to the IF Archive for others to use.
- [IFWiki](https://ifwiki.org/Map) has more about game maps.

## Other mapping tools

The [IF Archive's mapping tools](https://ifarchive.org/indexes/if-archive/mapping-tools) has other ways of mapping
games, in case Recast isn't quite what you need.

## Several maps in one PDF

Recast's PDF export is one page per map. To put several together (a game's upstairs and downstairs, or maps at the
back of a walkthrough), a PDF tool such as **pdftk** joins them:

```text
pdftk upstairs.pdf downstairs.pdf cat output both.pdf
```

## Where your settings are kept

Your [app settings](settings.md#app-settings) are in a file called `appsettings.json`:

- **Windows:** `%APPDATA%\Trizbort`
- **macOS:** `~/Library/Application Support/Trizbort`
- **Linux:** `~/.config/trizbort`

Close Recast and delete the file to go back to the defaults. Map settings are saved in each map, not here.

If the settings file is damaged, Recast renames it `appsettings.json.bad`, starts with the defaults, and carries on.

## When something goes wrong

If Recast hits an error, it saves a recovery copy of your unsaved changes straight away, writes a crash log in the
`crash-logs` folder beside the settings file, and tells you where the log is. Please attach the log, and the map or
transcript if you can, when you [report the problem](#something-wrong-or-an-idea). Next time Recast starts it offers to
recover your changes (see [Settings](settings.md#app-settings)).

Start Recast with `--debug` for a few extra drawing tools (a frame rate counter, mouse coordinates, and switches to
leave out parts of the map), useful when reporting a drawing problem.

## Trizbort's story

Trizbort was written by Genstein, up to version 1.5. Jason Lautzenheiser carried it on from 2014, adding regions,
colours and more, with help from Andrew Schultz (who wrote much of the original guide this one grew from), Tymian and
Matt Watkins. Lee Oades brought it up to date as Trizbort 2, with labels, curved joins and themes, and then rebuilt it as
Trizbort: Recast, which runs on Windows, Linux and macOS.

Recast opens and saves the same `.trizbort` maps as the original Trizbort and Trizbort 2. If you still use Trizbort 2
on Windows, its own guide is here: [Using Trizbort](../legacy/Docs/index.md).

Want to help? Recast is open source: [the code is on GitHub](https://github.com/leeoades/trizbort).
If you'd like to work on the code, see the [notes for developers](../notes-for-developers.md) and the
[technical reference](../agent-docs/README.md).

[Back to the guide](index.md)
