#!/usr/bin/env bash
# Exercise rung 1: solution. Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
set -euo pipefail

BASE_URL="${1:-http://localhost:8180}"
REALM="${2:-tasksteams}"

DISCOVERY_URL="$BASE_URL/realms/$REALM/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

ISSUER="$(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
JWKS_URI="$(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
echo "issuer:   $ISSUER"
echo "jwks_uri: $JWKS_URI"

EXPECTED_ISSUER="$BASE_URL/realms/$REALM"
if [ "$ISSUER" != "$EXPECTED_ISSUER" ]; then
    echo "FAIL issuer (expected $EXPECTED_ISSUER)"
    exit 1
fi
echo "OK issuer matches"

if ! printf '%s' "$DOC" | grep -q '"S256"'; then
    echo "FAIL PKCE S256 is not offered"
    exit 1
fi
echo "OK PKCE S256 is offered"

JWKS="$(curl -fsS --max-time 10 "$JWKS_URI")"
if ! printf '%s' "$JWKS" | grep -q '"kty" *: *"RSA"'; then
    echo "FAIL no RSA key"
    exit 1
fi
echo "OK jwks has at least one RSA key"
