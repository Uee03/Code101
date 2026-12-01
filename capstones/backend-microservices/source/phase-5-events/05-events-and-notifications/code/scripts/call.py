#!/usr/bin/env python3
"""Call the API through the gateway with a real Keycloak access token. Standard library only.

  python scripts/call.py --as alice GET /v1/teams
  python scripts/call.py --as alice POST /v1/teams --body-file requests/new-team.json --key demo-key-0001
  python scripts/call.py --as alice PATCH /v1/teams/<id> --body-file requests/rename-team.json --if-match 1
  python scripts/call.py --token <access token> GET /v1/me

--as signs in as a test user of the realm with the smoke client (password grant: for the fake local users only, never for an app).
--if-match N sends If-Match: "N" and --if-none-match N sends If-None-Match: "N".
Exit code 0 for a status below 400, 1 otherwise.
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request

BASE_URL = os.environ.get("BASE_URL", "http://127.0.0.1:8000").rstrip("/")
KEYCLOAK_URL = os.environ.get("KEYCLOAK_URL", "http://127.0.0.1:8180")
PASSWORDS = {"alice": "alice-local-fake", "bob": "bob-local-fake", "carol": "carol-local-fake"}
SHOWN = ("Content-Type", "ETag", "Location", "Idempotent-Replayed", "RateLimit-Remaining", "X-Correlation-Id", "X-Saga-Id", "Retry-After")


def token_for(username):
    form = urllib.parse.urlencode({
        "grant_type": "password",
        "client_id": "tasks-smoke",
        "username": username,
        "password": PASSWORDS[username],
        "scope": "openid tasks:read tasks:write tasks:admin",
    }).encode()
    url = f"{KEYCLOAK_URL}/realms/tasksteams/protocol/openid-connect/token"
    request = urllib.request.Request(url, data=form, headers={"Content-Type": "application/x-www-form-urlencoded"})
    with urllib.request.urlopen(request, timeout=15) as response:
        return json.load(response)["access_token"]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("method")
    parser.add_argument("path")
    parser.add_argument("--as", dest="user", choices=sorted(PASSWORDS), help="test user: alice (admin), bob or carol")
    parser.add_argument("--token", help="an access token to send as it is")
    parser.add_argument("--body", help="request body as a JSON string")
    parser.add_argument("--body-file", help="request body from a file")
    parser.add_argument("--if-match", help="version number to send as If-Match")
    parser.add_argument("--if-none-match", help="version number to send as If-None-Match")
    parser.add_argument("--key", help="value for the Idempotency-Key header")
    parser.add_argument("-H", "--header", action="append", default=[], help='extra header, for example "X-Correlation-Id: demo-1"')
    args = parser.parse_args()

    headers = {"Accept": "application/json"}
    token = args.token or (token_for(args.user) if args.user else None)
    if token:
        headers["Authorization"] = f"Bearer {token}"
    if args.if_match:
        headers["If-Match"] = f'"{args.if_match}"'
    if args.if_none_match:
        headers["If-None-Match"] = f'"{args.if_none_match}"'
    if args.key:
        headers["Idempotency-Key"] = args.key
    for line in args.header:
        name, _, value = line.partition(":")
        headers[name.strip()] = value.strip()
    text = args.body
    if args.body_file:
        with open(args.body_file, encoding="utf-8") as handle:
            text = handle.read()
    data = None
    if text is not None:
        data = text.encode("utf-8")
        headers.setdefault("Content-Type", "application/json")

    request = urllib.request.Request(BASE_URL + args.path, data=data, headers=headers, method=args.method.upper())
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            status, reason, received, raw = response.status, response.reason, response.headers, response.read()
    except urllib.error.HTTPError as err:  # 4xx and 5xx arrive here
        status, reason, received, raw = err.code, err.reason, err.headers, err.read()

    print(f"HTTP {status} {reason}")
    for name in SHOWN:
        value = received.get(name)
        if value:
            print(f"{name}: {value}")
    body = raw.decode("utf-8", errors="replace")
    if body:
        try:
            print(json.dumps(json.loads(body), indent=2))
        except ValueError:
            print(body)
    return 0 if status < 400 else 1


if __name__ == "__main__":
    sys.exit(main())
