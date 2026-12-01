#!/usr/bin/env python3
"""Show what is inside an Authentik access token and compare it with what the backends expect.
Standard library only.

  python scripts/inspect_token.py --user alice        get a token with the smoke grant, then inspect it
  python scripts/inspect_token.py --token <jwt>       inspect a token you already have
  python scripts/inspect_token.py --token-file t.txt  the same, read from a file

The token is decoded, NOT verified. Never make a decision from a token you did not verify:
the backends verify the signature, this script only reads.
Exit code 1 when a parity check fails.
"""
import argparse
import base64
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

UUID_PATTERN = re.compile(r"^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")


def load_env_file():
    """Read KEY=VALUE lines of ../.env into os.environ; real environment variables win."""
    env_file = Path(__file__).resolve().parent.parent / ".env"
    if env_file.is_file():
        for line in env_file.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                key, _, value = line.partition("=")
                os.environ.setdefault(key.strip(), value.strip())


def request_json(url, form=None):
    data = urllib.parse.urlencode(form).encode() if form is not None else None
    request = urllib.request.Request(url, data=data, headers={"Accept": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return response.status, json.load(response)
    except urllib.error.HTTPError as err:  # the server answered with an error status
        text = err.read().decode("utf-8", errors="replace")
        try:
            return err.code, json.loads(text)
        except ValueError:
            return err.code, {"raw": text[:300]}


def decode_part(token, index):
    part = token.split(".")[index]
    return json.loads(base64.urlsafe_b64decode(part + "=" * (-len(part) % 4)))


def get_token(base_url, client_id, user):
    password = os.environ.get(f"SMOKE_{user.upper()}_APP_PASSWORD", "")
    if not password:
        sys.exit(f"no SMOKE_{user.upper()}_APP_PASSWORD in .env: run scripts/make_env.py and restart the stack")
    status, body = request_json(f"{base_url}/application/o/token/", {
        "grant_type": "client_credentials",
        "client_id": client_id,
        "username": user,
        "password": password,
        "scope": "openid profile email tasks:read tasks:write tasks:admin",
    })
    if status != 200:
        sys.exit(f"token endpoint answered {status}: {json.dumps(body)[:300]}")
    return body["access_token"]


def parity_checks(claims, header, issuer, jwks):
    audience = claims.get("aud") if isinstance(claims.get("aud"), list) else [claims.get("aud")]
    access = claims.get("realm_access")
    roles = access.get("roles", []) if isinstance(access, dict) else []
    kids = {key.get("kid") for key in jwks}
    return [
        ("iss equals the issuer of the discovery document", claims.get("iss") == issuer, claims.get("iss")),
        ("aud contains tasks-api", "tasks-api" in audience, claims.get("aud")),
        ("sub is a UUID", bool(UUID_PATTERN.match(str(claims.get("sub", "")))), claims.get("sub")),
        ("scope has tasks:read and tasks:write", {"tasks:read", "tasks:write"} <= set(str(claims.get("scope", "")).split()),
         claims.get("scope")),
        ("realm_access.roles holds admin or member", bool(roles) and set(roles) <= {"admin", "member"}, roles),
        ("roles equals realm_access.roles", claims.get("roles") == roles, claims.get("roles")),
        ("preferred_username is present", bool(claims.get("preferred_username")), claims.get("preferred_username")),
        ("email is present", bool(claims.get("email")), claims.get("email")),
        ("exp minus iat is 300 seconds, give or take one", 299 <= claims.get("exp", 0) - claims.get("iat", 0) <= 301,
         claims.get("exp", 0) - claims.get("iat", 0)),
        ("header alg is RS256", header.get("alg") == "RS256", header.get("alg")),
        ("header kid is in the JWKS", header.get("kid") in kids, header.get("kid")),
    ]


def main():
    load_env_file()
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--user", choices=["alice", "bob"], help="get a token for this fixture user")
    source.add_argument("--token", help="a JWT to inspect")
    source.add_argument("--token-file", help="a file that holds a JWT")
    args = parser.parse_args()

    base_url = os.environ.get("AUTHENTIK_URL", "http://localhost:9000").rstrip("/")
    slug = os.environ.get("AUTHENTIK_SLUG", "tasks-teams")
    client_id = os.environ.get("AUTHENTIK_CLIENT_ID", "tasks-clients")
    status, doc = request_json(f"{base_url}/application/o/{slug}/.well-known/openid-configuration")
    if status != 200:
        sys.exit(f"discovery answered {status}: is the stack up and the blueprint applied?")
    status, key_set = request_json(doc["jwks_uri"])
    jwks = key_set.get("keys", []) if status == 200 else []
    print(f"issuer   {doc['issuer']}")
    print(f"jwks_uri {doc['jwks_uri']}")

    if args.user:
        token = get_token(base_url, client_id, args.user)
    elif args.token:
        token = args.token.strip()
    else:
        token = Path(args.token_file).read_text(encoding="utf-8").strip()
    header, claims = decode_part(token, 0), decode_part(token, 1)
    print(f"header   {json.dumps(header, sort_keys=True)}")
    print("claims")
    for name in sorted(claims):
        print(f"  {name:<20} {json.dumps(claims[name])}")

    failed = 0
    for label, ok, value in parity_checks(claims, header, doc["issuer"], jwks):
        print(f"{'OK  ' if ok else 'FAIL'} {label}: {json.dumps(value)}")
        failed += 0 if ok else 1
    print("all parity checks passed" if failed == 0 else f"{failed} parity check(s) FAILED")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
