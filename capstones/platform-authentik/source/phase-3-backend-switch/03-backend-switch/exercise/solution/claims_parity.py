"""Exercise 3: claim parity between Keycloak and Authentik, as plain Python (no Docker needed).

Solution. Run it:  python claims_parity.py
"""
REQUIRED = ["iss", "aud", "sub", "scope", "preferred_username", "email", "realm_access"]

KEYCLOAK_TOKEN = {
    "iss": "http://localhost:8180/realms/tasksteams",
    "aud": "tasks-api",
    "sub": "b0b00000-0000-4000-8000-000000000002",
    "scope": "openid email profile tasks:read tasks:write tasks:admin",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
    "realm_access": {"roles": ["member"]},
}

# What Authentik would send if the scope mapping of chapter 02 were NOT assigned to the provider.
AUTHENTIK_WITHOUT_MAPPING = {
    "iss": "http://localhost:9000/application/o/tasks-teams/",
    "aud": "tasks-clients",
    "sub": "6cd4be9e0b1b5a2f6d3a",
    "scope": "openid profile email tasks:read tasks:write",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
}


def missing_claims(claims):
    """Return the names from REQUIRED that are not keys of claims, in the order of REQUIRED."""
    return [name for name in REQUIRED if name not in claims]


def audience_list(claims):
    """aud may be a string or a list; return a list."""
    audience = claims["aud"]
    return audience if isinstance(audience, list) else [audience]


for name, token in [("keycloak", KEYCLOAK_TOKEN), ("authentik without mapping", AUTHENTIK_WITHOUT_MAPPING)]:
    print(f"{name}: missing={missing_claims(token)} aud has tasks-api={'tasks-api' in audience_list(token)}")
print("Question: which single scope mapping of chapter 02 repairs the second token, and on which scope name does it hang?")
print("Answer: Tasks claims (scope openid), on the scope name openid.")
