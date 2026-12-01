# syntax=docker/dockerfile:1

# One Dockerfile builds all four processes. The build argument SERVICE is the folder name under src/ (Gateway, TeamsService, ...).

# Stage 1: build with the SDK image (compiler and NuGet, about 1 GB). Only the published output moves on.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
ARG SERVICE
WORKDIR /src

# Restore first, on its own layer: it re-runs only when a project file or a pinned version changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Kit/Kit.csproj src/Kit/
COPY src/${SERVICE}/${SERVICE}.csproj src/${SERVICE}/
RUN dotnet restore src/${SERVICE}/${SERVICE}.csproj

COPY src/Kit/ src/Kit/
COPY src/${SERVICE}/ src/${SERVICE}/
RUN dotnet publish src/${SERVICE}/${SERVICE}.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Stage 2: the small ASP.NET runtime image (no SDK, no compiler).
FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
ARG SERVICE
WORKDIR /app
COPY --from=build /app/publish ./

# Listen on all interfaces inside the container; Compose decides what the host can reach.
# Urls is the key appsettings.json uses too, and an environment variable beats the file.
ENV Urls=http://0.0.0.0:8080 \
    DOTNET_EnableDiagnostics=0 \
    APP_DLL=${SERVICE}.dll
EXPOSE 8080

# The base image defines the unprivileged user "app" and sets APP_UID; never run a service as root.
USER $APP_UID
# exec replaces the shell, so dotnet is process 1 and receives the stop signal from Docker.
ENTRYPOINT ["sh", "-c", "exec dotnet $APP_DLL"]
