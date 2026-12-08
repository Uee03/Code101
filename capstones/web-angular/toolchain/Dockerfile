# Tools container for the web-angular capstone: Node.js with npm plus Python, curl and git, so the only thing you need to
# install on your computer is Docker. The Angular CLI is not installed globally; the chapters run it through npx. Build and run:
#   docker compose -f toolchain/compose.toolchain.yaml up -d --build
#   docker compose -f toolchain/compose.toolchain.yaml exec -w /work/source/<phase>/<chapter>/code tools npm run build
FROM node:26.13.1-trixie-slim

RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 curl git socat ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY entrypoint.sh /usr/local/bin/code101-entrypoint
RUN chmod +x /usr/local/bin/code101-entrypoint

ENV CI=1 \
    NG_CLI_ANALYTICS=false \
    npm_config_cache=/cache/npm \
    npm_config_update_notifier=false

WORKDIR /work
ENTRYPOINT ["/usr/local/bin/code101-entrypoint"]
CMD ["sleep", "infinity"]
