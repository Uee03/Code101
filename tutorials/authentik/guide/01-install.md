---
title: "Guide 01: Install Authentik (Compose, WSL 2 and Podman, Kubernetes), upgrade, back up, clean up"
verified: not yet run
updated: 2026-12-01
---

# Guide 01: Install Authentik

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Version used everywhere: **authentik 2026.8.7**, read from the official files on 2026-12-01. The guided lesson installs the same software with a slightly hardened Compose file; its steps 3 to 7 explain the differences ([lesson 01](../101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md)).

## A. Docker Compose (official file)

The docs call this method "for test setups and small-scale production setups". Requirements: a host with at least 2 CPU cores and 2 GB of RAM, and Docker Compose v2 (or Podman).

### A1. Make a folder and download the official file

Never run a file you have not read. The file is shown in full in A2. This download is the compose file of the **2026.8 documentation site**, whose default tag is the pinned 2026.8.7; the main site https://docs.goauthentik.io/compose.yml serves the newest release (2026.11.0 on 2026-12-08), which is what you use when you upgrade (E).

**Folder: `~/authentik-guide`** (Windows: `$HOME\authentik-guide`)

```powershell
New-Item -ItemType Directory -Force "$HOME\authentik-guide" | Out-Null
Set-Location "$HOME\authentik-guide"
curl.exe -fsSL https://version-2026-8.goauthentik.io/compose.yml -o compose.yml
```

```bash
mkdir -p ~/authentik-guide && cd ~/authentik-guide
curl -fsSL https://version-2026-8.goauthentik.io/compose.yml -o compose.yml
```

`curl.exe` and not `curl` in Windows PowerShell 5.1, where `curl` is an alias of another command. Expected: no output; the first line of `compose.yml` is `services:`. The folder name becomes the Compose **project name** (`authentik-guide`), which names the containers, network and volumes.

### A2. The official `compose.yml`, line by line

The docs say the file "statically references the latest version available at the time of downloading". The text below is the file as served for 2026.8.7 (the key order is the order of the download).

**File: `compose.yml`**

```yaml
services:
  postgresql:
    env_file:
    - .env
    environment:
      POSTGRES_DB: ${PG_DB:-authentik}
      POSTGRES_PASSWORD: ${PG_PASS:?database password required}
      POSTGRES_USER: ${PG_USER:-authentik}
    healthcheck:
      interval: 30s
      retries: 5
      start_period: 20s
      test:
      - CMD-SHELL
      - pg_isready -d $${POSTGRES_DB} -U $${POSTGRES_USER}
      timeout: 5s
    image: docker.io/library/postgres:16-alpine
    restart: unless-stopped
    volumes:
    - database:/var/lib/postgresql/data
  server:
    command: server
    depends_on:
      postgresql:
        condition: service_healthy
    env_file:
    - .env
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?secret key required}
    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
    ports:
    - ${COMPOSE_PORT_HTTP:-9000}:9000
    - ${COMPOSE_PORT_HTTPS:-9443}:9443
    restart: unless-stopped
    shm_size: 512mb
    volumes:
    - ./data:/data
    - ./custom-templates:/templates
  worker:
    command: worker
    depends_on:
      postgresql:
        condition: service_healthy
    env_file:
    - .env
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?secret key required}
    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
    restart: unless-stopped
    shm_size: 512mb
    user: root
    volumes:
    - /var/run/docker.sock:/var/run/docker.sock
    - ./data:/data
    - ./certs:/certs
    - ./custom-templates:/templates
volumes:
  database:
    driver: local
```

