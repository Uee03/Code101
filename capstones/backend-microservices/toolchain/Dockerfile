# Tools container for the backend-microservices capstone: the .NET SDK plus Python, curl and git, so the only thing
# you need to install on your computer is Docker. Build and run:
#   docker compose -f toolchain/compose.toolchain.yaml up -d --build
#   docker compose -f toolchain/compose.toolchain.yaml exec -w /work/source/<phase>/<chapter>/code tools dotnet test
FROM mcr.microsoft.com/dotnet/sdk:11.0.100

RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 curl git socat ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY entrypoint.sh /usr/local/bin/code101-entrypoint
RUN chmod +x /usr/local/bin/code101-entrypoint

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    NUGET_PACKAGES=/cache/nuget

WORKDIR /work
ENTRYPOINT ["/usr/local/bin/code101-entrypoint"]
CMD ["sleep", "infinity"]
