#!/usr/bin/env python3
"""Create .env from .env.example with fresh random secrets.

Usage:
    python scripts/make_env.py                              # create .env (refuses to overwrite an existing one)
    python scripts/make_env.py --force                      # overwrite
    python scripts/make_env.py --keycloak-port 8190 --authentik-port 9100 --postgres-port 5434

Any value that starts with change-me- is replaced by random letters and digits (no $ or # characters, which
Docker Compose would misread). The other values are kept exactly as in .env.example: they are the documented
temporary values, change them in .env if you like. The three port options also rewrite the URLs that contain the
port, so use them when another program on your computer already uses 8180, 9000 or 5432.
"""
from __future__ import annotations

import argparse
import re
import secrets
import string
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ALPHABET = string.ascii_letters + string.digits


def random_value(key: str) -> str:
    length = 64 if "SECRET" in key else 40 if "TOKEN" in key else 24
    return "".join(secrets.choice(ALPHABET) for _ in range(length))


def change_port(text: str, default: str, new: str, key: str) -> str:
    if new == default:
        return text
    text = re.sub(rf"^({key}=){default}\b", rf"\g<1>{new}", text, flags=re.M)
    return re.sub(rf"(?<=[:])({default})\b", new, text)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--force", action="store_true", help="overwrite an existing .env")
    parser.add_argument("--keycloak-port", default="8180")
    parser.add_argument("--authentik-port", default="9000")
    parser.add_argument("--postgres-port", default="5432")
    args = parser.parse_args()

    example, target = ROOT / ".env.example", ROOT / ".env"
    if target.exists() and not args.force:
        print(f"{target} already exists; use --force to replace it.")
        return 1

    text = example.read_text(encoding="utf-8")
    text = change_port(text, "8180", args.keycloak_port, "KEYCLOAK_PORT")
    text = change_port(text, "9000", args.authentik_port, "COMPOSE_PORT_HTTP")
    text = change_port(text, "5432", args.postgres_port, "POSTGRES_PORT")

    lines, replaced = [], []
    for line in text.splitlines():
        match = re.match(r"^([A-Z][A-Z0-9_]*)=(change-me.*)$", line)
        if match:
            line = f"{match.group(1)}={random_value(match.group(1))}"
            replaced.append(match.group(1))
        lines.append(line)
    with open(target, "w", encoding="utf-8", newline="\n") as handle:
        handle.write("\n".join(lines) + "\n")

    print(f"Wrote {target}")
    print("Random values generated for: " + ", ".join(replaced))
    print()
    print(f"  Keycloak admin   http://localhost:{args.keycloak_port}/admin/master/console/   kcadmin / (KEYCLOAK_ADMIN_PASSWORD in .env)")
    print(f"  Keycloak realm   http://localhost:{args.keycloak_port}/realms/tasksteams/account   alice / (TASKS_ALICE_PASSWORD in .env)")
    print(f"  Authentik        http://localhost:{args.authentik_port}/   akadmin / (AUTHENTIK_BOOTSTRAP_PASSWORD in .env)")
    print()
    print("Start the stack with:  docker compose up -d")
    return 0


if __name__ == "__main__":
    sys.exit(main())
