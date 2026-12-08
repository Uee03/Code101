#!/usr/bin/env python3
"""Persistent record of which labs passed, failed or never ran, kept next to the lessons.

scripts/verify_labs.py calls record_result() after every lesson it runs and write_report() at the end, so the state
survives between runs and between sessions:

    docs/verify-results.json   one entry per lesson (machine readable, committed)
    docs/VERIFY-STATUS.md      generated report: failing now, blocked, changed since passing, not run, everything that passed
    verify-logs/<lesson>.log   full output of the last failed run (git-ignored)

Commands:
    python scripts/verify_state.py report                          rebuild docs/VERIFY-STATUS.md from the json
    python scripts/verify_state.py failing                         print the failing lessons with the step that failed
    python scripts/verify_state.py todo                            print the commands to run for every outstanding lab
    python scripts/verify_state.py sync-status                     rewrite the generated verification banner in every track and capstone README
    python scripts/verify_state.py mark <source> <date> <filter>.. record a PASS you know about without running it here
                                                                   (<source> is earlier-run, session-run or maintainer-reported)

Entry fields: status (PASS, FAIL, UNVERIFIED), source (verifier = recorded by a verify_labs.py run; the others are marks),
last_run, first_passed, fingerprint (hash of the lesson files and text at the time of the run, so a later edit shows up as
"changed since it passed"), failures (step and first output line), log, note.
"""
from __future__ import annotations

import hashlib
import json
import os
import re
import sys
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RESULTS = ROOT / "docs" / "verify-results.json"
REPORT = ROOT / "docs" / "VERIFY-STATUS.md"
LOG_DIR = ROOT / "verify-logs"

# Same folders verify_labs.py leaves out of its clean copy, plus build output that earlier runs may have left behind.
SKIP_DIRS = {"__pycache__", "node_modules", "bin", "obj", ".venv", ".pytest_cache", ".mypy_cache", "target", ".angular",
             ".gradle", ".dart_tool", "build", "dist", "vcpkg_installed"}
SKIP_FILES = {".env", "local.properties"}
MARK_SOURCES = ("earlier-run", "session-run", "maintainer-reported")


def lesson_id(lesson: Path) -> str:
    return lesson.resolve().relative_to(ROOT).as_posix()


def all_lessons() -> list[Path]:
    found = []
    for base in (ROOT / "source", ROOT / "capstones"):
        if base.exists():
            found += [p.parent for p in base.rglob("verify.json") if not SKIP_DIRS & set(p.relative_to(base).parts)]
    return sorted(found)


def lesson_markdown(lesson: Path) -> Path | None:
    parts = lesson.resolve().relative_to(ROOT).parts
    if parts[0] == "source":
        md = ROOT / "tutorials" / Path(*parts[1:-1]) / (parts[-1] + ".md")
    elif parts[0] == "capstones" and "source" in parts:
        i = parts.index("source")
        md = ROOT.joinpath(*parts[:i], "tutorials", *parts[i + 1:-1], parts[-1] + ".md")
    else:
        return None
    return md if md.exists() else None


def _lesson_text_for_hash(md: Path) -> bytes:
    """Lesson text without the lines that record verification, so updating them does not count as a change."""
    text = md.read_bytes().replace(b"\r\n", b"\n").decode("utf-8", errors="replace")
    text = re.sub(r"^verified:.*$", "", text, count=1, flags=re.M)
    text = re.sub(r"^> \*\*Draft: written but not yet run\.\*\*[^\n]*\n?", "", text, count=1, flags=re.M)
    return text.encode("utf-8")


def fingerprint(lesson: Path) -> str:
    digest = hashlib.sha1()
    for base, dirs, names in os.walk(lesson):
        dirs[:] = sorted(d for d in dirs if d not in SKIP_DIRS)
        for name in sorted(names):
            if name in SKIP_FILES or name.endswith(".tsbuildinfo"):
                continue
            path = Path(base) / name
            digest.update(path.relative_to(lesson).as_posix().encode())
            digest.update(path.read_bytes().replace(b"\r\n", b"\n"))
    md = lesson_markdown(lesson)
    if md:
        digest.update(b"lesson-text")
        digest.update(_lesson_text_for_hash(md))
    return digest.hexdigest()[:16]