| Key | Meaning |
|---|---|
| `services:` | The three containers of the stack. There is no Redis service in this file. |
| `postgresql:` | The database. It holds every user, flow, setting and session (architecture page). |
| `env_file: - .env` | Passes every line of `.env` into the container as an environment variable. |
| `POSTGRES_DB`, `POSTGRES_USER` | Database name and user, from `PG_DB` and `PG_USER`, defaults `authentik`. `${NAME:-value}` means "use `NAME`, or `value` if it is empty". |
| `POSTGRES_PASSWORD: ${PG_PASS:?database password required}` | Password from `PG_PASS`. `${NAME:?text}` stops Compose with `text` when the variable is missing (typical message: `required variable PG_PASS is missing a value: database password required`). |
| `healthcheck` | Docker runs `pg_isready` every 30 s (5 retries, 5 s timeout, 20 s grace) to ask if the database is ready. `$$` escapes `$` so the container, not Compose, expands it. |
| `image: ...postgres:16-alpine` | PostgreSQL 16. The docs say authentik supports PostgreSQL 14 to 18. |
| `restart: unless-stopped` | Docker restarts the container after a crash or a reboot unless you stopped it. |
| `volumes: - database:...` | The named volume `database` keeps the data; it survives `down` but not `down -v`. |
| `server:` / `command: server` | The web and API process (core plus embedded outpost). |
| `depends_on ... service_healthy` | Start the server only after the database healthcheck passes. |
| `AUTHENTIK_POSTGRESQL__HOST` and the three other `AUTHENTIK_POSTGRESQL__*` | Tell authentik where the database is. Double underscores are intentional: they mean a sub-setting (configuration page). |
| `AUTHENTIK_SECRET_KEY` | Signs cookies. The docs: changing it invalidates active sessions. `:?` makes it mandatory. |
| `image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}` | The image. The tag defaults to the version at download time; you pin it in `.env` (A3). |
| `ports: ${COMPOSE_PORT_HTTP:-9000}:9000` and `...9443:9443` | Host port to container port for HTTP and HTTPS. Without a host address in front, Docker publishes on **all** network cards. |
| `shm_size: 512mb` | Size of shared memory in the container. |
| `volumes: ./data:/data` | Uploaded icons, backgrounds and CSV reports (architecture and backup pages). A bind mount: a folder next to the file. |
| `./custom-templates:/templates` | Optional custom e-mail templates. |
| `worker:` / `command: worker` | The background-task process: e-mail, notifications, blueprints, synchronisation. |
| `user: root` | The worker runs as root. The docs tie the Docker socket to this; see below. |
| `/var/run/docker.sock:/var/run/docker.sock` | Lets authentik deploy and manage **outposts** itself. Whoever controls the socket controls Docker: the docs name the risk, suggest a socket proxy, or removing the mount and deploying outposts manually. |
| `./certs:/certs` | Optional certificates imported from the file system; certificates are stored in the database once imported. |
| `volumes: database: driver: local` | Declares the named volume. |

### A3. Create `.env` with two generated secrets and a pinned version

`.env` holds the real secrets and must never be committed. The docs generate the two secrets with `openssl`; Windows PowerShell has no `openssl` by default, so this route uses the .NET random generator and writes hexadecimal text. PostgreSQL does not support passwords longer than 99 characters; both routes stay below that.

```powershell
function New-HexSecret([int]$Bytes) {
    $buffer = New-Object byte[] $Bytes
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $generator.GetBytes($buffer)
    $generator.Dispose()
    ($buffer | ForEach-Object { $_.ToString("x2") }) -join ""
}
Add-Content -Path .env -Value "PG_PASS=$(New-HexSecret 36)" -Encoding ascii
Add-Content -Path .env -Value "AUTHENTIK_SECRET_KEY=$(New-HexSecret 60)" -Encoding ascii
Add-Content -Path .env -Value "AUTHENTIK_TAG=2026.8.7" -Encoding ascii
Add-Content -Path .env -Value "COMPOSE_PORT_HTTP=127.0.0.1:9000" -Encoding ascii
Add-Content -Path .env -Value "COMPOSE_PORT_HTTPS=127.0.0.1:9443" -Encoding ascii
```

```bash
echo "PG_PASS=$(openssl rand -base64 36 | tr -d '\n')" >> .env
echo "AUTHENTIK_SECRET_KEY=$(openssl rand -base64 60 | tr -d '\n')" >> .env
printf '%s\n' "AUTHENTIK_TAG=2026.8.7" "COMPOSE_PORT_HTTP=127.0.0.1:9000" "COMPOSE_PORT_HTTPS=127.0.0.1:9443" >> .env
chmod 600 .env
```

