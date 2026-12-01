#!/usr/bin/env python3
"""Sign a fixture user in with Supabase Auth and check the token against the contract. Standard library only.

  python scripts/inspect_token.py --user bob

Prints the header and the claims the API relies on, then the parity checks. Exit code 0 means all passed.
"""
import argparse
import base64
import json
import os
import sys
import urllib.error
import urllib.request

import supabase_env as env

env.load()
API_URL = env.need("API_URL").rstrip("/")
PUBLISHABLE_KEY = env.need("PUBLISHABLE_KEY")
ISSUER = os.environ.get("TOKEN_ISSUER", f"{API_URL}/auth/v1")

# username -> (user id, password, role, scopes)
EXPECTED = {
    "alice": ("a11ce000-0000-4000-8000-000000000001", os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake"), "admin",
              {"tasks:read", "tasks:write", "tasks:admin"}),
    "bob": ("b0b00000-0000-4000-8000-000000000002", os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake"), "member",
            {"tasks:read", "tasks:write"}),
    "carol": ("ca401000-0000-4000-8000-000000000003", os.environ.get("SMOKE_CAROL_PASSWORD", "carol-local-fake"), "member",
              {"tasks:read", "tasks:write"}),
}


def sign_in(username, password):
    body = json.dumps({"email": f"{username}@tasksteams.test", "password": password}).encode()
    request = urllib.request.Request(
        f"{API_URL}/auth/v1/token?grant_type=password",
        data=body,
        method="POST",
        headers={"Content-Type": "application/json", "apikey": PUBLISHABLE_KEY},
    )
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return json.loads(response.read())["access_token"]
    except urllib.error.HTTPError as err:
        raise SystemExit(f"sign-in answered HTTP {err.code}: {err.read().decode('utf-8', errors='replace')[:200]}")


def decode(part):
    return json.loads(base64.urlsafe_b64decode(part + "=" * (-len(part) % 4)))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--user", choices=sorted(EXPECTED), default="alice")
    args = parser.parse_args()
    user_id, password, role, scopes = EXPECTED[args.user]
    header_part, payload_part, _signature = sign_in(args.user, password).split(".")
    header, claims = decode(header_part), decode(payload_part)
    print(f"alg {header.get('alg')}, kid {header.get('kid')}")
    for name in ("iss", "aud", "sub", "role", "roles", "scope", "exp"):
        print(f"{name:5} {claims.get(name)}")
    checks = [
        ("alg is asymmetric", header.get("alg") in ("ES256", "RS256")),
        ("iss is the configured issuer", claims.get("iss") == ISSUER),
        ("aud is authenticated", claims.get("aud") == "authenticated"),
        ("sub is the database user id", claims.get("sub") == user_id),
        ("postgres role is authenticated", claims.get("role") == "authenticated"),
        (f"roles is [{role}]", claims.get("roles") == [role]),
        ("scopes match the role", set(str(claims.get("scope", "")).split()) == scopes),
    ]
    failed = 0
    for label, passed in checks:
        failed += 0 if passed else 1
        print(("OK   " if passed else "FAIL ") + label)
    print("all parity checks passed" if not failed else f"{failed} parity check(s) failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