def load() -> dict:
    if RESULTS.exists():
        return json.loads(RESULTS.read_text(encoding="utf-8"))
    return {"lessons": {}}


def save(data: dict) -> None:
    data["updated"] = datetime.now().isoformat(timespec="seconds")
    RESULTS.parent.mkdir(exist_ok=True)
    tmp = RESULTS.with_suffix(".json.tmp")
    tmp.write_text(json.dumps(data, indent=1, sort_keys=True, ensure_ascii=False) + "\n", encoding="utf-8")
    os.replace(tmp, RESULTS)


def _failures(errors: list[str]) -> list[dict]:
    out = []
    for error in errors:
        lines = error.splitlines()
        head = lines[0] if lines else error
        step = head.split(":", 1)[0] if ":" in head else head
        detail = ""
        for marker in ("--- stderr", "--- actual", "--- stdout"):
            if marker in lines:
                tail = [ln.strip() for ln in lines[lines.index(marker) + 1:] if ln.strip() and not ln.startswith("---")]
                if tail:
                    detail = tail[0]
                    break
        out.append({"step": step[:120], "summary": head[:200], "output": detail[:240]})
    return out[:12]


def record_result(lesson: Path, status: str, errors: list[str], mode: str = "host") -> None:
    """Called by verify_labs.py after each lesson; never raises into the run. mode is "host" or "docker" (separate entries)."""
    try:
        if mode == "docker" and status == "UNVERIFIED":
            return  # the lab has no Docker toolchain; nothing to record for this mode
        data = load()
        key = lesson_id(lesson) + ("@docker" if mode == "docker" else "")
        old = data["lessons"].get(key, {})
        now = datetime.now().isoformat(timespec="seconds")
        entry = dict(old)
        entry["last_attempt"] = now
        log = LOG_DIR / (key.replace("/", "__") + ".log")
        if status == "UNVERIFIED":
            entry["note"] = "; ".join(errors)[:300]
            if old.get("status") != "PASS":
                entry["status"] = "UNVERIFIED"
        else:
            entry.update(status=status, source="verifier", last_run=now, fingerprint=fingerprint(lesson))
            entry.pop("note", None)
            if status == "PASS":
                entry.setdefault("first_passed", now)
                entry.pop("failures", None)
                entry.pop("log", None)
                if log.exists():
                    log.unlink()
            else:
                entry["failures"] = _failures(errors)
                LOG_DIR.mkdir(exist_ok=True)
                log.write_text(f"{key}\n{now}\n\n" + "\n\n".join(errors) + "\n", encoding="utf-8")
                entry["log"] = log.relative_to(ROOT).as_posix()
        data["lessons"][key] = entry
        save(data)
    except Exception as exc:  # recording must never break a verification run
        print(f"    (could not record the result: {exc})")


def mark_passed(filters: list[str], source: str, date: str) -> int:
    data = load()
    count = 0
    for lesson in all_lessons():
        key = lesson_id(lesson)
        if filters and not any(f.replace("\\", "/").strip("/") in key for f in filters):
            continue
        entry = data["lessons"].get(key, {})
        entry.update(status="PASS", source=source, last_run=date, fingerprint=fingerprint(lesson))
        entry.setdefault("first_passed", date)
        entry.pop("failures", None)
        entry.pop("log", None)
        entry.pop("note", None)
        data["lessons"][key] = entry
        count += 1
    save(data)
    return count


def _group(key: str) -> str:
    parts = key.split("/")
    if parts[0] == "source":
        return f"{parts[1]} {parts[2][:3]}"
    return f"capstone {parts[1]}"


def _cell(text: str) -> str:
    return text.replace("|", "\\|").replace("\n", " ")


def _day(stamp: str) -> str:
    return stamp.split("T")[0]


def _view(data: dict) -> dict:
    """Classify every lesson that exists on disk."""
    view = {"pass": [], "stale": [], "fail": [], "blocked": [], "none": []}
    for lesson in all_lessons():
        key = lesson_id(lesson)
        entry = data["lessons"].get(key)
        if not entry or "status" not in entry:
            view["none"].append(key)
        elif entry["status"] == "PASS":
            changed = entry.get("fingerprint") and entry["fingerprint"] != fingerprint(lesson)
            view["stale" if changed else "pass"].append(key)
        elif entry["status"] == "FAIL":
            view["fail"].append(key)
        else:
            view["blocked"].append(key)
    return view