| Line | Why |
|---|---|
| `PG_PASS`, `AUTHENTIK_SECRET_KEY` | The two mandatory secrets. Run the commands once: a second run adds duplicate keys; delete `.env` and start again. |
| `AUTHENTIK_TAG=2026.8.7` | **Pins the version.** The docs say each upgrade means downloading a new `compose.yml` that points to the newest version; with the tag in `.env` you decide when. |
| `COMPOSE_PORT_HTTP=127.0.0.1:9000` | Ports are written `${COMPOSE_PORT_HTTP:-9000}:9000`, so this becomes `127.0.0.1:9000:9000` (host address, host port, container port): only your own computer can reach it. Derived from the Compose short syntax; not run. Behind a reverse proxy on the same host this is what you want ([02](02-https-and-proxy.md)). For a public server without a proxy, set `COMPOSE_PORT_HTTP=80` and `COMPOSE_PORT_HTTPS=443` as the docs show, and prefer a proxy. |

Check the keys without printing the secrets:

```powershell
Select-String -Path .env -Pattern '^(PG_PASS|AUTHENTIK_SECRET_KEY)=' | ForEach-Object { $_.Line.Split('=')[0] }
```

```bash
grep -E '^(PG_PASS|AUTHENTIK_SECRET_KEY)=' .env | cut -d= -f1
```

Expected output (both): `PG_PASS` and `AUTHENTIK_SECRET_KEY`, one per line.

**Handling `.env` (and every secret file):**

- Keep it out of Git. In a repository add it to `.gitignore`, and commit a `.env.example` without secrets instead:

```powershell
Add-Content -Path .gitignore -Value ".env", "data/", "certs/" -Encoding ascii
```

```bash
printf '%s\n' ".env" "data/" "certs/" >> .gitignore
```

- On Linux and macOS only you should read it (`chmod 600 .env`, as above). On Windows keep it in your user profile.
- Never paste real values into chats, tickets or screenshots. If a secret leaks: a new `AUTHENTIK_SECRET_KEY` signs every user out (docs). A new database password needs `ALTER USER` inside PostgreSQL as well as a new `.env`, because the PostgreSQL image reads `POSTGRES_PASSWORD` only when the data directory is first created (behaviour of the `postgres` image).
- For production the hardening page recommends a **secret manager** instead of a plaintext environment file. The configuration page says a setting can also be read from a file with the `file://<path>` form, for example `AUTHENTIK_SECRET_KEY=file:///run/secrets/ak_key` (the automated-install variables are the exception).

### A4. Start it and check

```text
docker compose config -q
docker compose pull
docker compose up -d
docker compose ps
```

`config -q` parses the files and prints nothing when they are valid (exit code 0). `pull` downloads the images; `up -d` starts the three containers in the background. Typical `ps` output after a few minutes (the first start downloads images and prepares the database, so the server and worker can say `starting` for a while):

```text
NAME                            IMAGE                                COMMAND   SERVICE      STATUS
authentik-guide-postgresql-1    docker.io/library/postgres:16-alpine  ...       postgresql   Up 2 minutes (healthy)
authentik-guide-server-1        ghcr.io/goauthentik/server:2026.8.7   ...       server       Up 2 minutes (healthy)
authentik-guide-worker-1        ghcr.io/goauthentik/server:2026.8.7   ...       worker       Up 2 minutes (healthy)
```

Readiness, from the monitoring page: `/-/health/live/` answers 200 while the server runs and `/-/health/ready/` answers 200 when it can reach PostgreSQL. The worker can be checked with `ak healthcheck` ("checks that the worker process is running and responding").

```powershell
(Invoke-WebRequest -UseBasicParsing http://localhost:9000/-/health/ready/).StatusCode
docker compose exec worker ak healthcheck
```

```bash
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/-/health/ready/
docker compose exec worker ak healthcheck
```

