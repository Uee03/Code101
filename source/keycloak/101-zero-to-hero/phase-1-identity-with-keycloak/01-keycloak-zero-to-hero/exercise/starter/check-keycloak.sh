#!/usr/bin/env bash
# Exercise rung 1: finish the three checks marked TODO.
# Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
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

# TODO 1: build the issuer you expect: "$BASE_URL/realms/$REALM" (NO trailing slash, unlike authentik).
# If $ISSUER is different, print "FAIL issuer" and stop with: exit 1
# Otherwise print "OK issuer matches".

# TODO 2: look in $DOC for the text "S256" with grep.
# If it is missing, print "FAIL PKCE S256 is not offered" and stop with: exit 1
# Otherwise print "OK PKCE S256 is offered".

# TODO 3: download $JWKS_URI with curl. The JSON has a list called keys.
# If the text "kty":"RSA" is missing, print "FAIL no RSA key" and stop with: exit 1
# Otherwise print "OK jwks has at least one RSA key".
