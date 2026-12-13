#!/usr/bin/env python3
# SPDX-License-Identifier: AGPL-3.0-or-later
"""
Activate a Reserve seasonal event (Halloween on Reserve, Christmas on Reserve) in the working tree.

Seasonal content lives on master. The lines that switch it on are commented out and marked
"# Uncomment on <Event>". This script:
  * uncomments every marked line and drops the marker,
  * uncomments the "#   weight: ..." style continuation lines right below a marked line,
  * uncomments whole blocks whose header is "# # ... # Uncomment on <Event>" (up to a blank line
    or the matching "# # Reserve edit end" line),
  * uncomments the lines between "# Reserve edit start: ...  # Uncomment on <Event>" and
    "# Reserve edit end", keeping those two as comments,
  * copies Resources/Textures/_Reserve/Logo/Events/<Logo>/ over Resources/Textures/Logo/.

Usage (from the repo root, on a fresh "<event>-<year>" branch made from master):
    python Tools/_Reserve/seasonal_event.py festive
    python Tools/_Reserve/seasonal_event.py halloween
    python Tools/_Reserve/seasonal_event.py festive --dry-run

To go back to normal, switch back to master: the activation branch is never merged.
"""

import argparse
import re
import shutil
import subprocess
import sys
from pathlib import Path

EVENTS = {
    # cli name: (marker word, logo folder)
    "halloween": ("Halloween", "Halloween"),
    "festive": ("Christmas", "Christmas"),
}

SEARCH_DIRS = ["Resources/Prototypes", "Resources/migration.yml", "Resources/ConfigPresets"]
LOGO_EVENTS = Path("Resources/Textures/_Reserve/Logo/Events")
LOGO_TARGET = Path("Resources/Textures/Logo")

COMMENTED = re.compile(r"^(?P<indent>[ \t]*)# ?(?P<rest>.*)$")


def uncomment(line: str) -> str:
    # ion_storm.yml style: "#  - WORD" where the "#" took the place of an indent space.
    if line.startswith("#  -"):
        return " " + line[1:]
    m = COMMENTED.match(line)
    if not m:
        return line
    return m.group("indent") + m.group("rest")


def split_eol(line: str) -> tuple[str, str]:
    body = line.rstrip("\r\n")
    return body, line[len(body):]


def activate_text(text: str, marker: str) -> tuple[str, int]:
    suffix = re.compile(r"[ \t]*#[ \t]*" + re.escape(marker) + r"[ \t]*$")
    lines = text.splitlines(keepends=True)
    out = []
    changed = 0
    i = 0
    while i < len(lines):
        body, eol = split_eol(lines[i])
        if not suffix.search(body):
            out.append(lines[i])
            i += 1
            continue

        stripped = suffix.sub("", body)
        head = stripped.lstrip()
        indent = stripped[: len(stripped) - len(head)]
        # "# Reserve edit start: ...  # Uncomment on X": the header and end lines stay comments,
        # only the lines between them are uncommented.
        is_plain_block = head.startswith("# Reserve edit start")
        is_block = head.startswith("# #")
        out.append((stripped if is_plain_block else uncomment(stripped)) + eol)
        changed += 1
        i += 1

        while i < len(lines):
            nbody, neol = split_eol(lines[i])
            if is_plain_block:
                if nbody.lstrip().startswith("# Reserve edit end"):
                    out.append(lines[i])
                    i += 1
                    break
                if not nbody.lstrip().startswith("#"):
                    break
                out.append(uncomment(nbody) + neol)
                changed += 1
                i += 1
            elif is_block:
                # Block: everything up to a blank line or the "# # ... end" line.
                if not nbody.strip():
                    break
                if not nbody.lstrip().startswith("#"):
                    break
                out.append(uncomment(nbody) + neol)
                changed += 1
                i += 1
                if nbody.lstrip().startswith("# #") and " end" in nbody:
                    break
            else:
                # Single entry: take "#   key: value" continuation lines at the same indent.
                if not nbody.startswith(indent + "#   ") and not nbody.startswith(indent + "#\t"):
                    break
                if suffix.search(nbody):
                    break
                out.append(uncomment(nbody) + neol)
                changed += 1
                i += 1
    return "".join(out), changed


def tracked_files(root: Path) -> list[Path]:
    try:
        res = subprocess.run(["git", "ls-files", "--", *SEARCH_DIRS], cwd=root, capture_output=True, text=True, check=True)
        return [root / p for p in res.stdout.splitlines() if p.endswith(".yml")]
    except (OSError, subprocess.CalledProcessError):
        files = []
        for d in SEARCH_DIRS:
            p = root / d
            files += [p] if p.is_file() else list(p.rglob("*.yml"))
        return files


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("event", choices=sorted(EVENTS))
    ap.add_argument("--root", type=Path, default=Path("."), help="repo root (default: current dir)")
    ap.add_argument("--dry-run", action="store_true", help="only report what would change")
    ap.add_argument("--no-logo", action="store_true", help="leave the logo alone")
    args = ap.parse_args()

    marker_word, logo_dir = EVENTS[args.event]
    marker = f"Uncomment on {marker_word}"
    root = args.root.resolve()

    total = 0
    for path in tracked_files(root):
        raw = path.read_bytes()
        text = raw.decode("utf-8")
        if marker not in text:
            continue
        new, n = activate_text(text, marker)
        total += n
        print(f"{n:5} lines  {path.relative_to(root).as_posix()}")
        if not args.dry_run:
            path.write_bytes(new.encode("utf-8"))

    leftover = []
    if not args.dry_run:
        for path in tracked_files(root):
            if marker in path.read_text(encoding="utf-8"):
                leftover.append(path.relative_to(root).as_posix())

    if not args.no_logo:
        src = root / LOGO_EVENTS / logo_dir
        if not (src / "logo.png").is_file():
            print(f"no logo at {src}, skipped", file=sys.stderr)
        else:
            for f in src.rglob("*"):
                if f.is_file():
                    dest = root / LOGO_TARGET / f.relative_to(src)
                    print(f"logo   {dest.relative_to(root).as_posix()}")
                    if not args.dry_run:
                        dest.parent.mkdir(parents=True, exist_ok=True)
                        shutil.copyfile(f, dest)

    print(f"{'would change' if args.dry_run else 'changed'} {total} lines for {marker!r}")
    if leftover:
        print("markers left behind, check by hand:", *leftover, sep="\n  ", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
