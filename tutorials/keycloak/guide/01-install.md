---
title: "Guide 01: Install Keycloak (Compose, WSL 2 and Podman, zip, Kubernetes Operator), bootstrap admin, upgrade, back up, clean up"
verified: not yet run
updated: 2026-12-11
---

# Guide 01: Install Keycloak

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Version used everywhere: **Keycloak 26.8.2**, read from the official pages on 2026-12-11 (downloads page, Docker getting-started page and the 26.8.2 upgrading guide; the image tags on Quay are listed in the guide's version section). The guided lesson installs the same software with the repository's root `compose.yaml` (development mode and an imported realm); its steps explain the differences ([lesson 01](../101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md)).

Keycloak starts in one of two modes. **Development mode** (`start-dev`) turns on HTTP, turns off strict hostname checks, uses a local cache and the built-in `dev-file` database. **Production mode** (`start`) is "secure by default": HTTP is off, a hostname and HTTPS are expected, and without them the server refuses to start (configuration guide). Section A1 shows development mode, section A2 production mode.

## A. Docker Compose

### A1. The dev lab (one container, development mode)

For learning and for local development of your own app. Not for real users: development mode has insecure defaults (container guide).

**Folder: `~/keycloak-guide-dev`** (Windows: `$HOME\keycloak-guide-dev`)

```powershell
New-Item -ItemType Directory -Force "$HOME\keycloak-guide-dev" | Out-Null
Set-Location "$HOME\keycloak-guide-dev"
```

```bash
mkdir -p ~/keycloak-guide-dev && cd ~/keycloak-guide-dev
```

Create `.env` with one generated password for the temporary admin (a hexadecimal text, so it has no `$` that Compose or Keycloak could interpret):

```powershell
function New-HexSecret([int]$Bytes) {
    $buffer = New-Object byte[] $Bytes
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $generator.GetBytes($buffer)
    $generator.Dispose()
    ($buffer | ForEach-Object { $_.ToString("x2") }) -join ""
}
Add-Content -Path .env -Value "KC_ADMIN_PASSWORD=$(New-HexSecret 18)" -Encoding ascii
```

```bash
echo "KC_ADMIN_PASSWORD=$(openssl rand -hex 18)" >> .env
chmod 600 .env
```

Run each block once: a second run adds a duplicate key (delete `.env` and repeat). Check without printing the secret: Windows `Select-String -Path .env -Pattern '^KC_ADMIN_PASSWORD=' | ForEach-Object { $_.Line.Split('=')[0] }`, macOS and Linux `cut -d= -f1 .env`. Expected: `KC_ADMIN_PASSWORD`.

**File: `compose.yaml`**

```yaml
name: keycloak-guide-dev

services:
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev"]
    restart: unless-stopped
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KC_ADMIN:-kcadmin}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KC_ADMIN_PASSWORD:?run the .env step first}
      KC_HOSTNAME: http://localhost:${KC_HTTP_PORT:-8080}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KC_HTTP_PORT:-8080}:8080"
      - "127.0.0.1:${KC_MGMT_PORT:-9000}:9000"
    volumes:
      - kc_data:/opt/keycloak/data
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s

volumes:
  kc_data:
```

| Line | Meaning |
|---|---|
| `name: keycloak-guide-dev` | The Compose **project name**: it names the container, network and volume, and keeps this lab apart from the repository's root stack (`c101`). |
| `image: quay.io/keycloak/keycloak:26.8.2` | The official image, pinned to an exact version (never `latest`: a major upgrade can change behaviour). The tag is rebuilt for security fixes; see the digest note in A2. |
| `command: ["start-dev"]` | Development mode. The image's entry point is `kc.sh`, so this runs `kc.sh start-dev`. |
| `KC_BOOTSTRAP_ADMIN_USERNAME` / `_PASSWORD` | Creates the **temporary** admin in the `master` realm at the first start (section E). Keycloak allows the web form for the first admin only from a local connection, which a container is not, so the container guide says to pass these two variables. `${NAME:-value}` is "use `NAME`, or `value` if empty"; `${NAME:?text}` stops Compose with `text` when the variable is missing. |
| `KC_HOSTNAME: http://localhost:8080` | The public address as a **full URL**. Development mode would work without it (strict hostname is off), but a fixed value makes the issuer `http://localhost:8080/realms/<realm>` whichever name you type; the repository's root `compose.yaml` does the same. |
| `KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"` | Lets servers that call Keycloak over a private address (for example a backend container) use that address for the backchannel endpoints. It requires `KC_HOSTNAME` to be a full URL ([02, section 6](02-https-and-proxy.md#6-the-issuer-must-match-rule-and-backends-in-docker)). |
| `KC_HEALTH_ENABLED: "true"` | Turns on `/health`, `/health/live` and `/health/ready` on the management port 9000. It is a **build** option: in development mode Keycloak rebuilds at start, so setting it here works. |
| `ports: "127.0.0.1:8080:8080"` | Host address, host port, container port: only your own computer reaches the web port. Without the address, Docker publishes on every network card. |
| `ports: "127.0.0.1:9000:9000"` | The management port, also loopback only. It is never exposed to others. |
| `volumes: kc_data:/opt/keycloak/data` | A named volume for the data folder, where the `dev-file` database and the import folder live (the import folder is documented; the database location under it is my understanding, not read in the guides). Without it the realm is lost when the container is **removed**; it survives `docker compose down` but not `down -v`. |
| `healthcheck` | The image has no `curl`, so the check uses bash's `/dev/tcp` to send `GET /health/ready` to port 9000 and looks for `UP` in the answer. The same line runs in the repository's root `compose.yaml` (run against 26.8.2 by the platform capstone). The official guide shows a similar `HEAD` request. |
| `volumes: kc_data:` | Declares the named volume. |

Start it and check:

```text
docker compose config -q
docker compose up -d
docker compose ps
```

`config -q` prints nothing when the file is valid. The first `up` downloads the image (the platform capstone says about 450 MB) and the first start takes longer than later ones. Typical `ps` after a minute: the service `keycloak` with `Up ... (healthy)`. Then open `http://localhost:8080/admin`, sign in as `kcadmin` with the password from `.env` (Windows `Select-String -Path .env -Pattern '^KC_ADMIN_PASSWORD=' | ForEach-Object { $_.Line.Split('=')[1] }`, macOS and Linux `grep '^KC_ADMIN_PASSWORD=' .env | cut -d= -f2`), and expect the **temporary admin** warning.

If port 8080 is taken, Docker prints a typical message such as `Bind for 127.0.0.1:8080 failed: port is already allocated`. Set `KC_HTTP_PORT=8180` (and, if needed, `KC_MGMT_PORT=9001`) in `.env`; the file derives the address from them.

### A2. The production-mode stack

PostgreSQL, an **optimized** Keycloak image, and a Caddy reverse proxy that obtains the certificates. It reproduces the official recommendations: production mode, a database instead of `dev-file`, edge TLS termination with forwarded headers, the admin console on its own host name, the management port left unpublished, a memory limit. Requirements: a Linux server (or any Docker host) with ports 80 and 443 reachable from the internet, and **two DNS names** pointing to it (`sso.example.com` for users and apps, `admin.sso.example.com` for administrators). For learning on a laptop use A1: Caddy cannot get certificates for names that do not resolve to your machine.

**What "optimized" and the build step mean.** Keycloak distinguishes **build options** (for example the database vendor `db`, `health-enabled`, `metrics-enabled`, features and providers) from **runtime options** (database address, passwords, hostname, proxy settings). By default `start` first runs a `build` under the hood, which takes seconds on every start and changes nothing you did not already decide. The container guide's recipe runs `kc.sh build` **once, while building the image**, and starts the container with `start --optimized`, which skips the build check: faster starts, and the build options (stored in plain text, so never secrets) are frozen into the image. If a build option on the command line differs from the built value, `--optimized` stops with an error; run a new build instead. The build step therefore lives in a Containerfile.

**Folder: `~/keycloak-prod`** (Windows: `$HOME\keycloak-prod`). Four files: `Containerfile`, `compose.yaml`, `Caddyfile`, `.env`.

**File: `Containerfile`** (a Containerfile is a Dockerfile; Docker reads either name when you point at it with `dockerfile:`)

```dockerfile
ARG KC_VERSION=26.8.2

FROM quay.io/keycloak/keycloak:${KC_VERSION} AS builder
ENV KC_DB=postgres
ENV KC_HEALTH_ENABLED=true
ENV KC_METRICS_ENABLED=true
WORKDIR /opt/keycloak
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:${KC_VERSION}
COPY --from=builder /opt/keycloak/ /opt/keycloak/
ENV KC_DB=postgres
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
```

| Line | Meaning |
|---|---|
| `ARG KC_VERSION=26.8.2` | One place for the version. An `ARG` before the first `FROM` can be used in every `FROM` line. Compose passes the value of `KC_VERSION` from `.env`. To freeze the exact image bytes, write the tag with its digest: `quay.io/keycloak/keycloak:26.8.2@sha256:b12c63c23040beff917078db3d32acfefae21383dc96362cd4b47dd7a9e3ec43` (the digest the Quay API showed on 2026-12-11 for `26.8.2`; a digest does not receive security rebuilds, so you must bump it yourself). With a digest, write it directly in both `FROM` lines instead of `${KC_VERSION}`, because the image name `code101/keycloak-optimized:${KC_VERSION}` cannot contain it. |
| `FROM ... AS builder` | First stage: a copy of the official image in which the build runs. |
| `ENV KC_DB=postgres` | The build option "database vendor". Without it the build would assume the development database. |
| `ENV KC_HEALTH_ENABLED=true`, `ENV KC_METRICS_ENABLED=true` | Build options that switch on the health and metrics endpoints (port 9000). The health guide says some checks (database) need metrics too. |
| `WORKDIR /opt/keycloak` | The installation folder of the image. |
| `RUN /opt/keycloak/bin/kc.sh build` | The build step: persists the build options into the installation. Add custom provider JARs to `/opt/keycloak/providers/` **before** this line if you ever need them (container guide). |
| second `FROM` and `COPY --from=builder /opt/keycloak/ /opt/keycloak/` | The final image is a fresh official image plus the built installation. This is the container guide's two-stage pattern. |
| `ENV KC_DB=postgres` | As in the guide's final stage: the runtime also knows the vendor; equal to the built value, so it is silently ignored by `--optimized`. |
| `ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]` | The image starts `kc.sh`; Compose appends the command (`start --optimized`, or `export`, `import`, `bootstrap-admin`). |

The guide's own sample also generates a demo TLS keystore with `keytool`. That is for TLS **inside** Keycloak; here the proxy terminates TLS (see [02](02-https-and-proxy.md)), so it is left out.

**File: `compose.yaml`**

```yaml
name: keycloak-prod

services:
  postgres:
    image: docker.io/library/postgres:17-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: keycloak
      POSTGRES_USER: keycloak
      POSTGRES_PASSWORD: ${KC_DB_PASSWORD:?database password required}
    volumes:
      - pg_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -d $${POSTGRES_DB} -U $${POSTGRES_USER}"]
      interval: 10s
      timeout: 5s
      retries: 10
      start_period: 20s
    networks:
      - backend

  keycloak:
    build:
      context: .
      dockerfile: Containerfile
      args:
        KC_VERSION: ${KC_VERSION:-26.8.2}
    image: code101/keycloak-optimized:${KC_VERSION:-26.8.2}
    command: ["start", "--optimized"]
    restart: unless-stopped
    mem_limit: 2g
    depends_on:
      postgres:
        condition: service_healthy
    environment:
      KC_DB_URL_HOST: postgres
      KC_DB_URL_DATABASE: keycloak
      KC_DB_USERNAME: keycloak
      KC_DB_PASSWORD: ${KC_DB_PASSWORD:?database password required}
      KC_HOSTNAME: https://${KC_PUBLIC_HOST:?public host name required}
      KC_HOSTNAME_ADMIN: https://${KC_ADMIN_HOST:?admin host name required}
      KC_HTTP_ENABLED: "true"
      KC_PROXY_HEADERS: xforwarded
      KC_PROXY_TRUSTED_ADDRESSES: 172.28.10.0/24
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KC_BOOTSTRAP_ADMIN_USERNAME:-temp-admin}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KC_BOOTSTRAP_ADMIN_PASSWORD:?bootstrap admin password required}
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 10s
      timeout: 5s
      retries: 30
      start_period: 60s
    networks:
      - edge
      - backend
      - apps

  caddy:
    image: docker.io/library/caddy:2
    restart: unless-stopped
    depends_on:
      keycloak:
        condition: service_healthy
    environment:
      KC_PUBLIC_HOST: ${KC_PUBLIC_HOST:?public host name required}
      KC_ADMIN_HOST: ${KC_ADMIN_HOST:?admin host name required}
      ADMIN_ALLOWED_CIDR: ${ADMIN_ALLOWED_CIDR:?admin network required}
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./Caddyfile:/etc/caddy/Caddyfile:ro
      - caddy_data:/data
      - caddy_config:/config
    networks:
      - edge

networks:
  edge:
    ipam:
      config:
        - subnet: 172.28.10.0/24
  backend:
    internal: true
  apps:
    name: keycloak-apps

volumes:
  pg_data:
  caddy_data:
  caddy_config:
```

| Line | Meaning |
|---|---|
| `name: keycloak-prod` | The project name; it prefixes containers, networks and volumes. |
| `postgres:` / `image: docker.io/library/postgres:17-alpine` | The database. PostgreSQL 14 to 18 is supported (db guide); 17 is what the repository's stack uses. The full `docker.io/library/` name keeps Podman from asking which registry to use. |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Name, user and password of the database, created the first time the volume is empty. The image reads the password only then (changing it later also needs `ALTER USER`). |
| `healthcheck ... pg_isready` | Asks the database if it accepts connections. `$$` stops Compose from expanding the variable, so the container does. |
| `volumes: pg_data:/var/lib/postgresql/data` | The named volume with all realms, clients, users and credentials: the thing to back up (section G). |
| `networks: backend` | The database sits only on `backend`, declared `internal: true` (no route to the outside). |
| `build: context, dockerfile, args` | Builds the Containerfile above. `docker compose build` runs the build step. |
| `image: code101/keycloak-optimized:26.8.2` | The name given to the built image (a local name, not published). Changing `KC_VERSION` gives a new image name, so each version is a separate image. |
| `command: ["start", "--optimized"]` | Production mode, skipping the build check. Add `--import-realm` here to import realm files ([03](03-realm-as-code.md)). |
| `mem_limit: 2g` | The container guide says to **always** set a memory limit, because the heap is a percentage (70 %) of it; 2 GB is its recommendation for smaller production deployments. |
| `depends_on ... service_healthy` | Starts Keycloak when the database passes its check. |
| `KC_DB_URL_HOST: postgres` and `KC_DB_URL_DATABASE: keycloak` | Where the database is: the Compose service name, which is also its DNS name on the `backend` network, and the database name. Runtime options. |
| `KC_DB_USERNAME`, `KC_DB_PASSWORD` | The database credentials. If a password ever contains `$`, use `KCRAW_DB_PASSWORD` instead of `KC_DB_PASSWORD`: Keycloak evaluates `${...}` and `$$` in values and the `KCRAW_` prefix keeps them literal (configuration guide). The generated hexadecimal password has none. |
| `KC_HOSTNAME: https://sso.example.com` | The public address as a **full URL**: scheme and host are fixed, nothing is taken from request headers (hostname guide). |
| `KC_HOSTNAME_ADMIN: https://admin.sso.example.com` | The address of the admin console and the Admin REST API. It needs `KC_HOSTNAME` to be a full URL. It does not by itself block the admin paths on the public host: the proxy does that (Caddyfile). |
| `KC_HTTP_ENABLED: "true"` | Turns on the plain-HTTP listener on 8080. Production mode has it off; the docs say it is "typically not enabled in production unless the server is fronted by a TLS termination proxy", which is the case here. Nothing publishes 8080 to the host. |
| `KC_PROXY_HEADERS: xforwarded` | Parse the `X-Forwarded-*` headers of the proxy. Without a proxy option Keycloak answers requests through a proxy with `403 Forbidden` wherever it checks the origin (reverse-proxy guide). Caddy sets the `X-Forwarded-*` headers itself. |
| `KC_PROXY_TRUSTED_ADDRESSES: 172.28.10.0/24` | By default Keycloak accepts proxy headers from any source. This accepts them only from the `edge` network, so a container on another network cannot forge them. CIDR notation is supported; hostnames are deprecated. The subnet is pinned in the `networks` block below, so the two values must match. |
| `KC_BOOTSTRAP_ADMIN_USERNAME` / `_PASSWORD` | The temporary admin, created only while the `master` realm does not exist yet (section E). Remove both lines from `.env` and the file after the first sign-in. The default username is `temp-admin`. |
| `healthcheck` | The same bash `/dev/tcp` request as in A1, against the management port 9000. Over plain HTTP because no TLS is configured inside Keycloak (the management interface inherits the HTTPS settings of the main server; with none it is plain HTTP, health guide). |
| `networks: edge, backend, apps` | Keycloak joins three networks: `edge` (the proxy), `backend` (the database) and `apps` (your APIs, see below). |
| `caddy:` / `image: docker.io/library/caddy:2` | The reverse proxy. **Pin an exact Caddy 2.x tag you have read the release notes of**: I did not look up the latest. |
| `depends_on keycloak service_healthy` | The proxy starts when Keycloak is ready. |
| `environment` of caddy | The Caddyfile reads these three variables with the `{$NAME}` syntax. |
| `ports: "80:80"`, `"443:443"` | The only published ports. 80 is needed for the certificate challenge and the redirect to HTTPS. Keycloak's 8080 and 9000 are **not** published. |
| `volumes` of caddy | The Caddyfile (read-only) and two named volumes: `/data` holds the certificates and ACME account (it must be persistent, Caddy docs), `/config` the autosaved configuration. |
| `edge: ipam subnet 172.28.10.0/24` | A network with a fixed address range, so that `KC_PROXY_TRUSTED_ADDRESSES` is known in advance. If the range collides with one of your networks, change it in both places. |
| `backend: internal: true` | The database network has no outbound route. |
| `apps: name: keycloak-apps` | A network that your API containers join (in their own Compose file as `networks: apps: external: true, name: keycloak-apps`). It is **not** in the trusted range, so a backend that calls Keycloak directly on `http://keycloak:8080` can never inject forwarded headers. [02, section 6](02-https-and-proxy.md#6-the-issuer-must-match-rule-and-backends-in-docker) explains what such a backend must configure. |

**File: `Caddyfile`**

```text
{$KC_PUBLIC_HOST} {
	@admin path /admin /admin/* /realms/master /realms/master/*
	respond @admin 404
	reverse_proxy keycloak:8080
}

{$KC_ADMIN_HOST} {
	@outside not remote_ip {$ADMIN_ALLOWED_CIDR}
	respond @outside 403
	reverse_proxy keycloak:8080
}
```

| Line | Meaning |
|---|---|
| `{$KC_PUBLIC_HOST} {` | The site address, replaced by the environment variable when Caddy reads the file. A public DNS name makes Caddy request and renew a certificate itself. |
| `@admin path ...` | A named matcher for the administrative paths. The reverse-proxy guide's table says: do not expose `/admin/` (admin console and Admin REST API) and `/realms/master/` publicly; expose `/realms/`, `/resources/` and `/.well-known/`. |
| `respond @admin 404` | Answers those paths on the public host with 404 instead of forwarding them. |
| `reverse_proxy keycloak:8080` | Forwards everything else to the Compose service `keycloak` (HTTP). Caddy sets `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` itself and ignores incoming values of them (Caddy docs), which is what the Keycloak guide asks for ("overwrite, not append"). |
| `{$KC_ADMIN_HOST} {` | The admin site. |
| `@outside not remote_ip {$ADMIN_ALLOWED_CIDR}` | Matches clients **outside** your office or VPN range. |
| `respond @outside 403` | Refuses them. Everyone inside the range gets the admin console. |

Two cautions. The `remote_ip` test sees the address of the TCP connection: on a Linux Docker Engine host that is the real client, but behind Docker Desktop or any other proxy (a load balancer, Cloudflare) it is not, so test the restriction on the real server, and see [02, section 3.4](02-https-and-proxy.md#34-cloudflare-and-other-edge-services-in-front) for edge services. The guide also says (hostname guide) that `hostname-admin` does **not** stop the Admin REST API from answering on the public URL; this file is what stops it.

**File: `.env`** (never commit it; commit an `.env.example` with the same keys and no secrets)

```dotenv
KC_VERSION=26.8.2
KC_PUBLIC_HOST=sso.example.com
KC_ADMIN_HOST=admin.sso.example.com
ADMIN_ALLOWED_CIDR=203.0.113.0/24
KC_DB_PASSWORD=<generated>
KC_BOOTSTRAP_ADMIN_USERNAME=temp-admin
KC_BOOTSTRAP_ADMIN_PASSWORD=<generated>
```

Write it with generated secrets (run once; use the `New-HexSecret` function from A1 in PowerShell). Replace the three example values by your own: the two host names and the CIDR of your office or VPN (`203.0.113.0/24` is a documentation range).

```powershell
Add-Content -Path .env -Value "KC_VERSION=26.8.2", "KC_PUBLIC_HOST=sso.example.com", "KC_ADMIN_HOST=admin.sso.example.com", "ADMIN_ALLOWED_CIDR=203.0.113.0/24" -Encoding ascii
Add-Content -Path .env -Value "KC_DB_PASSWORD=$(New-HexSecret 24)" -Encoding ascii
Add-Content -Path .env -Value "KC_BOOTSTRAP_ADMIN_USERNAME=temp-admin" -Encoding ascii
Add-Content -Path .env -Value "KC_BOOTSTRAP_ADMIN_PASSWORD=$(New-HexSecret 18)" -Encoding ascii
```

```bash
printf '%s\n' "KC_VERSION=26.8.2" "KC_PUBLIC_HOST=sso.example.com" "KC_ADMIN_HOST=admin.sso.example.com" "ADMIN_ALLOWED_CIDR=203.0.113.0/24" >> .env
echo "KC_DB_PASSWORD=$(openssl rand -hex 24)" >> .env
echo "KC_BOOTSTRAP_ADMIN_USERNAME=temp-admin" >> .env
echo "KC_BOOTSTRAP_ADMIN_PASSWORD=$(openssl rand -hex 18)" >> .env
chmod 600 .env
```

Handling `.env` and every secret file:
- Keep it out of Git (`.gitignore`: `.env`). Only you should read it (`chmod 600`, as above; on Windows keep it in your profile).
- A new database password needs `ALTER USER` inside PostgreSQL as well as a new `.env`, because the PostgreSQL image reads `POSTGRES_PASSWORD` only when the data directory is first created.
- For real production use a secret manager. Keycloak can read sensitive options from a Java KeyStore file (`--config-keystore`, configuration guide) and the Operator reads them from Kubernetes Secrets (section D).

**Start it and check:**

```text
docker compose config -q
docker compose build
docker compose up -d
docker compose ps
docker compose logs --tail 40 keycloak
```

`build` runs the Containerfile (it downloads the base image and runs `kc.sh build`; it prints the build steps). The first start of Keycloak creates the database schema, the `master` realm and the temporary admin, which takes longer than a later start. Typical `ps` after a few minutes: `postgres` `(healthy)`, `keycloak` `(healthy)`, `caddy` `Up`. In the log expect a line saying that the server started and the listening address `http://0.0.0.0:8080`, and a message about the temporary admin user (typical wording, not captured). A typical failure at this point is a start error about the hostname or about HTTPS: it means production mode did not get what it needs ([02, section 2](02-https-and-proxy.md#2-the-hostname-options-in-keycloak-26)).

Checks from your own computer (replace the hosts; the certificate may take a few seconds to be issued on the first request):

```text
curl -s -o /dev/null -w "%{http_code}\n" https://sso.example.com/realms/master/
curl -s -o /dev/null -w "%{http_code}\n" https://sso.example.com/admin/
curl -s -o /dev/null -w "%{http_code}\n" https://admin.sso.example.com/admin/
```

On Windows PowerShell write `curl.exe` and replace `/dev/null` with `NUL`. Expected: `404` for the first two (the public host refuses the administrative paths) and, from a machine inside `ADMIN_ALLOWED_CIDR`, a redirect status such as `302` for the third; from outside the range `403`. These are derived from the Caddyfile and not run. Then open `https://admin.sso.example.com/admin/` in a browser and sign in with the temporary admin: continue with section E. Create your realm; its discovery document `https://sso.example.com/realms/<realm>/.well-known/openid-configuration` must answer `200` with an `issuer` that starts with `https://sso.example.com/realms/`.

### A3. What the official examples leave to you

- The official `docker run` examples publish `8080` without a host address in several places; this guide binds `127.0.0.1` everywhere for the lab and publishes nothing but the proxy for production.
- `start-dev` and the `dev-file` database are for development only. The temporary admin is temporary (section E).
- Nothing here restricts outbound traffic. Keycloak needs to reach your SMTP server, LDAP servers and external identity providers when you configure them.
- The proxy is a single point of failure and Keycloak runs as one node. For high availability see the Keycloak high-availability guides: they need more (a shared database, a distributed cache, load balancing) and are outside this page.

## B. Docker on WSL 2 and Podman

**Docker Desktop on Windows.** Use the WSL 2 backend. Per the Docker documentation: you need WSL 2.1.5 or newer (the latest is better); uninstall any Docker Engine installed inside a WSL distribution before installing Docker Desktop (running both can conflict); then `docker` commands work from any Windows terminal, no Linux distribution required. Enabling WSL integration for a distribution gives you `docker` in that distribution's terminal. Run everything in this guide from either side. Check the memory of the Docker VM against Keycloak's 2 GB recommendation:

```text
docker info --format "{{.MemTotal}}"
```

The value is in bytes. The repository's [SETUP](../../../docs/SETUP.md) page explains how to cap WSL memory with a `.wslconfig` file; do not cap it below what Keycloak needs. One more fact from the configuration guide: in development mode on WSL the server binds to all network addresses (`0.0.0.0`), so the instance may be reachable from other machines on your network; the `127.0.0.1:` prefix on the published ports in this guide is what keeps it local. Linux hosts need no WSL.

**Podman.** The official Keycloak getting-started page has a Podman variant, and its command is the Docker command with `podman`:

```text
podman run -p 127.0.0.1:8080:8080 -e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin quay.io/keycloak/keycloak:26.8.2 start-dev
```

The container guide writes `podman|docker` throughout and calls the build file a **Containerfile** for exactly this reason. `podman compose` is a thin wrapper around an external compose provider (`docker-compose` or `podman-compose`; Podman docs), so the files in this guide work as `podman compose ...` when a provider is installed. Notes that are **general Podman knowledge, not Keycloak documentation, and not tested**: write image names with the registry (as done here), expect rootless Podman to need `:Z` on bind mounts where SELinux is on (the Caddyfile mount), expect rootless Podman to refuse the ports 80 and 443 unless the unprivileged-port setting of the host is lowered, and test the healthchecks on your setup (Podman runs them through systemd timers).

## C. The standalone zip (no containers)

The supported-configurations page lists bare metal and virtual machines (Linux or Windows servers) as a runtime platform, with OpenJDK 17, 21 or 25 (the getting-started page names 25 and the page says it suggests the latest supported JDK for production). The container image uses OpenJDK 21, which matters for your own extensions.

**Download and check** (the zip and its `sha1` come from the downloads page; the page also links the signing keys at https://www.keycloak.org/keys):

```powershell
curl.exe -fsSLO https://github.com/keycloak/keycloak/releases/download/26.8.2/keycloak-26.8.2.zip
curl.exe -fsSLO https://github.com/keycloak/keycloak/releases/download/26.8.2/keycloak-26.8.2.zip.sha1
(Get-FileHash .\keycloak-26.8.2.zip -Algorithm SHA1).Hash
Get-Content .\keycloak-26.8.2.zip.sha1
Expand-Archive .\keycloak-26.8.2.zip -DestinationPath .
```

```bash
curl -fsSLO https://github.com/keycloak/keycloak/releases/download/26.8.2/keycloak-26.8.2.zip
curl -fsSLO https://github.com/keycloak/keycloak/releases/download/26.8.2/keycloak-26.8.2.zip.sha1
sha1sum keycloak-26.8.2.zip
cat keycloak-26.8.2.zip.sha1
unzip keycloak-26.8.2.zip
```

The two hash lines must be equal (compare ignoring upper and lower case). Extracting gives the folder `keycloak-26.8.2`. A SHA-1 next to the file only protects against a damaged download, not against a replaced one: for that use the signing keys.

**Try it** (development mode, from inside `keycloak-26.8.2`; Windows `bin\kc.bat start-dev`):

```text
bin/kc.sh start-dev
```

The zip page says Keycloak has no default admin user: open `http://localhost:8080/`, fill in the form (this works only from a local connection), or set `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` before the first start. Then use `http://localhost:8080/admin`.

**Production on Linux** (the Keycloak guides show the commands; the folder, user and service file are the author's choices, not from the docs, and not run). Behind a reverse proxy on the same host, with PostgreSQL on the same host:

```text
sudo useradd --system --home-dir /opt/keycloak --shell /usr/sbin/nologin keycloak
sudo mv keycloak-26.8.2 /opt/keycloak
sudo chown -R keycloak:keycloak /opt/keycloak
```

**File: `/opt/keycloak/conf/keycloak.conf`** (the server reads this file by default; an explicit file is `kc.sh --config-file=/path start`)

```properties
db=postgres
db-url-host=localhost
db-url-database=keycloak
db-username=keycloak
hostname=https://sso.example.com
hostname-admin=https://admin.sso.example.com
http-enabled=true
http-host=127.0.0.1
proxy-headers=xforwarded
proxy-trusted-addresses=127.0.0.1/32,::1/128
health-enabled=true
```

| Line | Meaning |
|---|---|
| `db=postgres` and `health-enabled=true` | **Build** options (the build step stores them). |
| `db-url-host`, `db-url-database`, `db-username` | Runtime options for the database. The password does not belong in this file or on the command line (db guide): it comes from the environment variable `KC_DB_PASSWORD` in the service file below. |
| `hostname`, `hostname-admin` | The public and the admin address as full URLs. |
| `http-enabled=true` and `http-host=127.0.0.1` | Plain HTTP on 8080, bound to the loopback address only, so only the proxy on this host can reach it. |
| `proxy-headers=xforwarded` and `proxy-trusted-addresses=127.0.0.1/32,::1/128` | Parse `X-Forwarded-*`, and accept them only from the proxy on this host (the guide's own example of the CIDR form). |

Build once, then start with `--optimized` (as the service user):

```text
sudo -u keycloak /opt/keycloak/bin/kc.sh build
```

**File: `/etc/systemd/system/keycloak.service`**

```ini
[Unit]
Description=Keycloak 26.8.2
After=network-online.target postgresql.service
Wants=network-online.target

[Service]
User=keycloak
Group=keycloak
EnvironmentFile=/etc/keycloak/keycloak.env
ExecStart=/opt/keycloak/bin/kc.sh start --optimized
Restart=on-failure
RestartSec=5
TimeoutStopSec=60

[Install]
WantedBy=multi-user.target
```

| Line | Meaning |
|---|---|
| `After`, `Wants` | Start after the network and, when it runs on the same host, PostgreSQL. |
| `User`, `Group` | Never run Keycloak as root. |
| `EnvironmentFile=/etc/keycloak/keycloak.env` | A root-owned file with mode 600 holding `KC_DB_PASSWORD=...` and, for the first start only, `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD`. systemd reads it as root, so the keycloak user need not. |
| `ExecStart=... start --optimized` | Production start without the build check. Systemd runs `kc.sh` directly, so the process receives the stop signal and can shut down gracefully (the container guide's `exec` rule is the same idea). |
| `Restart=on-failure`, `TimeoutStopSec=60` | Restart after a crash; give a graceful shutdown a minute. |

```text
sudo install -d -m 750 /etc/keycloak
sudoedit /etc/keycloak/keycloak.env
sudo chmod 600 /etc/keycloak/keycloak.env
sudo systemctl daemon-reload
sudo systemctl enable --now keycloak
sudo systemctl status keycloak
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/health/ready
```

The last command asks the management port and should print `200` once the server is ready. The management guide says that management options which are not set are inherited from the main HTTP server, so with `http-host=127.0.0.1` the port 9000 is, as I read it, reachable only locally too (not run, so confirm with a check from another machine). Later upgrades repeat the zip steps with the new version (section F). On Windows use `bin\kc.bat` and a service wrapper of your choice; the Keycloak docs describe no Windows service.

## D. Kubernetes with the Keycloak Operator

The Operator installs and runs Keycloak from a `Keycloak` custom resource; it does **not** manage the database ("you need to provision it yourself", basic-deployment guide). The platform line is: OpenShift 4.18 to 4.21 is supported, other Kubernetes distributions on a best-effort basis (supported-configurations page). The commands use `kubectl`; the page for OLM (OpenShift's Operator Lifecycle Manager) describes the recommended install there and says to choose **manual** approval, because automatic upgrades of the Operator can upgrade Keycloak itself and "No option to downgrade ... due to changes related to database migration".

### D1. Install the Operator and the custom resource definitions (kubectl, no OLM)

```text
kubectl create namespace keycloak
kubectl apply -k 'github.com/keycloak/keycloak-k8s-resources/kubernetes?ref=26.8.2'
```

The first line creates the namespace `keycloak`. The second applies the Operator's kustomization at the tag `26.8.2` of the `keycloak-k8s-resources` repository, so the Operator version matches the server (the install page: "The Operator will watch the namespace where it is installed"). Two more modes exist and are in the docs: a cluster-wide Operator (labelled preview) and an experimental Helm chart `oci://quay.io/keycloak/keycloak-operator-helm`. The install page names the custom resources `Keycloak`, `KeycloakRealmImport`, `KeycloakOIDCClient` and `KeycloakSAMLClient`. Check:

```text
kubectl -n keycloak get pods
```

Expected after a minute (typical; the name suffix differs): one `keycloak-operator-...` pod in `Running`. A custom resource must live in the **same namespace as the Operator** when it watches only its own namespace, so every command below has `-n keycloak`; the official text omits the namespace and assumes your current context is that namespace.

### D2. A database and the secrets

For a quick test the docs provide a throwaway PostgreSQL (`example-postgres.yaml`: a StatefulSet with `emptyDir` storage, user `testuser` and a published example password) in the basic-deployment guide: use it only to learn, it loses data when the pod restarts. For anything real use a managed database or a database operator. Then create the credentials secret and a TLS secret (the guide's self-signed command is for development; in production use a certificate from your CA or cert-manager):

```text
kubectl -n keycloak create secret generic keycloak-db-secret --from-literal=username=<db user> --from-literal=password=<db password>
openssl req -subj '/CN=sso.example.com/O=Test Keycloak./C=US' -newkey rsa:2048 -nodes -keyout key.pem -x509 -days 365 -addext "basicConstraints=critical,CA:FALSE" -out certificate.pem
kubectl -n keycloak create secret tls example-tls-secret --cert certificate.pem --key key.pem
```

### D3. The Keycloak custom resource

**File: `keycloak.yaml`**

```yaml
apiVersion: k8s.keycloak.org/v2beta1
kind: Keycloak
metadata:
  name: example-kc
spec:
  instances: 1
  db:
    vendor: postgres
    host: postgres-db
    usernameSecret:
      name: keycloak-db-secret
      key: username
    passwordSecret:
      name: keycloak-db-secret
      key: password
  http:
    tlsSecret: example-tls-secret
  hostname:
    hostname: sso.example.com
  proxy:
    headers: xforwarded
```

| Line | Meaning |
|---|---|
| `apiVersion: k8s.keycloak.org/v2beta1`, `kind: Keycloak` | The custom resource of the Operator (the docs' example). |
| `instances: 1` | Number of Keycloak pods. More than one needs the clustering setup of the high-availability guides. |
| `db` | The vendor, the host (the Service name of the database) and the credentials read from the Secret, never typed here. |
| `http.tlsSecret` | The TLS Secret Keycloak uses for HTTPS inside the pod (re-encrypt or passthrough). For edge termination the docs set `http.httpEnabled: true` instead and say to protect the HTTP port with a network policy. |
| `hostname.hostname` | The public name (`KC_HOSTNAME`). Add `admin: https://admin.sso.example.com` for a separate admin host; the Operator then creates no ingress for it and expects you to restrict it yourself. |
| `proxy.headers: xforwarded` | The reverse-proxy mode (`Forwarded` or `xforwarded`, by what your ingress controller sets and overwrites). If it is missing, the Operator falls back to a deprecated `proxy=passthrough` and logs warnings. The docs also warn that with edge or re-encrypt you can trust forwarded headers only if you restrict access to Keycloak's port with network policies (`networkPolicy` in the CR). |

```text
kubectl -n keycloak apply -f keycloak.yaml
kubectl -n keycloak get keycloaks/example-kc -o go-template='{{range .status.conditions}}CONDITION: {{.type}}{{"\n"}}  STATUS: {{.status}}{{"\n"}}  MESSAGE: {{.message}}{{"\n"}}{{end}}'
```

The second command is the one in the docs. When ready it prints `CONDITION: Ready` with `STATUS: true` and `HasErrors` with `STATUS: false` (docs). Ingress: by default the Operator creates a basic one for the hostname; set `spec.ingress.className` when the cluster has several ingress classes or runs OpenShift 4.12+. To bring your own ingress set `spec.ingress.enabled: false`, and point it at the Service `example-kc-service`.

### D4. Initial admin and what to do next

The Operator creates a **random** initial admin and stores it in the Secret `<CR name>-initial-admin` (here `example-kc-initial-admin`). Read it:

```powershell
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String((kubectl -n keycloak get secret example-kc-initial-admin -o jsonpath='{.data.username}')))
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String((kubectl -n keycloak get secret example-kc-initial-admin -o jsonpath='{.data.password}')))
```

```bash
kubectl -n keycloak get secret example-kc-initial-admin -o jsonpath='{.data.username}' | base64 --decode
kubectl -n keycloak get secret example-kc-initial-admin -o jsonpath='{.data.password}' | base64 --decode
```

Then follow section E (make a permanent admin, delete the temporary one; the docs say to change the default credentials and enable MFA before production). Realms as code: the `KeycloakRealmImport` resource ([03, section 9](03-realm-as-code.md#9-the-operators-keycloakrealmimport)). Upgrades: section F. Anyone who can create or edit these custom resources should be a namespace admin (docs): they can read Secrets of the namespace. Remove a test: `kubectl -n keycloak delete keycloak example-kc`, then the database objects and the namespace.

## E. The bootstrap admin: make it permanent and remove the temporary one

Facts (bootstrap-admin and configuration guides):

- Keycloak has **no default admin**. The first one is created from `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` (or the options `--bootstrap-admin-username` and `--bootstrap-admin-password`), **only at the initial start, when the `master` realm does not exist yet**. The default username is `temp-admin`. Without these variables the first admin can be created from the web form, but only from a local connection (hence the variables in containers).
- For automation a temporary **service account** can be created instead: `KC_BOOTSTRAP_ADMIN_CLIENT_ID` (default `temp-admin`) and `KC_BOOTSTRAP_ADMIN_CLIENT_SECRET`.
- The account is **temporary** by design: the admin console shows a warning banner, labels and log messages. "The account needs to be removed manually" after you have created permanent, more secure admin access.
- If the admin already exists and the variables are still set at a later start, the log shows an error about the failed creation and Keycloak ignores the values and starts normally. Remove the variables anyway: a password in an environment file is a secret you do not need to keep.

**Make a permanent admin** (admin console, realm `master`; the labels are the 26.x console's as I know them, not re-read in 26.8.2, so adapt if a button is named differently):

1. Sign in with the temporary admin. In the realm selector choose `master`.
2. **Users**, **Create new user**: a username (your own name, not `admin`), an e-mail address, and **Create**.
3. On the user's **Credentials** tab set a strong password and switch **Temporary** off.
4. On the **Role mapping** tab choose **Assign role** and assign the realm role **`admin`**. The server administration guide says users with the `admin` role in the `master` realm "are superusers and have full access to manage any realm", and that admin roles must be assigned explicitly (directly or through a group) even in `master`. The role `create-realm` only lets someone create realms; per-realm roles such as `manage-users`, `manage-clients` or `view-realm` of the clients named `<realm>-realm` give limited access to one realm.
5. Sign out and sign in as the new user. In the **account console** (`/realms/master/account`, **Signing in**) set up a second factor (an authenticator app or a passkey).
6. Back in the admin console, **Users**, open the temporary admin and **delete** it. Remove `KC_BOOTSTRAP_ADMIN_*` from `.env` and from the Compose file or the Kubernetes CR.

Keep a second permanent admin account whose credentials sit in your password manager: with only one, losing it means the recovery below.

**Recovering lost admin access** (bootstrap-admin guide): the dedicated command `bootstrap-admin` creates a new temporary admin user or service account. **All Keycloak nodes must be stopped**; give it the same database options as the server (it is "strongly recommended"), and `--optimized` for an optimized build. With the production stack, from its folder:

```powershell
docker compose stop keycloak
$env:PASS_VAR = "<a new strong password>"
docker compose run --rm -e PASS_VAR keycloak bootstrap-admin user --username tmpadm --password:env PASS_VAR --optimized
Remove-Item Env:PASS_VAR
docker compose start keycloak
```

```bash
docker compose stop keycloak
read -rs PASS_VAR && export PASS_VAR
docker compose run --rm -e PASS_VAR keycloak bootstrap-admin user --username tmpadm --password:env PASS_VAR --optimized
unset PASS_VAR
docker compose start keycloak
```

`docker compose run` starts a one-off container with the service's environment (so the database settings are there; `-e PASS_VAR` passes the variable from your shell), and everything after the service name is given to `kc.sh`. The syntax `--password:env PASS_VAR` is the guide's: it reads the password from the named environment variable instead of the command line. Not run. If the lost account was protected by OTP or another advanced method, the guide's route is a temporary **service account** (`bootstrap-admin service --client-id ... --client-secret:env=...`), then `kcadm.sh` to list and delete the user's credentials (`kcadm.sh get users/{userId}/credentials -r {realm}` and `kcadm.sh delete users/{userId}/credentials/{credentialId} -r {realm}`).

## F. Upgrade

Facts: the upgrading guide has you do these in order: **review the migration changes** from your version, upgrade the server, upgrade the adapters, upgrade the client libraries (released separately). The Operator guide says there is no downgrade after a database migration, so **back up the database first** (section G). Do not run two different versions against the same database at the same time (except in the rolling-upgrade procedure of the high-availability guides, which this page does not cover).

1. **Read the migration changes of every version between yours and the target.** For 26.8.2 the page lists breaking changes that matter for this guide:
   - **The Admin REST API checks the audience.** Bearer tokens must be issued for the Admin API: a new built-in client scope `kc-admin-api` adds the realm's Admin API URL as the audience and the API requires both the audience and the scope. On upgrade the scope is created in every realm and assigned to `admin-cli` and `security-admin-console`. **Your own clients and service accounts that call the Admin REST API (Terraform, scripts, `kcadm.sh` with a custom client) need the `kc-admin-api` scope**, otherwise their tokens get `401 Unauthorized`. Switching the check off (`--spi-admin--audience-check-enabled=false`) is "strongly discouraged".
   - **Protocol mapper changes need realm permission.** Creating, updating or deleting protocol mappers through the Admin REST API now needs permission to manage the realm (for example the `manage-realm` role), unless the realm lists the allowed mapper types for client administrators; dynamic client registration is restricted the same way.
   - Smaller items: a size limit on SAML SOAP requests, stricter checks of SAML assertions in the identity broker (bearer subject confirmation, `ProxyRestriction`), and the SAML adapter validating the issuer.
2. **Back up** (section G): the database dump, and your `.env` and configuration.
3. **Change the version** and rebuild. Production stack: set `KC_VERSION=<target>` in `.env`, then:

   ```text
   docker compose build --pull
   docker compose up -d
   docker compose logs --tail 60 keycloak
   ```

   `--pull` fetches the newer base image; the build step runs again because build options are frozen per image. The new container runs the database migration at start, then reports ready (`docker compose ps` shows `(healthy)`). Dev lab: change the tag in `compose.yaml`, then `docker compose pull` and `docker compose up -d`. Zip: unpack the new version next to the old, copy your `conf/keycloak.conf` and `providers/`, run `kc.sh build` and restart. Operator: first read the Operator's own migration notes, upgrade the Operator (and the image in the `Keycloak` resource only if you set one), keeping OLM on manual approval.
4. **Verify:** the admin console shows the server version (a **Server info** page; I did not re-read where in 26.8.2); sign in with a test client; a custom client that uses the Admin REST API still works (the audience scope above); the log has no migration errors.
5. **Clients and libraries:** upgrade the adapters and the Admin client libraries you use. Client libraries are released independently, and the downloads page listed JavaScript adapter 26.2.5 and Java client libraries 26.0.13 on 2026-12-11. The Node.js adapter's end of life was announced on the Keycloak news page on 2026-12-08, so do not start new work on it ([04b](04b-apis-and-server-apps.md)).

**Rollback** means restoring the database dump taken in step 2 and starting the old version: stop the stack, restore (section G), set the previous `KC_VERSION`, `docker compose build`, `docker compose up -d`. There is no other supported way back.

## G. Backup and restore

Two kinds of copies, for different jobs.

- **The database** is the real backup. Realms, clients, users and credentials live there (db guide and importExport guide); I found no separate key file in the guides I read. Use PostgreSQL tools (`pg_dump`, or continuous archiving), keep copies off the database host, and verify a restore.
- **A realm export** (JSON files) is a portable, reviewable copy of the configuration, good for moving a realm between servers and for Git. The docs are clear about its limits: "The import / export process has limitations to be used as a backup and restore mechanism. Consistency of an export is not guaranteed unless all Keycloak nodes are stopped prior to running the export. Exported data does not include user and admin events, persisted sessions, workflow state or revoked tokens."

Also keep: `.env` (in your secret store: a restored database needs the same database password), your Containerfile, Compose file and Caddyfile (in Git), and custom themes or provider JARs. The Caddy volume `caddy_data` holds certificates that Caddy can issue again; backing it up only saves rate limits.

**Back up the database** (a custom-format dump inside the container, then copied out; this avoids PowerShell 5.1 writing a redirected file as UTF-16, which would corrupt a binary dump). The service name is `postgres`; its environment variables hold the user and database names:

```text
docker compose exec postgres sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc -f /tmp/keycloak.dump'
docker compose cp postgres:/tmp/keycloak.dump ./keycloak.dump
docker compose exec postgres rm /tmp/keycloak.dump
```

**Restore** into the same setup (stop the writer first):

```text
docker compose stop keycloak
docker compose cp ./keycloak.dump postgres:/tmp/keycloak.dump
docker compose exec postgres sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists /tmp/keycloak.dump'
docker compose exec postgres rm /tmp/keycloak.dump
docker compose start keycloak
```

`--clean --if-exists` drops existing objects before recreating them. To restore into a brand-new empty stack, run `docker compose up -d postgres`, restore, then `docker compose up -d`. **Practise this once on a throwaway stack** before you need it: the commands were derived from the documented options of the PostgreSQL tools and not run.

**Export a realm** (the server must not run: the docs say the `export` and `import` commands are server launches that "are not designed to be run from the same machine as a running server instance", and all nodes should be stopped). `--optimized` skips the build check because the image is already built; the database options come from the service's environment:

```text
docker compose stop keycloak
docker compose run --name kc-export keycloak export --dir /tmp/export --users different_files --optimized
docker cp kc-export:/tmp/export ./export
docker rm kc-export
docker compose start keycloak
```

`--dir` writes one file per realm (`<realm>-realm.json`) and the users in files of 50 users by default (`<realm>-users-0.json` and so on; `--users-per-file` changes it, `--users skip` leaves users out, and `--realm <name>` exports one realm). Treat the folder as secret: the CLI export contains user data, and the docs state only that the *admin console* export masks passwords and client secrets, so assume the CLI export does not. Import it again with `kc.sh import` or at start ([03](03-realm-as-code.md)): `import` overrides existing realms by default (`--override true`) and the docs say all nodes must be stopped for that.

## H. Clean up a throwaway install

From the project folder. `-v` deletes the named volumes: the database and every realm are gone.

```text
docker compose down -v --remove-orphans
```

Check that nothing is left (each list should show only its header line); use the project name of the stack (`keycloak-guide-dev` or `keycloak-prod`):

```text
docker ps -a --filter "label=com.docker.compose.project=keycloak-prod"
docker volume ls --filter "label=com.docker.compose.project=keycloak-prod"
```

The folder with `.env`, `Caddyfile` and exports is yours to delete. Remove the images only if no other project uses them:

```text
docker image rm quay.io/keycloak/keycloak:26.8.2 code101/keycloak-optimized:26.8.2 docker.io/library/postgres:17-alpine docker.io/library/caddy:2
```

Quick-start container: `docker rm -f keycloak-guide`. Do not use a global `docker system prune` to clean up one project. Kubernetes: delete the custom resources, the database and the namespace (`kubectl delete namespace keycloak` removes the Operator too). Standalone: stop the service, then delete `/opt/keycloak`, the service file and `/etc/keycloak`.

Next: [02 HTTPS and reverse proxy](02-https-and-proxy.md).
