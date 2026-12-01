#!/usr/bin/env python3
"""Check the discovery document and the keys of the Tasks and Teams application. Standard library only.

  python scripts/check_discovery.py [base_url] [slug]

Open Authentik as "localhost": the issuer is built from the address of the request,
and the backends expect http://localhost:9000/application/o/tasks-teams/ (with the last slash).
Exit code 0 when every check passes.
"""
import json
import sys
import urllib.error
import urllib.request

BASE_URL = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:9000").rstrip("/")
SLUG = sys.argv[2] if len(sys.argv) > 2 else "tasks-teams"
ISSUER = f"{BASE_URL}/application/o/{SLUG}/"
WANTED_SCOPES = {"tasks:read", "tasks:write", "tasks:admin", "offline_access"}


def get_json(url):
    with urllib.request.urlopen(url, timeout=10) as response:
        return json.load(response)


def main():
    url = f"{ISSUER}.well-known/openid-configuration"
    print(f"Discovery URL: {url}")
    try:
        doc = get_json(url)
        keys = get_json(doc["jwks_uri"])["keys"]
    except (urllib.error.URLError, KeyError, ValueError) as err:  # no answer, 404 before the blueprint is applied, bad JSON
        print(f"FAIL discovery or keys could not be read: {err}")
        return 1
    checks = [
        (doc.get("issuer") == ISSUER, f"issuer is {ISSUER}", f"issuer is {doc.get('issuer')}, expected {ISSUER}"),
        (doc.get("id_token_signing_alg_values_supported") == ["RS256"], "id tokens are signed with RS256",
         f"signing algorithms are {doc.get('id_token_signing_alg_values_supported')}"),
        ("S256" in doc.get("code_challenge_methods_supported", []), "PKCE method S256 is offered",
         "S256 is not offered"),
        (WANTED_SCOPES <= set(doc.get("scopes_supported", [])), "scopes tasks:read tasks:write tasks:admin offline_access are offered",
         f"missing scopes: {sorted(WANTED_SCOPES - set(doc.get('scopes_supported', [])))}"),
        (any(key.get("kty") == "RSA" for key in keys), "the key list has an RSA key", "no RSA key in the key list"),
    ]
    for ok, good, bad in checks:
        print(f"OK   {good}" if ok else f"FAIL {bad}")
    failed = sum(1 for ok, _, _ in checks if not ok)
    print(f"{len(checks) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
