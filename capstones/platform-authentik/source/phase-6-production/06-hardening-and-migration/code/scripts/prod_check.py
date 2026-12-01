#!/usr/bin/env python3
"""Check a production settings file against the rules of chapter 06. Standard library only.

  python scripts/prod_check.py [env-file]        default: production/production.env.example

It only reads KEY=VALUE lines. Exit code 0 when every rule passes.
"""
import re
import sys
from pathlib import Path


def read_env(path):
    values = {}
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip()
    return values


def is_strong(value, minimum):
    return len(value) >= minimum and not re.search(r"CHANGE_ME|local|demo|fake", value, re.IGNORECASE)


RULES = [
    ("the image version is pinned (YYYY.M.P)", lambda env: bool(re.fullmatch(r"\d{4}\.\d{1,2}\.\d+", env.get("AUTHENTIK_TAG", "")))),
    ("PUBLIC_URL uses https", lambda env: env.get("PUBLIC_URL", "").startswith("https://")),
    ("trusted proxy networks are set and narrow",
     lambda env: env.get("AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS", "") not in ("", "0.0.0.0/0", "::/0")),
    ("PG_PASS is long and not a placeholder", lambda env: is_strong(env.get("PG_PASS", ""), 24)),
    ("AUTHENTIK_SECRET_KEY is long and not a placeholder", lambda env: is_strong(env.get("AUTHENTIK_SECRET_KEY", ""), 50)),
    ("the smoke grant is off (TASKS_SMOKE_ENABLED is empty)", lambda env: env.get("TASKS_SMOKE_ENABLED", "") == ""),
    ("no demo user passwords (TASKS_*_PASSWORD)",
     lambda env: not any(key.startswith("TASKS_") and key.endswith("_PASSWORD") for key in env)),
]


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else "production/production.env.example"
    env = read_env(path)
    failed = 0
    for label, rule in RULES:
        ok = rule(env)
        print(f"{'PASS' if ok else 'FAIL'}  {label}")
        failed += 0 if ok else 1
    print(f"{len(RULES) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