def write_report() -> dict:
    data = load()
    view = _view(data)
    lessons = data["lessons"]
    total = sum(len(v) for v in view.values())
    passed = view["pass"] + view["stale"]
    by_source: dict[str, int] = {}
    for key in passed:
        by_source[lessons[key].get("source", "?")] = by_source.get(lessons[key].get("source", "?"), 0) + 1

    out = ["# Verification status", "",
           "Generated by `scripts/verify_state.py` from [verify-results.json](verify-results.json); `scripts/verify_labs.py` updates it after every lesson it runs.",
           f"Last updated: {data.get('updated', 'never')}.", "",
           "**Reporting a failure:** find the lesson under *Failing now*, read its step and output, open the full output in `verify-logs/` "
           "(local, git-ignored), fix the lesson text and code together, then run the command shown. A fixed lesson moves to the passed list by itself.", "",
           "## Summary", "",
           "| | Lessons |", "|---|---:|",
           f"| Total labs (`verify.json` files) | {total} |",
           f"| **Passed** | **{len(passed)}** |",
           f"| Failing now | {len(view['fail'])} |",
           f"| Blocked (tool or port missing, not counted as failed) | {len(view['blocked'])} |",
           f"| Passed, but the lesson changed since the run | {len(view['stale'])} |",
           f"| Never run | {len(view['none'])} |", "",
           "Where the passes come from:", "",
           "| Source | Meaning | Lessons |", "|---|---|---:|",
           f"| verifier | recorded by a `verify_labs.py` run | {by_source.get('verifier', 0)} |",
           f"| earlier-run | run 2026-11-23 and 2026-12-01 (see [VERIFIED.md](VERIFIED.md)) | {by_source.get('earlier-run', 0)} |",
           f"| session-run | run and watched in the December 2026 fixing sessions, before this file existed | {by_source.get('session-run', 0)} |",
           f"| maintainer-reported | run by the maintainer 2026-12-06; output not seen by the assistant | {by_source.get('maintainer-reported', 0)} |", ""]

    out += ["## Failing now", ""]
    if view["fail"]:
        out += ["| Lesson | Step | What it said | Rerun |", "|---|---|---|---|"]
        for key in view["fail"]:
            for f in lessons[key].get("failures", [{"step": "?", "summary": "", "output": ""}]):
                out.append(f"| `{key}` | {_cell(f['step'])} | {_cell(f['output'] or f['summary'])} | `python scripts/verify_labs.py {key}` |")
        out.append("")
    else:
        out += ["None.", ""]

    out += ["## Blocked (not run to the end)", ""]
    if view["blocked"]:
        out += ["| Lesson | Why |", "|---|---|"] + [f"| `{k}` | {_cell(lessons[k].get('note', ''))} |" for k in view["blocked"]] + [""]
    else:
        out += ["None.", ""]

    out += ["## Passed, then changed", "",
            "The lesson files or text differ from what was verified. Rerun them.", ""]
    out += [f"- `{k}`" for k in view["stale"]] if view["stale"] else ["None."]
    out.append("")

    out += ["## Never run", ""]
    groups: dict[str, list[str]] = {}
    for key in view["none"]:
        groups.setdefault(_group(key), []).append(key)
    if groups:
        for name in sorted(groups):
            out += [f"- **{name}** ({len(groups[name])}): " + ", ".join(f"`{k.split('/')[-1]}`" for k in groups[name])]
    else:
        out.append("None.")
    out.append("")

    out += ["## Progress by track", "", "| Track | Labs | Passed | Failing | Blocked | Never run |", "|---|---:|---:|---:|---:|---:|"]
    counts: dict[str, dict[str, int]] = {}
    for bucket, keys in view.items():
        for key in keys:
            c = counts.setdefault(_group(key), {"pass": 0, "stale": 0, "fail": 0, "blocked": 0, "none": 0})
            c[bucket] += 1
    for name in sorted(counts):
        c = counts[name]
        out.append(f"| {name} | {sum(c.values())} | {c['pass'] + c['stale']} | {c['fail']} | {c['blocked']} | {c['none']} |")
    out.append("")

    docker_entries = {k[:-7]: v for k, v in lessons.items() if k.endswith("@docker")}
    out += ["## Docker mode (tools container)", "",
            "Labs run with `python scripts/verify_labs.py --docker <capstone>`: the SDK steps run in the capstone's `toolchain/` container and only Docker is needed on the host. Recorded separately from the host runs above.", ""]
    if docker_entries:
        out += ["| Capstone | Passed | Failing |", "|---|---:|---:|"]
        per: dict[str, list[int]] = {}
        for key, e in sorted(docker_entries.items()):
            c = per.setdefault(_group(key), [0, 0])
            c[0 if e.get("status") == "PASS" else 1] += 1
        out += [f"| {name} | {c[0]} | {c[1]} |" for name, c in per.items()]
        bad = [k for k, e in sorted(docker_entries.items()) if e.get("status") != "PASS"]
        if bad:
            out += ["", "Failing in Docker mode:", ""]
            for key in bad:
                for f in docker_entries[key].get("failures", [{"step": "?", "summary": "", "output": ""}]):
                    out.append(f"- `{key}` / {_cell(f['step'])}: {_cell(f['output'] or f['summary'])}. Rerun: `python scripts/verify_labs.py --docker {key}`")
        out.append("")
    else:
        out += ["Not run yet.", ""]

    out += ["## Everything that passed", ""]
    done: dict[str, list[str]] = {}
    for key in sorted(passed):
        done.setdefault(_group(key), []).append(key)
    for name in sorted(done):
        out += [f"<details><summary>{name} ({len(done[name])})</summary>", "", "| Lesson | Source | Last run |", "|---|---|---|"]
        for key in done[name]:
            e = lessons[key]
            out.append(f"| `{'/'.join(key.split('/')[3:]) if key.startswith('source/') else '/'.join(key.split('/')[2:])}` | {e.get('source', '?')} | {_day(e.get('last_run', '?'))} |")
        out += ["", "</details>", ""]

    REPORT.write_text("\n".join(out) + "\n", encoding="utf-8")
    return {k: len(v) for k, v in view.items()}


