# Docker and Compose cheat sheet

> **Written for:** Docker Engine/CLI 29.9.3, Docker Desktop 4.99.0, Compose v5.7.0 (WSL2 Ubuntu-26.04 on the author's Windows 11). Images used: `postgres:17-alpine`, `golang:1.27.4-alpine3.24`, `gcr.io/distroless/static-debian13:nonroot`. Official docs: [docs.docker.com](https://docs.docker.com/), [CLI reference](https://docs.docker.com/reference/cli/docker/), [Dockerfile reference](https://docs.docker.com/reference/dockerfile/), [Compose file reference](https://docs.docker.com/reference/compose-file/).

## Commands

| I want to | Command |
|-----------|---------|
| Check the engine is running | `docker info` |
| Run once and clean up | `docker run --rm hello-world` |
| Run in the background, named, published | `docker run -d --name web -p 8080:80 nginx` |
| Interactive shell | `docker run -it --rm alpine sh` |
| List containers / all | `docker ps` / `docker ps -a` |
| Logs (last lines) | `docker logs --tail 20 web` |
| Stop / remove a container | `docker stop web`, `docker rm web` |
| Look inside metadata | `docker inspect --format '{{.State.Status}}' web` |
| Build an image | `docker build -t app:1 .` (`-f Dockerfile.dev`, `--progress=plain`) |
| List / remove images | `docker image ls`, `docker image rm app:1` |
| Volumes | `docker volume create data`, `docker volume rm data` |
| Resource use | `docker stats --no-stream` |
| Scan an image | `docker scout cves app:1` |
| Multi-platform, registry copy | `docker buildx build ...`, `docker buildx imagetools inspect <image>` |

## Compose commands

| I want to | Command |
|-----------|---------|
| Validate the file | `docker compose config --quiet` |
| Start and wait until healthy | `docker compose -p myproj up -d --wait` |
| Status | `docker compose -p myproj ps` |
| Run a command in a service | `docker compose -p myproj exec db psql -U learner -d code101` (add `-T` in scripts) |
| Copy a file out | `docker compose -p myproj cp db:/tmp/dump.sql .` |
| Which host port? | `docker compose -p myproj port api 8000` |
| Optional services | `docker compose --profile tools up -d` |
| Stop and delete containers **and volumes** | `docker compose -p myproj down -v --remove-orphans` |

## Dockerfile

```dockerfile
FROM golang:1.27.4-alpine3.24 AS build          # stage 1: has the compiler
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download                              # cached until dependencies change
COPY . .
RUN CGO_ENABLED=0 go build -trimpath -o /out/app .

FROM gcr.io/distroless/static-debian13:nonroot   # stage 2: tiny, non-root
COPY --from=build /out/app /app
USER nonroot
ENTRYPOINT ["/app"]
```

Add a `.dockerignore` (`.git`, `.env`, `node_modules`) so the build context stays small and secrets stay out. Pin tags; never put secrets in `ENV`, `ARG` or image layers.

## Compose file

```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_PASSWORD_FILE: /run/secrets/db_password
    secrets: [db_password]
    ports: ["127.0.0.1:5432:5432"]       # loopback only
    volumes: [dbdata:/var/lib/postgresql/data]
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U $${POSTGRES_USER:-postgres}"]
      interval: 5s
      retries: 10
    restart: unless-stopped
  api:
    build: ./api
    depends_on:
      db: { condition: service_healthy }
    read_only: true
    cap_drop: [ALL]
    security_opt: ["no-new-privileges:true"]
    user: "10001:10001"
volumes: { dbdata: {} }
secrets:
  db_password: { file: ./secrets/db_password.txt }
```

Other keys the lessons use: `env_file`, `networks`, `tmpfs`, `mem_limit`, `pids_limit`, `profiles`, `configs`, `develop.watch`.

## Cleanup

| Command | Removes |
|---------|---------|
| `docker system df` | (shows disk use) |
| `docker image prune` | Dangling images |
| `docker builder prune` | Build cache |
| `docker compose down -v` | This project's containers, network, volumes |

Prefer scoped removal (a project name, one image) over `docker system prune -a`.

## Common mistakes

> - **"daemon is not running" / `docker info` fails**: start Docker Desktop and wait for "Engine running" (Ubuntu: `sudo systemctl start docker`).
> - **`Bind for 127.0.0.1:8080 failed: port is already allocated`**: `docker ps`, stop your earlier container, or change the host side of `-p HOST:CONTAINER`.
> - **`did not find expected key`** in `compose.yaml`: use spaces (no tabs), align keys, then run `docker compose config --quiet`.
> - **`failed to read dockerfile`**: run the command in the folder that holds the Dockerfile, or pass `-f`.
> - **Data vanished**: `down -v` deletes named volumes; plain `down` keeps them.

**Learn it:** [What is a container](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md), [Your first Dockerfile](../../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md), [Data that survives](../../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md), [Networks and Compose](../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [Healthchecks and cleanup](../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [Multi-stage builds](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md), [Non-root and hardening](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md), [Secrets and configs](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md). Terms: [Docker glossary](../../tutorials/docker/GLOSSARY.md).