Expected: `200` (the docs say HTTP 200) and no error from `ak healthcheck`. If the port is in use, Docker prints a typical message such as `Bind for 127.0.0.1:9000 failed: port is already allocated`: stop what uses it or change `COMPOSE_PORT_HTTP`.

### A5. First run: the initial setup flow

Open this address. **The final slash matters:** without it the docs say you get `Not Found`.

```text
http://localhost:9000/if/flow/initial-setup/
```

Enter an e-mail address and a strong password for the default administrator `akadmin`, then click **Admin interface** at the top (it lives at `/if/admin/`). If the page does not load, restart the containers first; as a last resort the docs set the password from the command line (it bypasses the setup flow):

```text
docker compose exec server ak changepassword akadmin
```

**Unattended installs.** The worker reads `AUTHENTIK_BOOTSTRAP_PASSWORD_HASH` (preferred), `AUTHENTIK_BOOTSTRAP_PASSWORD`, `AUTHENTIK_BOOTSTRAP_TOKEN` and `AUTHENTIK_BOOTSTRAP_EMAIL` on the **first start only**, which skips the setup flow. They cannot use the `file://` form. Create a hash with `docker compose run --rm server hash_password`. In a `.env` file wrap the hash in single quotes (it contains `$`).

### A6. What the unmodified file does that you may not want

- It publishes 9000 and 9443 on all network cards unless you set the loopback values above.
- The worker runs as root and has the Docker socket (see the table). If you do not use authentik-managed outposts, remove the socket line and `user: root`, and deploy outposts manually (docs: manual deployment with Docker Compose or Kubernetes). The lesson's file removes both.
- `./data` and `./certs` are folders next to the file. They are created by Docker; back them up (F) and keep them out of Git.
- Optional but recommended: global e-mail settings ([05](05-beyond-oidc.md) and [06](06-operate-and-harden.md)). The docs recommend them for alerts and release notices.

## B. Docker on WSL 2, and Podman

**Docker Desktop on Windows.** Use the WSL 2 backend. Per the Docker documentation: you need WSL 2.1.5 or newer (the latest is better); uninstall any Docker Engine installed inside a WSL distribution before installing Docker Desktop (running both can conflict); then `docker` commands work from any Windows terminal, no Linux distribution required. Enabling WSL integration for a distribution also gives you `docker` in that distribution's terminal. Run everything in this guide from either side. Check the memory of the Docker VM against the 2 GB minimum:

```text
docker info --format "{{.MemTotal}}"
```

The value is in bytes. The repository's [SETUP](../../../docs/SETUP.md) page explains how to cap WSL memory with a `.wslconfig` file; do not cap it below what authentik needs. Linux hosts need no WSL: install Docker Engine on the host, as the course setup page says.

**Podman.** The install page lists "Podman or Docker Compose (Compose v2)" as requirements. `podman compose` is a thin wrapper around an external compose provider (`docker-compose` or `podman-compose`; Podman docs), so the commands in this guide work as `podman compose ...` when a provider is installed. I found no Podman-specific authentik instructions (at the tag 2026.8.7 the Docker Compose install page mentions Podman only in its requirements line and no page has Podman in its name; that is all the documentation says, so Podman notes stay general and **not verified**): the Docker socket mount of the worker uses Docker's socket path, so remove it (the authentik docs allow that and describe manual outposts), expect rootless Podman to need `:Z` on bind mounts where SELinux is on (a general Podman rule, not authentik documentation), and test everything, including the healthchecks, on your setup.

## C. Kubernetes with the official Helm chart