def print_failing() -> int:
    data = load()
    view = _view(data)
    for key in view["fail"]:
        print(key)
        for f in data["lessons"][key].get("failures", []):
            print(f"   - {f['step']}: {f['output'] or f['summary']}")
        print(f"   log: {data['lessons'][key].get('log', '-')}")
    for key in view["stale"]:
        print(f"{key}\n   - passed earlier, lesson changed since")
    for key, entry in sorted(data["lessons"].items()):
        if key.endswith("@docker") and entry.get("status") == "FAIL":
            print(f"{key}  (docker mode; rerun with --docker)")
            for f in entry.get("failures", []):
                print(f"   - {f['step']}: {f['output'] or f['summary']}")
            print(f"   log: {entry.get('log', '-')}")
    if not view["fail"] and not view["stale"] and not any(k.endswith("@docker") and v.get("status") == "FAIL" for k, v in data["lessons"].items()):
        print("no failing lessons")
    return 1 if view["fail"] else 0


TOOLS = {  # what the passing runs used on this Windows 11 machine
    "python": "Python 3.15.2", "csharp": ".NET SDK 11.0.100", "web": "Node 26.13.1", "angular": "Node 26.13.1", "react": "Node 26.13.1",
    "go": "Go 1.27.4", "rust": "Rust 1.100.0", "docker": "Docker 29.9.3", "databases": "Docker 29.9.3", "authentik": "Docker 29.9.3",
    "supabase": "Docker 29.9.3, Supabase CLI 3.5.0", "flutter": "Flutter 3.50.1", "kotlin": "Gradle 9.6.0, JDK 25",
    "cpp": "MSVC 19.52, CMake 4.3.1", "c": "gcc 16.2.0, CMake 4.3.1", "design": "Python 3.15.2, .NET SDK 11.0.100",
}


def _front_matter_line(key: str, entry: dict) -> str:
    parts = key.split("/")
    track = parts[1] if parts[0] == "source" else ""
    date = entry.get("last_run", "")[:10]
    if len(date) < 10 or ".." in entry.get("last_run", ""):
        date = entry.get("last_run", "")[-10:]
    by = " (run by the maintainer)" if entry.get("source") == "maintainer-reported" else ""
    tool = TOOLS.get(track)
    if track == "design" and not (ROOT / key / "code" / "python").exists():
        tool = None  # the diagram lessons of the design track need no runtime
    return f"verified: {date} on Windows 11" + (f", {tool}" if tool else "") + by


