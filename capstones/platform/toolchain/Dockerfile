# Tools container for the platform capstone: Python plus curl and git (the git primer needs git), so the only thing you need to
# install on your computer is Docker. Build and run:
#   docker compose -f toolchain/compose.toolchain.yaml up -d --build
#   docker compose -f toolchain/compose.toolchain.yaml exec -w /work/source/<phase>/<chapter>/code tools python scripts/conformance.py --infra-only
FROM python:3.14.10-slim-trixie

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl git socat ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && ln -s /usr/local/bin/python /usr/local/bin/python3 || true

COPY entrypoint.sh /usr/local/bin/code101-entrypoint
RUN chmod +x /usr/local/bin/code101-entrypoint

ENV PYTHONUNBUFFERED=1 \
    PIP_CACHE_DIR=/cache/pip \
    PIP_DISABLE_PIP_VERSION_CHECK=1 \
    GIT_CONFIG_GLOBAL=/tmp/gitconfig

WORKDIR /work
ENTRYPOINT ["/usr/local/bin/code101-entrypoint"]
CMD ["sleep", "infinity"]
