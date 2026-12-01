#!/usr/bin/env python3
"""Platform conformance with Supabase Auth as the token issuer. Standard library only.

  python scripts/conformance_supabase.py --identity-only   Auth keys and two tokens
  python scripts/conformance_supabase.py --infra-only      the above and Postgres on port 54322
  python scripts/conformance_supabase.py                   the above, then the 14 API checks against BASE_URL

The 14 API checks are the platform's own functions from scripts/conformance.py (an unchanged copy in this folder).
Only the four identity and infrastructure checks and the way a token is obtained are different.
Exit code 0 means all passed.

With tokens from Keycloak or Authentik (AUTH_MODE=oidc) use the platform script itself, pointed at the Supabase database:
  POSTGRES_PORT=54322 python scripts/conformance.py          (PowerShell: $env:POSTGRES_PORT = "54322")
"""
import argparse
import os
import sys

import supabase_env as env

env.load()
os.environ.setdefault("POSTGRES_PORT", "54322")  # the platform script reads its settings when it is imported

import conformance as base  # noqa: E402  (after the environment is ready)

API_URL = env.need("API_URL").rstrip("/")
PUBLISHABLE_KEY = env.need("PUBLISHABLE_KEY")
ISSUER = os.environ.get("TOKEN_ISSUER", f"{API_URL}/auth/v1")
PASSWORDS = {
    "alice": os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake"),
    "bob": os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake"),
}


def token_for(username):
    """Password grant against Supabase Auth; the platform helpers call this function by name."""
    if username not in base.tokens:
        res = base.call(
            "POST",
            f"{API_URL}/auth/v1/token?grant_type=password",
            body={"email": f"{username}@tasksteams.test", "password": PASSWORDS[username]},
            headers={"apikey": PUBLISHABLE_KEY},
        )
        assert res.status == 200, f"token endpoint answered {res.status}: {res.text[:200]}"
        base.tokens[username] = res.json["access_token"]
    return base.tokens[username]


def check_keys():
    res = base.call("GET", f"{API_URL}/auth/v1/.well-known/jwks.json", headers={"apikey": PUBLISHABLE_KEY})
    base.expect(res, 200)
    keys = res.json.get("keys", [])
    algorithms = {key.get("alg") for key in keys}
    assert keys and algorithms <= {"ES256", "RS256"}, f"expected asymmetric public keys, got {sorted(map(str, algorithms))}: is auth.signing_keys_path set?"
    return f"{len(keys)} public key(s): {', '.join(sorted(algorithms))}"


def check_alice_token():
    claims = base.claims_of(token_for("alice"))
    assert claims["iss"] == ISSUER, f"iss is {claims['iss']}, expected {ISSUER}"
    audience = claims["aud"] if isinstance(claims["aud"], list) else [claims["aud"]]
    assert "authenticated" in audience, f"aud is {claims['aud']}"
    assert claims["sub"] == base.ALICE_ID, f"sub is {claims['sub']}"
    assert claims["role"] == "authenticated", f"postgres role claim is {claims['role']}"
    assert "admin" in claims["roles"], f"roles are {claims['roles']}"
    assert {"tasks:read", "tasks:write", "tasks:admin"} <= set(claims["scope"].split()), "scopes missing"
    return "iss, aud authenticated, sub, role admin, three scopes"


def check_bob_token():
    claims = base.claims_of(token_for("bob"))
    assert claims["roles"] == ["member"], f"roles are {claims['roles']}"
    return "role member only"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--identity-only", action="store_true", help="only the Auth keys and the two tokens")
    parser.add_argument("--infra-only", action="store_true", help="skip the API checks (no API needed)")
    args = parser.parse_args()
    base.token_for = token_for  # the platform's api() helper looks token_for up by name when it is called
    checks = [
        ("supabase auth keys", check_keys),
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