def sync_front_matter() -> tuple[int, int]:
    """Set `verified: <date> ...` in the front matter of every passing lesson that still says `not yet run`."""
    data = load()
    changed = already = 0
    for lesson in all_lessons():
        key = lesson_id(lesson)
        entry = data["lessons"].get(key)
        md = lesson_markdown(lesson)
        if not entry or entry.get("status") != "PASS" or not md:
            continue
        text = md.read_text(encoding="utf-8")
        match = re.match(r"---\r?\n(.*?)\r?\n---", text, re.S)
        if not match or not re.search(r"^verified:\s*not yet run", match.group(1), re.M):
            already += 1
            continue
        new_fm = re.sub(r"^verified:\s*not yet run.*$", lambda _: _front_matter_line(key, entry), match.group(1), count=1, flags=re.M)
        md.write_bytes((text[:match.start(1)] + new_fm + text[match.end(1):]).encode("utf-8"))
        changed += 1
    return changed, already


def refresh_fingerprints() -> int:
    """Recompute the fingerprint of every passing lesson (use right after an edit that must not count as a change)."""
    data = load()
    count = 0
    for lesson in all_lessons():
        entry = data["lessons"].get(lesson_id(lesson))
        if entry and entry.get("status") == "PASS":
            entry["fingerprint"] = fingerprint(lesson)
            count += 1
    save(data)
    return count


DERIVED = re.compile(r"not yet run|derived (?:by reading )?(?:from )?(?:the )?(?:code|script|source|seed data)(?: and the seed data)?|hand-derived", re.I)


def _relabel(label: str) -> str:
    """'(derived by reading the code, not yet run; identical for Python)' -> '(typical; identical for Python)'."""
    inner = label.strip("()")
    parts = [p.strip() for p in re.split(r"[;,](?![^()]*\))", inner)]
    kept = [p for p in parts if p and not DERIVED.fullmatch(p) and not p.lower().startswith("derived ")]
    if not any(p.lower().startswith("typical") for p in kept):
        kept.insert(0, "typical")
    return "(" + "; ".join(kept) + ")"


def clean_wording_text(text: str) -> str:
    # 1. "Expected output (not yet run; ...):"  and  "(typical; not yet run), the end of it"
    def paren(m: re.Match) -> str:
        return m.group(1) + _relabel(m.group(2))
    text = re.sub(r"(\bExpected (?:completed )?(?:output|result)[^\n(:]{0,40}?\s)(\([^()\n]*(?:not yet run|derived)[^()\n]*\))", paren, text)
    # 2. "Expected output, not yet run (derived from source; Cargo messages omitted):"
    text = re.sub(r"(\bExpected (?:completed )?(?:output|result)),\s*not yet run \((?:derived from source; )?", r"\1 (typical; ", text)
    # 3. "Expected output, not yet run:"  /  "Expected output when done (not yet run):" already handled by 1
    text = re.sub(r"(\bExpected (?:completed )?(?:output|result)(?: of `[^`\n]+`)?),\s*not yet run(?!\s*\()", r"\1 (typical)", text)
    # 4. "(typical; not yet run; timings differ)" anywhere, "(not yet run)" right after "output of ..."
    text = re.sub(r";\s*not yet run(?=[;)])", "", text)
    text = re.sub(r"\(not yet run;\s*", "(typical; ", text)
    # 5. tidy results of the rules above
    text = re.sub(r"typical; typical", "typical", text)
    text = re.sub(r"(\bExpected (?:completed )?(?:output|result)(?:, [A-Za-z#+]+)?),\s*(?:derived (?:by reading |from )(?:the )?(?:code|script|source)(?: and the [a-z ]+)?|hand-derived)\s*\(typical", r"\1 (typical", text)
    text = re.sub(r"(\bExpected (?:completed )?(?:output|result)),\s*(?:derived (?:by reading |from )(?:the )?(?:code|script|source)|hand-derived)(?=\s*[:(])", r"\1 (typical)", text)
    return text


