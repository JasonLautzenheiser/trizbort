#!/usr/bin/env python3
"""Moves the English text out of an .axaml file into the language packs.

    python3 scripts/localise-xaml.py src/Trizbort.Avalonia/Views/Dialogs/AppSettingsDialog.axaml appSettings

Each literal Text, Content, Header, ToolTip.Tip, Title, Watermark and AutomationProperties.Name becomes
{l:T <prefix>.<word>}; the text goes in lang/en-GB.json and a row for translators in lang/context.csv (where it
is, and notes). Run it once per file, then check the keys read well and fill in the notes. Text with bindings or
StringFormat stays as it is. "OK" and "Cancel" are shared (common.ok, common.cancel).
"""
import csv
import html
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PACK = ROOT / "lang" / "en-GB.json"
CONTEXT = ROOT / "lang" / "context.csv"
ATTRIBUTES = r"(?<![\w.])(Text|Content|Header|ToolTip\.Tip|Title|Watermark|AutomationProperties\.Name)"
COMMON = {"OK": "common.ok", "Cancel": "common.cancel", "Close": "common.close", "Apply": "common.apply"}
KINDS = {"Text": "text", "Content": "label", "Header": "heading", "ToolTip.Tip": "tooltip", "Title": "window title",
         "Watermark": "placeholder in an empty box", "AutomationProperties.Name": "name read out by screen readers"}


def slug(text):
    words = re.findall(r"[A-Za-z0-9']+", text.replace("_", ""))
    words = [w.replace("'", "") for w in words][:5]
    return "".join(w.lower() if i == 0 else w[:1].upper() + w[1:].lower() for i, w in enumerate(words))


def load_pack():
    if PACK.exists():
        return json.loads(PACK.read_text(encoding="utf-8"))
    return {"language": "en-GB", "name": "English (UK)", "englishName": "English (UK)", "strings": {}}


def load_context():
    if not CONTEXT.exists():
        return {}
    with CONTEXT.open(encoding="utf-8", newline="") as f:
        return {row["key"]: row for row in csv.DictReader(f)}


def save(pack, context):
    pack["strings"] = dict(sorted(pack["strings"].items()))
    PACK.write_text(json.dumps(pack, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    with CONTEXT.open("w", encoding="utf-8", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=["key", "english", "where", "notes"], lineterminator="\n")
        writer.writeheader()
        for key in sorted(context):
            row = context[key]
            row["english"] = pack["strings"].get(key, row.get("english", ""))
            writer.writerow({k: row.get(k, "") for k in ["key", "english", "where", "notes"]})


def where_at(xaml, position, screen):
    """The screen, then the tabs and groups the text is in (from the elements open at that point)."""
    stack = []
    for tag in re.finditer(r"<(/?)([\w.:]+)([^>]*?)(/?)>", xaml[:position]):
        closing, name, attributes, empty = tag.groups()
        if closing:
            while stack and stack.pop()[0] != name:
                pass
        elif not empty:
            header = re.search(r'Header="([^"{]+)"', attributes)
            group = name == "TabItem" or 'Classes="group"' in attributes
            label = None
            if header and group:
                label = header.group(1).replace("_", "") + (" tab" if name == "TabItem" else " group")
            stack.append((name, label))
    return " > ".join([screen] + [label for _, label in stack if label])


def main(path, prefix, screen):
    file = Path(path)
    xaml = file.read_text(encoding="utf-8")
    pack = load_pack()
    strings = pack["strings"]
    context = load_context()
    used = {}

    def replace(match):
        attribute, value = match.group(1), match.group(2)
        text = html.unescape(value)
        if value.startswith("{") or not re.search(r"[A-Za-z]", text):
            return match.group(0)
        key = COMMON.get(text.replace("_", ""))
        if key is None:
            key = used.get(text)
        if key is None:
            base = f"{prefix}.{slug(text)}"
            key, n = base, 2
            while key in strings and strings[key] != text:
                key, n = f"{base}{n}", n + 1
        used[text] = key
        strings[key] = text
        if key not in context:
            element = re.findall(r"<([\w.:]+)[^<]*$", xaml[:match.start()])
            kind = KINDS.get(attribute, attribute)
            notes = []
            if "_" in text:
                notes.append("_ marks the access key (Alt + the letter after it): keep one, before a letter of yours")
            if text.endswith(":"):
                notes.append("beside the box it names")
            where = "Shared: buttons" if key.startswith("common.") else where_at(xaml, match.start(), screen)
            context[key] = {"key": key, "where": where,
                            "notes": "; ".join([f"{element[-1] if element else ''} {kind}".strip()] + notes)}
        return f'{attribute}="{{l:T {key}}}"'

    converted = re.sub(ATTRIBUTES + r'="([^"]*)"', replace, xaml)
    if 'xmlns:l="using:Trizbort.Avalonia.Localisation"' not in converted:
        converted = re.sub(r'(xmlns:x="[^"]+")', r'\1\n        xmlns:l="using:Trizbort.Avalonia.Localisation"',
                           converted, count=1)
    file.write_text(converted, encoding="utf-8")
    save(pack, context)
    print(f"{file.name}: {len(used)} pieces of text")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else Path(sys.argv[1]).stem)
