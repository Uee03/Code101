"""Shared helper for the lab scripts: reads ../.env, then asks the Supabase CLI for anything still missing."""
import os
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
KEYS = ("API_URL", "DB_URL", "PUBLISHABLE_KEY", "SECRET_KEY", "SERVICE_ROLE_KEY")


def parse(text):
    """Turn KEY=VALUE lines (values may be quoted, as `supabase status -o env` prints them) into a dict."""
    values = {}
    for line in text.splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip().strip('"')
    return values


def fill(values):
    for key, value in values.items():
        if value:
            os.environ.setdefault(key, value)  # real environment variables win


def load():
    env_file = ROOT / ".env"
    if env_file.is_file():
        fill(parse(env_file.read_text(encoding="utf-8")))
    if all(os.environ.get(key) for key in KEYS):
        return
    cli = os.environ.get("SUPABASE_CLI", "supabase")
    try:
        done = subprocess.run([cli, "status", "-o", "env"], cwd=ROOT, capture_output=True, text=True, timeout=60)
    except (OSError, subprocess.SubprocessError) as err:
        raise SystemExit(f"cannot run '{cli} status -o env': {err}")
    if done.returncode != 0:
        raise SystemExit("supabase status failed: is the stack running? Start it with: supabase start")
    fill(parse(done.stdout))


def need(name):
    value = os.environ.get(name, "")
    if not value:
        raise SystemExit(f"{name} is not set: put it in .env or start the stack (supabase start)")
    return value
