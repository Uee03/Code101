"""Exercise 4: why Angular needs strictDiscoveryDocumentValidation: false with Authentik (no Docker needed).

angular-oauth2-oidc, with strict validation on, refuses a discovery document when an endpoint URL does not
start with the issuer. Finish the two functions and read the output.
Run it:  python discovery_rules.py
"""
KEYCLOAK = {
    "issuer": "http://localhost:8180/realms/tasksteams",
    "authorization_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/auth",
    "token_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token",
    "end_session_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/logout",
    "jwks_uri": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs",
}

AUTHENTIK = {
    "issuer": "http://localhost:9000/application/o/tasks-teams/",
    "authorization_endpoint": "http://localhost:9000/application/o/authorize/",
    "token_endpoint": "http://localhost:9000/application/o/token/",
    "end_session_endpoint": "http://localhost:9000/application/o/tasks-teams/end-session/",
    "jwks_uri": "http://localhost:9000/application/o/tasks-teams/jwks/",
}


def discovery_url(issuer):
    """Return the address of the discovery document: the issuer, a slash only when it is missing, then .well-known/openid-configuration."""
    # TODO 1: the Authentik issuer already ends with a slash, the Keycloak one does not.
    return ""


def outside_issuer(doc):
    """Return the names of the endpoints (every key except issuer) whose URL does not start with the issuer, in dictionary order."""
    # TODO 2: compare doc[name] with doc["issuer"] using startswith.
    return []


for name, doc in [("keycloak", KEYCLOAK), ("authentik", AUTHENTIK)]:
    print(f"{name} discovery URL: {discovery_url(doc['issuer'])}")
    print(f"{name} outside the issuer: {outside_issuer(doc)}")
