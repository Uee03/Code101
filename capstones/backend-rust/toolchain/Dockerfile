# Tools container for the backend-rust capstone: the Rust toolchain plus a C linker, Python, curl and git, so the only thing
# you need to install on your computer is Docker. Build and run:
#   docker compose -f toolchain/compose.toolchain.yaml up -d --build
#   docker compose -f toolchain/compose.toolchain.yaml exec -w /work/source/<phase>/<chapter>/code tools cargo test
FROM rust:1.100.0-slim-trixie

RUN apt-get update \
    && apt-get install -y --no-install-recommends build-essential pkg-config libssl-dev python3 curl git socat ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY entrypoint.sh /usr/local/bin/code101-entrypoint
RUN chmod +x /usr/local/bin/code101-entrypoint

ENV CARGO_HOME=/cache/cargo \
    CARGO_TERM_COLOR=never

WORKDIR /work
ENTRYPOINT ["/usr/local/bin/code101-entrypoint"]
CMD ["sleep", "infinity"]
