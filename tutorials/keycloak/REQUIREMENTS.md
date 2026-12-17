<!-- Written by hand in the format of scripts/gen_requirements.py (the generator was not run, by instruction). Regenerate it before sharing. -->

# keycloak: what to install

Every tool, SDK, package and Docker image the lessons of this track need, read from the lessons' own source. How to install each tool is in [SETUP](../../docs/SETUP.md); the overview of all tracks is in [REQUIREMENTS](../../docs/REQUIREMENTS.md). Each lesson's own *Before you start* section gives its exact versions.

## 101-zero-to-hero

1 lessons with a lab.

**What you install yourself:** Docker (one lesson)

### Tools

| Tool | Check it is installed | Labs that need it |
|---|---|---|
| **Docker Desktop (Linux containers) with Compose v2** | `docker compose version` | 1 of 1 |

### Versions the lessons pin

`docker` Docker Desktop or Engine with Compose v2 or newer, `keycloak` 26.8.2, `postgres` 16-alpine

### Docker images the labs pull

- `docker.io/library/postgres:16-alpine`
- `quay.io/keycloak/keycloak:26.8.2`

### Host ports the labs bind

8180. Stop anything that uses these before you start (the shared Code101 stack and the capstones also use 8180 for their Keycloak).
