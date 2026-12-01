"""Exercise 6: claim parity after a migration, as plain Python (no Docker needed).

Solution. Run it:  python parity_checklist.py
"""
KEYCLOAK_USERS = [
    {"id": "a11ce000-0000-4000-8000-000000000001", "username": "alice", "email": "alice@tasksteams.test", "realmRoles": ["admin"]},
    {"id": "b0b00000-0000-4000-8000-000000000002", "username": "bob", "email": "bob@tasksteams.test", "realmRoles": ["member"]},
    {"id": "ca401000-0000-4000-8000-000000000003", "username": "carol", "email": "carol@tasksteams.test", "realmRoles": ["member"]},
]

AUTHENTIK_CLAIMS = {
    "alice": {"sub": "a11ce000-0000-4000-8000-000000000001", "preferred_username": "alice",
              "email": "alice@tasksteams.test", "realm_access": {"roles": ["admin"]}},
    "bob": {"sub": "b0b00000-0000-4000-8000-000000000002", "preferred_username": "bob",
            "email": "bob@tasksteams.test", "realm_access": {"roles": ["admin", "member"]}},
    "carol": {"sub": "7d2d0e0c-1111-4222-8333-444455556666", "preferred_username": "carol",
              "email": "carol@tasksteams.test", "realm_access": {"roles": ["member"]}},
}


def differences(user, claims):
    """Return a list of text lines, one for each difference between the Keycloak user and the Authentik claims."""
    found = []
    if claims["sub"] != user["id"]:
        found.append(f"sub keycloak={user['id']} authentik={claims['sub']}")
    keycloak_roles = sorted(user["realmRoles"])
    authentik_roles = sorted(claims["realm_access"]["roles"])
    if keycloak_roles != authentik_roles:
        found.append(f"roles keycloak={keycloak_roles} authentik={authentik_roles}")
    return found


for user in KEYCLOAK_USERS:
    found = differences(user, AUTHENTIK_CLAIMS[user["username"]])
    print(f"{user['username']} OK" if not found else f"{user['username']} DIFF " + "; ".join(found))
