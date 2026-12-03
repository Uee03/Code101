#!/usr/bin/env python3
"""Check that every relative Markdown link in the repository points to an existing file or folder.

Usage:
    python scripts/check_md_links.py            # whole repository
    python scripts/check_md_links.py tutorials  # only paths starting with "tutorials"

Fenced code blocks and inline code are ignored (they contain code such as `[](x)` lambdas, not links).
External URLs and #anchors are not checked here: use scripts/check_links.py for URLs.
Exit code 1 when a link is broken.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parent.parent
SKIP_DIRS = {".git", "node_modules", "packs", "dist", ".gradle", "target", "bin", "obj", "build", ".dart_tool", ".venv", ".tools", ".scratch-verify"}
FENCE = re.compile(r"(?s)(```|~~~).*?\1")
INLINE = re.compile(r"`[^`\n]*`")
LINK = re.compile(r"\]\(([^)\s]+)")


def markdown_files(prefix: str):
    for path in sorted(ROOT.rglob("*.md")):
        rel = path.relative_to(ROOT)
        if SKIP_DIRS & set(rel.parts):
            continue
        if prefix and not rel.as_posix().startswith(prefix):
            continue
        yield path


def main() -> int:
    prefix = sys.argv[1].replace("\\", "/") if len(sys.argv) > 1 else ""
    broken = 0
    checked = 0
    for md in markdown_files(prefix):
        text = INLINE.sub("", FENCE.sub("", md.read_text(encoding="utf-8")))
        for target in LINK.findall(text):
            if target.startswith(("http://", "https://", "mailto:", "#")):
                continue
            checked += 1
            path_part = unquote(target.split("#", 1)[0])
            if path_part and not (md.parent / path_part).exists():
                broken += 1
                print(f"BROKEN {md.relative_to(ROOT).as_posix()}: {target}")
    print(f"{checked} relative links checked, {broken} broken")
    return 1 if broken else 0


if __name__ == "__main__":
    sys.exit(main())
