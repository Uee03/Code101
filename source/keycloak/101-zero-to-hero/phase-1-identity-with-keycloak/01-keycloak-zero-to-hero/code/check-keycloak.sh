#!/usr/bin/env bash
# Fetches the OpenID discovery document of a Keycloak realm and prints two values.
# Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
set -euo pipefail

BASE_URL="${1:-http://localhost:8180}"
REALM="${2:-tasksteams}"

DISCOVERY_URL="$BASE_URL/realms/$REALM/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

echo "issuer:   $(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
echo "jwks_uri: $(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