Requirements (docs): Kubernetes and Helm. The chart is `authentik/authentik`; its chart version equals the application version (2026.8.7 on 2026-12-01, from the chart's `Chart.yaml`). The database migrations run automatically at startup.

### C1. The minimal `values.yaml` from the docs

```yaml
authentik:
    secret_key: "PleaseGenerateASecureKey"
    # This sends anonymous usage-data, stack traces on errors and
    # performance data to sentry.io, and is fully opt-in
    error_reporting:
        enabled: true
    postgresql:
        password: "ThisIsNotASecurePassword"

server:
    ingress:
        # Specify kubernetes ingress controller class name
        ingressClassName: nginx | traefik | kong
        enabled: true
        hosts:
            - authentik.domain.tld

postgresql:
    enabled: true
    auth:
        password: "ThisIsNotASecurePassword"
```

This is the docs' example for a test setup. Replace the two passwords and the secret key with generated values; the docs generate passwords with `pwgen -s 50 1` or `openssl rand 60 | base64 -w 0`. Set `ingressClassName` to one controller name (the `nginx | traefik | kong` in the example is a choice, not a value). `error_reporting.enabled` is opt-in and sends data to sentry.io: turn it off unless you want that. The bundled PostgreSQL (`postgresql.enabled: true`) is "intended for demonstration and test environments" (docs).

### C2. A production-leaning variant: secrets in a Kubernetes Secret, external PostgreSQL

Not run; it combines documented settings. For production the docs say to use "a separately managed PostgreSQL installation" (for example CloudNativePG or the Zalando operator) and then to configure authentik with the PostgreSQL settings. Create the secret first (generate the values as in A3; in PowerShell define `New-HexSecret` from A3 first):

```powershell
kubectl create namespace authentik
kubectl -n authentik create secret generic authentik-secrets "--from-literal=secret-key=$(New-HexSecret 60)" "--from-literal=pg-password=<the password of your database user>"
```

```bash
kubectl create namespace authentik
kubectl -n authentik create secret generic authentik-secrets \
  --from-literal=secret-key="$(openssl rand -base64 60 | tr -d '\n')" \
  --from-literal=pg-password='<the password of your database user>'
```

**File: `values.yaml`**

```yaml
global:
  env:
    - name: AUTHENTIK_SECRET_KEY
      valueFrom:
        secretKeyRef:
          name: authentik-secrets
          key: secret-key
    - name: AUTHENTIK_POSTGRESQL__PASSWORD
      valueFrom:
        secretKeyRef:
          name: authentik-secrets
          key: pg-password
    - name: AUTHENTIK_POSTGRESQL__SSLMODE
      value: verify-full

authentik:
  postgresql:
    host: postgres-rw.databases.svc.cluster.local
    name: authentik
    user: authentik
    port: 5432

postgresql:
  enabled: false

server:
  ingress:
    enabled: true
    ingressClassName: nginx
    hosts:
      - sso.example.com
    tls:
      - secretName: authentik-tls
        hosts:
          - sso.example.com
```

| Block | Why |
|---|---|
| `global.env` with `secretKeyRef` | The chart's `values.yaml` (chart tag `authentik-2026.8.7`, `global.env`, empty by default) takes Kubernetes `env` entries, including `valueFrom.secretKeyRef`, and applies them to all deployments (not the GeoIP one). The secret never sits in the values file or in Git. |
| `AUTHENTIK_POSTGRESQL__SSLMODE: verify-full` | The documented default is **`disable`**: `authentik/lib/default.yml` at the tag says `sslmode: disable` and the hardening page says the same ("defaults to `disable`, which validates no certificate at all"). The configuration page at the tag wrongly lists `verify-ca` as the default; trust the source and the hardening page, and set the mode explicitly. `verify-ca` and `verify-full` need `AUTHENTIK_POSTGRESQL__SSLROOTCERT` (a mounted CA file). The Compose file of chapter A has no TLS on its database, so `disable` is what makes it work. |
| `authentik.postgresql.*` | Host, database, user and port of your own PostgreSQL (the host is an example). The chart default host is `<release>-postgresql`, which exists only with the bundled database. |
| `postgresql.enabled: false` | Do not install the bundled demo database (this is also the chart default at the chart tag `authentik-2026.8.7`, although the docs page talks about a database "installed by default"). |
| `server.ingress` | The ingress of the docs example plus a `tls` list from the chart's `values.yaml`; `secretName` is a TLS secret you or cert-manager create. |

**An empty `authentik.secret_key` with the key in `global.env`** (read in the chart at the tag `authentik-2026.8.7`, not run): `values.yaml` ships `authentik.secret_key: ""`, the template has no `required` check for it, and `templates/_helpers.tpl` (`authentik.env`) writes an `AUTHENTIK_*` entry into the chart's Secret only when its value is non-empty. So an empty `secret_key` simply leaves `AUTHENTIK_SECRET_KEY` out of that Secret, and the variable from `global.env` is the only one the pods see. If a pod still reports a missing key, use `authentik.existingSecret.secretName` (the secret must contain keys that match the configuration option names) or set `authentik.secret_key` from your deployment pipeline.

If your cluster supports the **Gateway API**, replace `server.ingress` with `server.route.main` (`enabled`, `hostnames`, `parentRefs` naming a `Gateway` you create yourself); the chart creates only the `HTTPRoute`, and its values file calls this an early beta.

### C3. Install and check

```text
helm repo add authentik https://charts.goauthentik.io
helm repo update
helm upgrade --install authentik authentik/authentik -n authentik -f values.yaml --version 2026.8.7
kubectl -n authentik get pods
```

Expected after a few minutes (typical; names depend on the release name): pods `authentik-server-...` and `authentik-worker-...` in `Running`. Then open `https://sso.example.com/if/flow/initial-setup/`. Facts to plan around: the chart mounts no storage for uploads by default (configure `global.volumes` and `global.volumeMounts`, or S3; see the docs' file storage page); server and worker are stateless and can scale (high-availability and autoscaling pages); the Prometheus metrics port is 9300. Blueprints: the chart can mount ConfigMaps or Secrets whose keys end in `.yaml` (`blueprints.configMaps`, `blueprints.secrets`; [03](03-blueprints.md)).

Lock-out recovery on Kubernetes: `kubectl exec -it deployment/authentik-worker -c worker -- ak create_recovery_key 10 akadmin` (docs).

## D. Other options, and what "bare metal" means

- **AWS:** an official CloudFormation template with an ECS-based stack and an RDS PostgreSQL database; you need an issued ACM certificate for your domain first (AWS install page).
- **DigitalOcean:** the repository README links an official Marketplace app.
- **Bare metal** here means running authentik directly on a host without containers. At the tag 2026.8.7 there is **no bare-metal installation page**: `website/docs/install-config/install/` holds exactly three pages (Docker Compose, Kubernetes, AWS), and the repository README adds DigitalOcean. The developer documentation describes a development environment, which is not a production install. So the stance is **not documented**: the documented ways to run it are containers; treat a non-container production install as unsupported unless the maintainers tell you otherwise.
- **Air-gapped** installs have their own page ("Air-gapped environments"); **high availability** is covered by stateless server and worker replicas plus PostgreSQL replication (docs).

## E. Upgrade (every time, in this order)

Facts from the Upgrade page: authentik checks hourly for a newer stable release and raises an `update_available` event; **downgrading is not supported**; read the release notes of the target version; back up PostgreSQL first; upgrades follow the sequence of major releases and **must not skip** one; first move to the latest `.x` patch of your current `major.minor`; outposts must match the server version.

1. **Read** the release notes of the target version (https://docs.goauthentik.io/releases/): breaking changes and manual steps are listed there. Make this a habit before every upgrade, also for patches.
2. **Back up** (section F). Take a PostgreSQL dump and the data folder.
3. **Plan the steps.** Example from the docs: from 2025.2.1 go to the latest 2025.2.x, then the latest 2025.4.x, then 2025.6.x. The same rule applies here: one release step at a time (for example 2026.5, then 2026.8).
4. **Get the new Compose file and compare it with yours**, so changes to services or variables are not missed:

```powershell
curl.exe -fsSL https://docs.goauthentik.io/compose.yml -o compose.new.yml
Compare-Object (Get-Content compose.yml) (Get-Content compose.new.yml)
```

```bash
curl -fsSL https://docs.goauthentik.io/compose.yml -o compose.new.yml
diff compose.yml compose.new.yml
```

   The only expected difference is the default tag. If you customised the file, merge the changes by hand; otherwise replace it (`mv compose.new.yml compose.yml`; Windows: `Move-Item -Force compose.new.yml compose.yml`).
5. **Set the new tag** in `.env` (`AUTHENTIK_TAG=<target>`), then:

```text
docker compose pull
docker compose up -d
```

6. **Verify:** the Admin interface, **Dashboards > Overview**, shows the version. If it did not change, search the server logs for `migration inconsistency` (docs): if found, restore your backup and upgrade in sequence. If admin pages are slower after the upgrade, the docs suggest refreshing the PostgreSQL statistics:

```text
docker compose exec postgresql sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "ANALYZE;"'
```

7. **Upgrade outposts** to the same version, in the same maintenance window.
8. **Kubernetes:** `helm repo update`, then `helm upgrade authentik authentik/authentik -n authentik -f values.yaml --version <target>`.

**Rollback** means restoring the database dump taken in step 2 and starting the old tag: stop the stack, restore (F), set the previous `AUTHENTIK_TAG`, `docker compose up -d`. There is no other supported way back.

## F. Backup and restore

Facts (Backup and restore page): the PostgreSQL database is the most important part: it holds users, policies, flows and configuration, and without it authentik cannot be restored. Use PostgreSQL tools (`pg_dump`, `pg_dumpall` or continuous archiving), exclude the system databases `template0` and `template1`, keep backups off the database host, and verify a restore. Also back up the static directories: `/data` (icons, backgrounds, uploads, CSV reports; not needed with S3), `/certs` (only if you rely on certificate files), `/custom-templates` (if you changed the look) and `/blueprints` (custom blueprints; optional but recommended).

**Back up** (a custom-format dump inside the container, then copied out; this avoids PowerShell 5.1 writing a redirected file as UTF-16, which would corrupt a binary dump):

```text
docker compose exec postgresql sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc -f /tmp/authentik.dump'
docker compose cp postgresql:/tmp/authentik.dump ./authentik.dump
docker compose exec postgresql rm /tmp/authentik.dump
```

Add the folders: `./data`, and `./certs` and `./custom-templates` if used (copy them, or archive them with `tar` or `Compress-Archive`). Store the copy somewhere else, and **keep `.env` in your secret store**: a restored database needs the same `AUTHENTIK_SECRET_KEY` to keep existing sessions valid (docs: a new key invalidates active sessions).

**Restore** into the same setup (stop the writers first):

```text
docker compose stop server worker
docker compose cp ./authentik.dump postgresql:/tmp/authentik.dump
docker compose exec postgresql sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists /tmp/authentik.dump'
docker compose exec postgresql rm /tmp/authentik.dump
docker compose start server worker
```

`--clean --if-exists` drops existing objects before recreating them. To restore into a brand-new empty stack, start only `postgresql` first (`docker compose up -d postgresql`), restore, then start the rest. Verify before you reconnect users (docs: verify that the restored database is complete). **Practise this once on a throwaway stack**, before you need it: the commands above were derived from the documented options of the PostgreSQL tools and not run.

Major PostgreSQL upgrades have their own pages (Upgrade PostgreSQL on Docker Compose and on Kubernetes); do not change the image tag of the database casually.

## G. Clean up a throwaway install

From the project folder. `-v` deletes the named volumes, that is the database: all users and settings are gone.

```text
docker compose down -v --remove-orphans
```

Check that nothing is left (each list should show only its header line):

```text
docker ps -a --filter "label=com.docker.compose.project=authentik-guide"
docker volume ls --filter "label=com.docker.compose.project=authentik-guide"
```

The bind-mounted folders are not Docker volumes: delete `data`, `certs` and `custom-templates` yourself if you do not want them, and `.env`. Remove the images only if no other project uses them:

```text
docker image rm ghcr.io/goauthentik/server:2026.8.7 docker.io/library/postgres:16-alpine
```

Do not use a global `docker system prune` to clean up one project. Kubernetes: `helm uninstall authentik -n authentik`, then delete the PVCs of the bundled database (if you used it) and the namespace.

Next: [02 HTTPS and reverse proxy](02-https-and-proxy.md).
