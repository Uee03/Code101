#!/usr/bin/env python3
"""Create supabase/signing_keys.json (an array with one ES256 key) using `supabase gen signing-key`. Standard library only.

  python scripts/make_signing_key.py

The CLI runs in a scratch project, so it works before this project's config points at the key file.
An existing file is never overwritten. The file is git-ignored: never commit it.
"""
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

from supabase_env import ROOT

TARGET = ROOT / "supabase" / "signing_keys.json"


def generate(cli):
    with tempfile.TemporaryDirectory() as scratch:
        (Path(scratch) / "supabase").mkdir()
        (Path(scratch) / "supabase" / "config.toml").write_text('project_id = "keygen"\n', encoding="utf-8")
        done = subprocess.run(
            [cli, "gen", "signing-key", "--algorithm", "ES256", "--workdir", scratch],
            capture_output=True, text=True, timeout=60,
        )
    if done.returncode != 0:
        raise SystemExit(f"'{cli} gen signing-key' failed: {done.stderr.strip()[:300]}")
    text = done.stdout
    try:
        return json.loads(text[text.index("{"):text.rindex("}") + 1])
    except ValueError:
        raise SystemExit("could not find a JSON key in the CLI output")


def main():
    if TARGET.exists():
        print(f"kept {TARGET.relative_to(ROOT)} (it already exists)")
        return 0
    key = generate(os.environ.get("SUPABASE_CLI", "supabase"))
    TARGET.write_text(json.dumps([key], indent=2) + "\n", encoding="utf-8")
    print(f"wrote {TARGET.relative_to(ROOT)} with 1 ES256 key (git-ignored, never commit it)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
