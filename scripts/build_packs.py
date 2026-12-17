#!/usr/bin/env python3
"""Build Code101 source-pack zips into packs/ (published with the repository).

Usage:
    python scripts/build_packs.py                  # one zip per project + art library
    python scripts/build_packs.py python           # only projects whose name contains "python"
    python scripts/build_packs.py --list           # show what would be built

Inputs:   source/<track>/<level>/<phase>/...   and   capstones/<name>/source/<phase>/...
Outputs:  packs/<track>.zip           one zip per track: <track>/<level>/<phase>/<lesson>/...
          packs/<capstone>.zip        one zip per capstone: <capstone>/<phase>/<chapter>/...
          packs/code101-art-assets.zip   (whole art library)

Per lesson, art listed in the lesson markdown front matter (assets: [ui/search, ...]) is copied into
<lesson>/assets/ inside the zip, together with the CC0 license.
"""
from __future__ import annotations

import re
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DIST = ROOT / "packs"
ART = ROOT / "assets" / "art"
EXCLUDE = {"node_modules", "bin", "obj", "target", "build", "dist", "packs", ".gradle", ".dart_tool", ".next", ".vs", ".idea", "vcpkg_installed", ".venv", "venv", "__pycache__", ".pytest_cache", ".mypy_cache", ".ruff_cache", ".git"}
EXCLUDE_FILES = {".env", ".DS_Store", "Thumbs.db"}
FIXED_TIME = (2026, 1, 1, 0, 0, 0)  # constant so rebuilding unchanged sources gives identical zips (clean git diffs)


def write_file(zf: zipfile.ZipFile, src: Path, arcname: str) -> None:
    info = zipfile.ZipInfo(arcname, FIXED_TIME)
    info.compress_type = zipfile.ZIP_DEFLATED
    info.external_attr = 0o644 << 16
    zf.writestr(info, src.read_bytes())


def files_under(folder: Path):
    for p in sorted(folder.rglob("*")):
        if p.is_file() and p.name not in EXCLUDE_FILES and not p.name.endswith(".log") and not (EXCLUDE & set(p.relative_to(folder).parts)):
            yield p


def front_matter_assets(md: Path) -> list[str]:
    if not md.exists():
        return []
    text = md.read_text(encoding="utf-8")
    m = re.match(r"---\n(.*?)\n---", text, re.S)
    if not m:
        return []
    a = re.search(r"^assets:\s*\[(.*?)\]", m.group(1), re.M)
    return [x.strip() for x in a.group(1).split(",") if x.strip()] if a else []


def lesson_md_for(lesson: Path) -> Path:
    rel = lesson.relative_to(ROOT).parts
    if rel[0] == "source":
        return ROOT / "tutorials" / Path(*rel[1:-1]) / (rel[-1] + ".md")
    i = rel.index("source")
    return ROOT.joinpath(*rel[:i], "tutorials", *rel[i + 1:-1], rel[-1] + ".md")


def add_phase(zf: zipfile.ZipFile, phase: Path, prefix: str) -> int:
    n = 0
    for f in files_under(phase):
        write_file(zf, f, f"{prefix}/{f.relative_to(phase).as_posix()}")
        n += 1
    uses_art = False
    for lesson in sorted(p for p in phase.iterdir() if p.is_dir()):
        for name in front_matter_assets(lesson_md_for(lesson)):
            icon = ART / "icons" / f"{name}.svg"
            if icon.exists():
                write_file(zf, icon, f"{prefix}/{lesson.name}/assets/icons/{name}.svg")
                uses_art = True
            else:
                print(f"  WARNING: art not found: {name} (lesson {lesson.name})")
    if uses_art:
        write_file(zf, ART / "LICENSE-ICONS-CC0.txt", f"{prefix}/LICENSE-ICONS-CC0.txt")
    return n


def collect() -> list[tuple[str, str, Path]]:
    """Return (project, folder inside the project zip, phase_dir) for every phase.
    A project is a track (all its levels) or a capstone (all its phases)."""
    out: list[tuple[str, str, Path]] = []
    src = ROOT / "source"
    if src.exists():
        for track in sorted(p for p in src.iterdir() if p.is_dir()):
            for level in sorted(p for p in track.iterdir() if p.is_dir()):
                for phase in sorted(p for p in level.iterdir() if p.is_dir()):
                    out.append((track.name, f"{level.name}/{phase.name}", phase))
    caps = ROOT / "capstones"
    if caps.exists():
        for cap in sorted(p for p in caps.iterdir() if p.is_dir() and (p / "source").exists()):
            for phase in sorted(p for p in (cap / "source").iterdir() if p.is_dir()):
                out.append((cap.name, phase.name, phase))
    return out


def main() -> int:
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    list_only = "--list" in sys.argv
    phases = [p for p in collect() if not args or any(a in p[0] for a in args)]
    projects: dict[str, list[tuple[str, Path]]] = {}
    for project, inner, phase in phases:
        projects.setdefault(project, []).append((inner, phase))
        if not (phase / "PACK-README.md").exists():
            print(f"  WARNING: {phase.relative_to(ROOT).as_posix()} has no PACK-README.md")
    if list_only:
        for project, items in projects.items():
            print(f"{project}.zip ({len(items)} phases)")
        if (ROOT / "unity").exists() and (not args or any(a in "unity" for a in args)):
            print("unity.zip (whole unity/ folder)")
        return 0
    DIST.mkdir(parents=True, exist_ok=True)
    for project, items in projects.items():
        files = 0
        with zipfile.ZipFile(DIST / f"{project}.zip", "w", zipfile.ZIP_DEFLATED) as zf:
            for inner, phase in items:
                files += add_phase(zf, phase, f"{project}/{inner}")
        print(f"built {project}.zip ({len(items)} phases, {files} files)")
    unity = ROOT / "unity"
    if unity.exists() and (not args or any(a in "unity" for a in args)):
        with zipfile.ZipFile(DIST / "unity.zip", "w", zipfile.ZIP_DEFLATED) as zf:
            count = 0
            for f in files_under(unity):
                write_file(zf, f, f"unity/{f.relative_to(unity).as_posix()}")
                count += 1
        print(f"built unity.zip ({count} files)")
    if not args and ART.exists():
        with zipfile.ZipFile(DIST / "code101-art-assets.zip", "w", zipfile.ZIP_DEFLATED) as zf:
            for f in files_under(ART):
                write_file(zf, f, f"code101-art-assets/{f.relative_to(ART).as_posix()}")
        print("built code101-art-assets.zip")
    return 0


if __name__ == "__main__":
    sys.exit(main())
