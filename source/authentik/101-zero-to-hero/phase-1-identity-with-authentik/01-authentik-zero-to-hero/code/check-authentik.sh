#!/usr/bin/env bash
# Fetches the OpenID discovery document of an authentik application and prints two values.
# Run: bash check-authentik.sh   (optional arguments: base URL, application slug)
set -euo pipefail

BASE_URL="${1:-http://localhost:9000}"
SLUG="${2:-tasks-teams}"

DISCOVERY_URL="$BASE_URL/application/o/$SLUG/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

echo "issuer:   $(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
echo "jwks_uri: $(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