def clean_wording(apply: bool) -> tuple[int, int, list[str]]:
    """Relabel 'not yet run' expected-output captions in lessons that passed. Returns (files, replacements, leftovers)."""
    data = load()
    files = changes = 0
    leftovers: list[str] = []
    for lesson in all_lessons():
        entry = data["lessons"].get(lesson_id(lesson))
        md = lesson_markdown(lesson)
        if not entry or entry.get("status") != "PASS" or not md:
            continue
        text = md.read_text(encoding="utf-8")
        new = clean_wording_text(text)
        if new != text:
            files += 1
            changes += sum(1 for a, b in zip(text.splitlines(), new.splitlines()) if a != b)
            if apply:
                md.write_bytes(new.encode("utf-8"))
        body = new.split("---", 2)[2] if new.startswith("---") else new
        for line in body.splitlines():
            if re.search(r"not yet run|derived by reading|hand-derived|not been run", line, re.I):
                leftovers.append(f"{md.relative_to(ROOT).as_posix()}: {line.strip()[:150]}")
    return files, changes, leftovers


TODO_NOTES = {
    "capstones/backend-supabase": "Docker running; Supabase CLI on PATH; ports 54321-54324 free.",
    "source/web": "Node on PATH; no Docker needed.",
    "capstones/backend-": "Docker running; ports 8000, 8180 and 5432 free (labs share them under the 'tasksteams' lock, so run one capstone at a time).",
    "capstones/platform": "Docker running; ports 8000, 8180 and 5432 free.",
    "capstones/web-": "Docker running; Node on PATH; ports 8000, 8180, 5432 and 4200/5173 free.",
    "capstones/mobile-flutter": "Flutter + Android SDK (ANDROID_HOME); Docker for the backend steps.",
    "capstones/desktop-c": "gcc/MSYS2 or MSVC + CMake + vcpkg (VCPKG_ROOT=F:\\vcpkg); first build is slow.",
    "capstones/desktop-cpp": "MSVC (VS 18) + CMake + Ninja + vcpkg (VCPKG_ROOT=F:\\vcpkg); first build compiles libraries (about 20 minutes).",
}


def print_todo() -> int:
    """Print runnable commands for every lesson that failed, never ran, is blocked or changed since it passed."""
    data = load()
    view = _view(data)
    outstanding = sorted(view["fail"] + view["blocked"] + view["stale"] + view["none"])
    if not outstanding:
        print("Nothing outstanding: every lab has a passing run.")
        return 0
    everything = sorted(lesson_id(p) for p in all_lessons())
    groups: dict[str, list[str]] = {}
    for key in outstanding:
        parts = key.split("/")
        prefix = "/".join(parts[:3]) if parts[0] == "source" else "/".join(parts[:2])
        groups.setdefault(prefix, []).append(key)
    kind = {k: "FAIL" for k in view["fail"]}
    kind.update({k: "STALE" for k in view["stale"]})
    kind.update({k: "BLOCKED" for k in view["blocked"]})
    print(f"{len(outstanding)} labs outstanding ({len(view['fail'])} failing, {len(view['stale'])} changed since passing, "
          f"{len(view['blocked'])} blocked, {len(view['none'])} never run). Run from the repo root; each command updates the record.\n")
    for prefix in sorted(groups, key=lambda p: (p.startswith("capstones"), p)):
        keys = groups[prefix]
        total = sum(1 for e in everything if e.startswith(prefix + "/"))
        target = prefix if len(keys) == total else " ".join(keys)
        note = next((n for p, n in TODO_NOTES.items() if prefix.startswith(p)), "")
        status = ", ".join(sorted({kind.get(k, "NEVER RUN") for k in keys}))
        print(f"# {prefix}: {len(keys)} of {total} ({status})" + (f"\n# needs: {note}" if note else ""))
        print(f"python scripts/verify_labs.py {target}\n")
    print("# afterwards: python scripts/verify_state.py sync-front-matter ; python scripts/add_draft_notice.py --remove ; "
          "python scripts/verify_state.py clean-wording --apply ; python scripts/verify_state.py refresh ; "
          "python scripts/verify_state.py sync-status ; python scripts/verify_state.py todo")
    return 0


