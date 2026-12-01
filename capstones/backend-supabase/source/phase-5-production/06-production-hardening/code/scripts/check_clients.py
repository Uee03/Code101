#!/usr/bin/env python3
"""Check that the client configuration files in clients/ point at this backend. Standard library only.

  python scripts/check_clients.py
  python scripts/check_clients.py --api https://<ref>.supabase.co/functions/v1/api --issuer http://localhost:8180/realms/tasksteams

Exit code 0 means every setting is as expected.
"""
import argparse
import sys
from pathlib import Path

CLIENTS = Path(__file__).resolve().parent.parent / "clients"


def rules(api, issuer):
    emulator = api.replace("localhost", "10.0.2.2")  # the Android emulator reaches the host as 10.0.2.2
    return [
        ("angular/environment.ts", f"apiBaseUrl: '{api}'"),
        ("angular/environment.ts", f"issuer: '{issuer}'"),
        ("react/.env.example", f"VITE_API_BASE_URL={api}"),
        ("react/.env.example", f"VITE_OIDC_AUTHORITY={issuer}"),
        ("flutter/dev.json", f'"API_BASE_URL": "{emulator}"'),
        ("flutter/dev.json", f'"OIDC_ISSUER": "{issuer}"'),
        ("flutter/usb.json", f'"API_BASE_URL": "{api}"'),
        ("flutter/usb.json", f'"OIDC_ISSUER": "{issuer}"'),
        ("desktop/set-env.sh", f'export TASKS_API_BASE="{api}"'),
        ("desktop/set-env.sh", f'export API_BASE_URL="{api}"'),
        ("desktop/set-env.ps1", f'$env:TASKS_API_BASE = "{api}"'),
        ("desktop/set-env.ps1", f'$env:API_BASE_URL = "{api}"'),
    ]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--api", default="http://localhost:8000", help="the API base URL the clients must use")
    parser.add_argument("--issuer", default="http://localhost:8180/realms/tasksteams", help="the token issuer the clients sign in with")
    args = parser.parse_args()
    failed = 0
    for name, expected in rules(args.api.rstrip("/"), args.issuer):
        path = CLIENTS / name
        passed = path.is_file() and expected in path.read_text(encoding="utf-8")
        failed += 0 if passed else 1
        print(("OK   " if passed else "FAIL ") + f"{name} has {expected}")
    total = len(rules(args.api, args.issuer))
    print(f"{total - failed} passed, {failed} failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
