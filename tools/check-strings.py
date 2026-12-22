"""Lists library strings the fork's Korean table (RebornMaterial/M3Fork.Strings.cs) doesn't cover yet.

Run it after merging upstream:  python tools/check-strings.py
For each string it reports, either add a translation to the table, wrap it where it is built (text with a value
goes in as a format string: string.Format(M3Localization.T("Open {0}"), name)), or, if it is never shown, add it to
tools/check-strings-ignore.txt. With --github it prints GitHub Actions warnings instead; with --strict it exits 1
when something is reported.
"""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "RebornMaterial"
TABLE = SOURCE / "M3Fork.Strings.cs"
IGNORE = Path(__file__).resolve().parent / "check-strings-ignore.txt"

# Not library UI: the fork's own files, the demo gallery, and upstream's links to its own Discord and Ko-fi.
SKIP_FILES = re.compile(r"^(M3Fork.*|M3Gallery.*|M3Support)\.cs$")
# Lines whose strings are never shown: logging, exceptions, reflection, parsing.
SKIP_LINE = re.compile(
    r"Log\??\.|throw |Exception\(|nameof\(|GetType\(|GetProperty\(|GetField\(|GetMethod\(|DllImport|\[RebornMaterial\]"
    r"|\.ToString\(|StartsWith\(|EndsWith\(|\.Contains\(|\.Replace\(|\.Split\(|\.Trim|CultureInfo|^\s*//|^\s*///"
)
LITERAL = re.compile(r'(\$?)"((?:[^"\\]|\\.)*)"')


def unescape(text):
    return text.replace('\\"', '"').replace("\\\\", "\\")


def table_keys():
    source = TABLE.read_text(encoding="utf-8")
    return {unescape(m.group(1)) for m in re.finditer(r'\["((?:[^"\\]|\\.)*)"\]\s*=', source)}


def ignored():
    if not IGNORE.exists():
        return set()
    lines = IGNORE.read_text(encoding="utf-8").splitlines()
    return {line for line in lines if line and not line.startswith("#")}


def candidates():
    for path in sorted(SOURCE.rglob("*.cs")):
        if "obj" in path.parts or "bin" in path.parts or SKIP_FILES.match(path.name):
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if SKIP_LINE.search(line):
                continue
            for match in LITERAL.finditer(line):
                interpolated, text = match.group(1) == "$", unescape(match.group(2))
                text = text.split("##", 1)[0]
                # In interpolated text only the words around the values count: "{count} selected" is UI text,
                # "{a}: {b}" and "{id}_reset" are not.
                words = re.sub(r"\{[^{}]*\}", "", text) if interpolated else text
                if not re.search(r"[A-Za-z]{2}", words) or re.fullmatch(r"[a-z0-9_.]*_[a-z0-9_.]*", words):
                    continue
                yield path.relative_to(ROOT).as_posix(), number, text, interpolated


def main():
    github = "--github" in sys.argv
    keys, skip = table_keys(), ignored()
    missing = []
    for file, line, text, interpolated in candidates():
        if text in keys or text in skip:
            continue
        missing.append((file, line, text, interpolated))

    for file, line, text, interpolated in missing:
        note = "interpolated: make it a format string through M3Localization.T" if interpolated else "no Korean translation"
        if github:
            print(f"::warning file={file},line={line}::{note}: {text}")
        else:
            print(f"{file}:{line}: {note}: {text}")

    print(f"{len(missing)} string(s) to check." if missing else "Every library string has a translation.")
    if missing and "--strict" in sys.argv:
        sys.exit(1)


if __name__ == "__main__":
    main()
