#!/usr/bin/env python3
"""Platform conformance with Authentik as the identity provider. Standard library only.

  python scripts/conformance_authentik.py --identity-only   discovery and two tokens (Authentik only)
  python scripts/conformance_authentik.py --infra-only      the above and Postgres (the platform database)
  python scripts/conformance_authentik.py                   the above, then the 14 API checks against BASE_URL

The 14 API checks are the platform's own functions from scripts/conformance.py (an unchanged copy in this folder).
Only the identity checks and the way a token is obtained are different. Exit code 0 means all passed.
"""
import argparse
import os
import sys
from pathlib import Path

import conformance as base


def load_env_file():
    """Read KEY=VALUE lines of ../.env into os.environ; real environment variables win."""
    env_file = Path(__file__).resolve().parent.parent / ".env"
    if not env_file.is_file():
        return
    for line in env_file.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            os.environ.setdefault(key.strip(), value.strip())


load_env_file()
AUTHENTIK_URL = os.environ.get("AUTHENTIK_URL", "http://localhost:9000").rstrip("/")
SLUG = os.environ.get("AUTHENTIK_SLUG", "tasks-teams")
CLIENT_ID = os.environ.get("AUTHENTIK_CLIENT_ID", "tasks-clients")
ISSUER = os.environ.get("AUTHENTIK_ISSUER", f"{AUTHENTIK_URL}/application/o/{SLUG}/")
APP_PASSWORDS = {
    "alice": os.environ.get("SMOKE_ALICE_APP_PASSWORD", ""),
    "bob": os.environ.get("SMOKE_BOB_APP_PASSWORD", ""),
}
SCOPES = "openid profile email tasks:read tasks:write tasks:admin"


def token_for(username):
    """Machine-to-machine grant: client_credentials with the user's name and app password."""
    if username not in base.tokens:
        password = APP_PASSWORDS.get(username, "")
        assert password, f"no app password for {username}: run scripts/make_env.py and restart the stack"
        res = base.call("POST", f"{AUTHENTIK_URL}/application/o/token/", form={
            "grant_type": "client_credentials",
            "client_id": CLIENT_ID,
            "username": username,
            "password": password,
            "scope": SCOPES,
        })
        assert res.status == 200, f"token endpoint answered {res.status}: {res.text[:200]}"
        base.tokens[username] = res.json["access_token"]
    return base.tokens[username]


def check_discovery():
    res = base.call("GET", f"{AUTHENTIK_URL}/application/o/{SLUG}/.well-known/openid-configuration")
    base.expect(res, 200)
    doc = res.json
    assert doc["issuer"] == ISSUER, f"issuer is {doc['issuer']}, expected {ISSUER}"
    assert "S256" in doc["code_challenge_methods_supported"], "PKCE S256 is not offered"
    return "issuer matches, PKCE S256 offered"


def check_alice_token():
    claims = base.claims_of(token_for("alice"))
    assert claims["iss"] == ISSUER, f"iss is {claims['iss']}"
    audience = claims["aud"] if isinstance(claims["aud"], list) else [claims["aud"]]  # aud may be a string or a list
    assert "tasks-api" in audience, f"aud is {claims['aud']}"
    assert claims["sub"] == base.ALICE_ID, f"sub is {claims['sub']}"
    assert "admin" in claims["realm_access"]["roles"], "role admin missing"
    assert {"tasks:read", "tasks:write", "tasks:admin"} <= set(claims["scope"].split()), "scopes missing"
    return "iss, aud tasks-api, sub, role admin, three scopes"


def check_bob_token():
    roles = base.claims_of(token_for("bob"))["realm_access"]["roles"]
    assert "member" in roles and "admin" not in roles, f"roles are {roles}"
    return "role member only"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--identity-only", action="store_true", help="only discovery and the two tokens")
    parser.add_argument("--infra-only", action="store_true", help="skip the API checks (no backend needed)")
    args = parser.parse_args()
    base.token_for = token_for  # the platform's api() helper looks token_for up by name when it is called
    checks = [
        ("authentik discovery", check_discovery),
        ("token for alice", check_alice_token),
        ("token for bob", check_bob_token),
    ]
    if not args.identity_only:
        checks.append(("postgres reachable", base.check_postgres))
    if not args.identity_only and not args.infra_only:
        checks += [
            ("health", base.check_health),
            ("me", base.check_me),
            ("create team", base.check_create_team),
            ("create project", base.check_create_project),
            ("create task with Idempotency-Key", base.check_create_task_idempotent),
            ("get task with ETag", base.check_get_task_etag),
            ("update with If-Match", base.check_update_if_match),
            ("stale If-Match gives 412", base.check_stale_if_match),
            ("cursor pagination", base.check_cursor_pagination),
            ("401 without token", base.check_no_token),
            ("403 for member on admin route", base.check_member_forbidden),
            ("problem details shape", base.check_problem_shape),
            ("audit log", base.check_audit_log),
            ("cleanup", base.check_cleanup),
        ]
    results = [base.run(name, check) for name, check in checks]
    print(f"{sum(results)} passed, {len(results) - sum(results)} failed")
    return 0 if all(results) else 1


if __name__ == "__main__":
    sys.exit(main())