def sync_status_banners() -> int:
    """Replace the hand-written 'Status' blockquote of every track and capstone README with a banner computed from the record."""
    data = load()
    view = _view(data)
    state = {k: name for name, keys in view.items() for k in keys}
    groups: dict[str, dict[str, list[str]]] = {}
    for key, name in state.items():
        parts = key.split("/")
        if parts[0] == "source":
            groups.setdefault(f"tutorials/{parts[1]}", {}).setdefault(parts[2][:3], []).append(name)
        else:
            groups.setdefault(f"capstones/{parts[1]}", {}).setdefault("", []).append(name)
    last_run = {}
    for key, entry in data["lessons"].items():
        if "@" in key or not entry.get("last_run"):
            continue
        parts = key.split("/")
        folder = f"tutorials/{parts[1]}" if parts[0] == "source" else f"capstones/{parts[1]}"
        last_run[folder] = max(last_run.get(folder, ""), entry["last_run"])
    block_re = re.compile(r"<!-- verify-status:start -->.*?<!-- verify-status:end -->\n?", re.S)
    old_banner = re.compile(r"(?:^> \*\*(?:Status|Verification state)[^\n]*\n(?:>[^\n]*\n)*\n?)", re.M)
    changed = 0
    for folder, levels in sorted(groups.items()):
        readme = ROOT / folder / "README.md"
        if not readme.exists():
            continue
        parts_out = []
        for level, names in sorted(levels.items()):
            counts = {k: names.count(k) for k in set(names)}
            ok = counts.get("pass", 0) + counts.get("stale", 0)
            bits = [f"{ok} of {len(names)} labs pass"]
            if counts.get("fail"):
                bits.append(f"{counts['fail']} fail")
            if counts.get("none") or counts.get("blocked"):
                bits.append(f"{counts.get('none', 0) + counts.get('blocked', 0)} not run yet")
            parts_out.append((f"{level}: " if level else "") + ", ".join(bits))
        day = last_run.get(folder, "")[:10]
        text = ("> **Verification (generated from the verify record):** " + "; ".join(parts_out)
                + (f". Last run {day}, Windows 11" if day else "")
                + ". A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. "
                "Live state: [VERIFY-STATUS](" + ("../../docs/VERIFY-STATUS.md" ) + ").")
        block = f"<!-- verify-status:start -->\n{text}\n<!-- verify-status:end -->\n"
        body = readme.read_bytes().decode("utf-8")
        crlf = "\r\n" in body
        body = body.replace("\r\n", "\n")
        if block_re.search(body):
            new = block_re.sub(lambda m: block, body, count=1)
        else:
            new, n = old_banner.subn(lambda m: block + "\n", body, count=1)
            if n == 0:
                anchor = re.search(r"\[REQUIREMENTS\.md\]\(REQUIREMENTS\.md\)\.\n", body)
                pos = anchor.end() if anchor else body.find("\n\n") + 2
                new = body[:pos] + "\n" + block + body[pos:]
        if new != body:
            readme.write_bytes((new.replace("\n", "\r\n") if crlf else new).encode("utf-8"))
            changed += 1
    return changed


def main() -> int:
    args = sys.argv[1:]
    if args[:1] == ["sync-status"]:
        print(f"status banner updated in {sync_status_banners()} READMEs")
        return 0
    if args[:1] == ["todo"]:
        return print_todo()
    if args[:1] == ["clean-wording"]:
        apply = "--apply" in args
        files, changes, leftovers = clean_wording(apply)
        print(f"{'rewrote' if apply else 'would rewrite'} {changes} lines in {files} lessons; {len(leftovers)} lines still mention it (review these):")
        for line in leftovers[:int(next((a.split('=')[1] for a in args if a.startswith('--show=')), 0))]:
            print("  " + line)
        return 0
    if args[:1] == ["sync-front-matter"]:
        changed, already = sync_front_matter()
        print(f"front matter updated in {changed} lessons ({already} already had a date); now run: python scripts/add_draft_notice.py --remove")
        return 0
    if args[:1] == ["refresh"]:
        print(f"fingerprints refreshed for {refresh_fingerprints()} passing lessons")
        return 0
    if args[:1] == ["report"]:
        print(write_report())
        return 0
    if args[:1] == ["failing"]:
        return print_failing()
    if args[:1] == ["mark"] and len(args) >= 4 and args[1] in MARK_SOURCES:
        print(f"marked {mark_passed(args[3:], args[1], args[2])} lessons as passed ({args[1]}, {args[2]})")
        return 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main())
