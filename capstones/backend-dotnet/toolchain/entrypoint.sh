#!/bin/sh
# Entrypoint of the Code101 tools container.
#
# The chapters talk to Postgres, Keycloak and the API as localhost:<port> or 127.0.0.1:<port> (a token's issuer must match that
# text exactly). Inside a container that address is the container itself, so for every port in FORWARD_PORTS start a small
# forwarder: 127.0.0.1:<port> (and [::1]) inside the container -> <port> on the machine that runs Docker, where the stacks publish
# their ports. After this, `localhost:5432`, `localhost:8180` and `localhost:8000` mean the same thing as on your computer.
set -eu

gateway="$(getent ahostsv4 host.docker.internal | head -n 1 | cut -d ' ' -f 1 || true)"
if [ -n "${gateway}" ]; then
  for port in ${FORWARD_PORTS:-}; do
    socat "TCP-LISTEN:${port},bind=127.0.0.1,fork,reuseaddr" "TCP:${gateway}:${port}" &
    socat "TCP6-LISTEN:${port},bind=[::1],ipv6only=1,fork,reuseaddr" "TCP:${gateway}:${port}" 2>/dev/null &
  done
fi

exec "$@"
