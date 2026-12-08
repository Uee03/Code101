# Tools container for the backend-go capstone: the Go toolchain plus Python, curl and git, so the only thing
# you need to install on your computer is Docker. Build and run:
#   docker compose -f toolchain/compose.toolchain.yaml up -d --build
#   docker compose -f toolchain/compose.toolchain.yaml exec -w /work/source/<phase>/<chapter>/code tools go test ./...
FROM golang:1.27.4-trixie

RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 curl git socat ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY entrypoint.sh /usr/local/bin/code101-entrypoint
RUN chmod +x /usr/local/bin/code101-entrypoint

ENV GOMODCACHE=/cache/go-mod \
    GOCACHE=/cache/go-build \
    GOTOOLCHAIN=local \
    CGO_ENABLED=0

WORKDIR /work
ENTRYPOINT ["/usr/local/bin/code101-entrypoint"]
CMD ["sleep", "infinity"]
