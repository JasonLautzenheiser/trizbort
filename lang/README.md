# Translating Recast

Recast's text is kept here, one file per language. English (UK) is built into the app. Every other language is a
download: when someone chooses it in **Application Settings > General > Language**, Recast fetches that language's file
from the release they're running, and uses it from the next start. So adding a language doesn't make Recast bigger.

| File | What it is |
| --- | --- |
| `en-GB.json` | The English (UK) text, built in. This is what you translate from. |
| `en-US.json`, ... | A language pack: the same keys, with the text in that language. |
| `context.csv` | What each piece of text is and where it's shown, for translators. Open it in a spreadsheet. |
| `languages.json` | The languages App Settings lists. |

## A language pack

```json
{
  "language": "fr",
  "name": "Français",
  "englishName": "French",
  "strings": {
    "command.file.save": "_Enregistrer",
    "appSettings.general": "Général"
  }
}
```

- `language` is the language's code: `fr`, or `pt-BR` for a country's own version.
- `name` is the language's name in itself; `englishName`, in English.
- `strings` has the text, by key. Leave a key out and Recast shows the English for it, so a pack can be translated a
  bit at a time.

The packs don't say what the text means: that's in `context.csv`, so the packs stay small. Its columns are the key, the
English, **where** it's shown (a menu, a dialog's tab and group) and **notes**.

## Things to keep

- **`_`** marks the access key: the letter after it is underlined, and **Alt** + that letter chooses the item. Keep one,
  before a letter of your text, and try not to give two items on the same menu the same letter. (macOS doesn't show
  them.)
- **`{0}`, `{1}`** are filled in by Recast (a language's name, a number, an error). Keep each one; you can move them.
- **`...`** after a menu item means it opens a window to ask more. Keep it.
- Names stay as they are: **Recast**, **Trizbort**, **Inform**, **TADS**, **PNG** and so on.
- Keep it short: menus and buttons have little room.

## Adding a language

1. Copy `en-GB.json` to your language's code, such as `fr.json`, and set `language`, `name` and `englishName`.
2. Translate the `strings`, with `context.csv` beside you. Delete any you haven't translated yet.
3. Add the language to `languages.json`.
4. Open a pull request. The tests check that the keys exist, that each `{0}` is kept and that there's one access key
   at most.

To try it before it's released, put the file in a `Languages` folder in Recast's settings folder:
`%APPDATA%\Trizbort\Languages\fr.json` on Windows, `~/Library/Application Support/Trizbort/Languages` on a Mac,
`~/.config/trizbort/Languages` on Linux. It's then in the list in App Settings: choose it and restart Recast. Recast uses
your file as it is, and doesn't replace it with a download.

## For developers

New text in the app goes through the packs:

- In XAML: `Content="{l:T appSettings.ok}"`, with `xmlns:l="using:Trizbort.Avalonia.Localisation"`.
  `scripts/localise-xaml.py <file.axaml> <prefix> "<Screen name>"` moves a file's text over: it changes the XAML and
  adds the text to `en-GB.json` and `context.csv` (check the keys and notes after).
- In the app's code: `Strings.Get("key", "English text")`. A test checks the English matches `en-GB.json`.
- Core (`Trizbort.Core`) has no text a user sees: it says what to show by key. A command's title is
  `command.<id>`, a right-click title `command.<id>.context`, a right-click submenu `contextMenu.<id>` and a menu
  `menu.<path>` (its `MenuPath`, as `edit/rooms`). Add the English for a new one to `en-GB.json` by hand; the tests
  say what's missing. Anything else Core shows is a `UiText`: a key and the values for its `{0}` blanks. A test fails
  on new English in Core (`CoreHasNoTextTests`); only developers' messages, the game's words and map data may stay,
  listed in `src/Trizbort.Core.Tests/core-text-allowed.txt`.
- In the app's code, text with blanks: `Strings.Text("key", "English {0}", value)`.

After changing text, run the tests with `TRIZBORT_WRITE_LANG=1` set: they add the English the app's code gives to
`en-GB.json`, a row to `context.csv` for each new key (fill in where it's shown and notes) and the American spelling to
`en-US.json` (check it). Text nothing uses any more is reported, for you to take out by hand. Without it, the tests fail
until the files are up to date. A release uploads each pack as `lang-<code>.json`.
