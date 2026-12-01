---
title: "Guide 02: HTTPS and a reverse proxy for Authentik"
verified: not yet run
updated: 2026-12-01
---

# Guide 02: HTTPS and a reverse proxy

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [01 Install](01-install.md). Sources: the authentik *Reverse proxy*, *Configuration* and *Hardening* pages, the Caddy `reverse_proxy` and *Automatic HTTPS* pages (all read 2026-12-01).

## 1. Why HTTPS, and when plain HTTP is fine

An identity provider handles passwords, session cookies and tokens. Over plain HTTP anyone on the network path can read or change them. The authentik docs ask for a modern TLS configuration at the proxy, and they list HSTS (`Strict-Transport-Security`) once every host under the domain is served over HTTPS. The OIDC clients you will connect also care: the Angular library used in [04a](04a-clients-spa-mobile-desktop.md) only allows plain HTTP for `localhost` by default (`requireHttps: 'remoteOnly'`), and `openid-client` refuses HTTP endpoints unless you opt in.

| Where | HTTP allowed? |
|---|---|
| Your laptop, `http://localhost:9000`, throwaway data | **Yes.** This is what the lesson does. |
| A server other people sign in to | **No.** Terminate TLS at a reverse proxy with a real certificate. |
| Between the proxy and authentik on the same trusted host or private network | Acceptable (the docs' Traefik example does it and says only trusted containers may share that network); for anything else the docs describe an HTTPS upstream on port 9443 with a certificate that matches the host name. |

## 2. What the proxy must do (official)

When authentik sits behind a proxy, the proxy must set these headers from the original request and **overwrite** any copy sent by the client:

| Header | Why authentik needs it |
|---|---|
| `X-Forwarded-Host` or `Host` | The host the client asked for: security checks, URL building, WebSocket handshakes, outposts. |
| `X-Forwarded-Proto` | `http` or `https` of the original connection. Without `https` authentik builds `http://` links and the browser blocks mixed content. |
| `X-Forwarded-For` | The client IP address (reputation policies, GeoIP, audit log). |
| `Connection: Upgrade` and `Upgrade: WebSocket` | Outposts use WebSockets. The proxy must speak HTTP/1.1 or newer; HTTP/1.0 proxies are not supported. |

**Trusted proxy networks.** authentik accepts these headers (except `Connection` and `Upgrade`) only from trusted source addresses. The default list of `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` is `127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fe80::/10` and `::1/128`. Setting the variable **replaces** the list. The hardening page says the default is broader than most deployments need: narrow it to your proxies, otherwise any client that can reach authentik directly from a listed range can spoof its IP address.

```dotenv
# in .env: the address range the proxy connects from (example for a Docker network)
AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS=172.18.0.0/16
```

Docker's default address pools lie inside `172.16.0.0/12` and `192.168.0.0/16`, so a proxy container on the Compose network is trusted without any change. Use `docker network inspect <project>_default` to read the real subnet before you narrow the list.

## 3. Caddy: the smallest working setup

Caddy obtains and renews certificates for public DNS names by itself ("Caddy serves public DNS names over HTTPS using certificates from a public ACME CA such as Let's Encrypt or ZeroSSL" and redirects HTTP to HTTPS; Caddy docs). Its docs list the requirements: your DNS A/AAAA records point to your server, ports 80 and 443 are open and reach Caddy, and the data directory is writable and persistent. For `reverse_proxy`, Caddy passes the `Host` header through and sets `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` itself, ignoring incoming values of these three unless you configure `trusted_proxies`. That matches what authentik asks for.

Add Caddy to the same Compose project as authentik. Two files next to `compose.yml`:

**File: `Caddyfile`**

```text
sso.example.com {
	reverse_proxy server:9000
}
```

| Line | Meaning |
|---|---|
| `sso.example.com {` | The site address. A public DNS name makes Caddy request a certificate for it. Replace with your host name. |
| `reverse_proxy server:9000` | Forward every request to the Compose service `server` on its container port 9000 (HTTP). Compose gives services a DNS name equal to the service name. |

**File: `compose.override.yml`** (Docker Compose reads a file with this name next to `compose.yml` automatically, so `docker compose up -d` needs no extra `-f` options)

```yaml
services:
  caddy:
    image: docker.io/library/caddy:2
    restart: unless-stopped
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./Caddyfile:/etc/caddy/Caddyfile:ro
      - caddy_data:/data
      - caddy_config:/config
volumes:
  caddy_data:
  caddy_config:
```

| Key | Meaning |
|---|---|
| `image: ...caddy:2` | The official image, pinned to major version 2. For production pin a full version. |
| `ports: "80:80"`, `"443:443"` | The only ports exposed to the internet. Caddy's docs require that ports 80 and 443 are open externally and reach Caddy. |
| `./Caddyfile:/etc/caddy/Caddyfile:ro` | The config file, read-only. |
| `caddy_data:/data` | The image provides two mount points, `/data` and `/config`; the image docs call it "very important" to persist the data directory (certificates and keys live there). Do not delete this volume casually. |
| `caddy_config:/config` | Convenience; persistence is optional. |

Keep authentik itself off the public network: in `.env` use `COMPOSE_PORT_HTTP=127.0.0.1:9000` and `COMPOSE_PORT_HTTPS=127.0.0.1:9443` (as in [01 A3](01-install.md)) so only the proxy and you on the host can reach it. Add the public base address as a bootstrap value (see section 6):

```dotenv
AUTHENTIK_WEB__BASE_URL=https://sso.example.com
```

Start and check:

```text
docker compose config -q
docker compose up -d
docker compose logs --tail 30 caddy
```

Typical result: Caddy's log lines about obtaining a certificate for your host name (the exact wording differs). Then:

```powershell
Invoke-RestMethod https://sso.example.com/-/health/live/ | Out-Null; "reachable over HTTPS"
```

```bash
curl -sI https://sso.example.com/-/health/live/ | head -n 1
```

Expected: a status line with `200` (the docs: `/-/health/live/` answers 200 while authentik runs). Open `https://sso.example.com/if/flow/initial-setup/` for the first run. WebSockets: authentik says outposts use them (and requires `Connection: Upgrade` and `Upgrade: WebSocket` to be passed on). Caddy's `reverse_proxy` page confirms: "The proxy also supports WebSocket connections, performing the HTTP upgrade request then transitioning the connection to a bidirectional tunnel", so the Caddyfile above needs no WebSocket-specific line. One detail from the same page: Caddy closes WebSocket connections on a config reload by default (`stream_close_delay` changes that), so an external outpost may reconnect after you reload Caddy. Not run; if an external outpost shows as disconnected, test it first. The embedded outpost runs inside the server and does not go through your proxy.

**Caddy for local HTTPS on your laptop** is possible too (Caddy serves `localhost` over HTTPS with a locally trusted certificate and may ask for a password to install its root certificate; Caddy docs), but it is not needed for the lesson.

## 4. nginx (from the official page)

The authentik docs give an nginx file that proxies to the HTTPS listener on port 9443. They add: to proxy to the HTTP listener instead, change the upstream port to `9000` and `proxy_pass https://authentik;` to `proxy_pass http://authentik;`. This is that file with the documented change (nginx on the same host as authentik, authentik published on `127.0.0.1:9000`):

**File: `/etc/nginx/conf.d/authentik.conf`**

```nginx
# Upstream where your authentik server is hosted.
upstream authentik {
    server 127.0.0.1:9000;
    # Improve performance by keeping some connections alive.
    keepalive 10;
}

# Upgrade WebSocket if requested, otherwise use keepalive
map $http_upgrade $connection_upgrade_keepalive {
    default upgrade;
    ''      '';
}

server {
    # HTTP server config
    listen 80;
    listen [::]:80;
    server_name sso.domain.tld;
    # 301 redirect to HTTPS
    return 301 https://$host$request_uri;
}
server {
    # HTTPS server config
    listen 443 ssl http2;
    listen [::]:443 ssl http2;
    server_name sso.domain.tld;

    # TLS certificates
    ssl_certificate /etc/letsencrypt/live/domain.tld/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/domain.tld/privkey.pem;
    add_header Strict-Transport-Security "max-age=63072000" always;

    # Proxy authentik
    location / {
        proxy_pass http://authentik;
        proxy_http_version 1.1;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header Host $http_host;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection $connection_upgrade_keepalive;
    }
}
```

| Part | Meaning |
|---|---|
| `upstream authentik` and `keepalive 10` | Where authentik listens; reuse some connections. |
| `map ... $connection_upgrade_keepalive` | Sets `Connection: upgrade` only when the client asked for an upgrade (WebSockets). |
| First `server` block | Redirects all HTTP to HTTPS. |
| `listen 443 ssl http2` | TLS listener. This line is verbatim from the docs; newer nginx versions may print a deprecation warning for the `http2` parameter, which is a note about nginx, not about authentik. |
| `ssl_certificate*` | Your certificate files (here the example paths of Let's Encrypt). |
| `add_header Strict-Transport-Security` | HSTS, as the docs show: only when every host of the domain is HTTPS. |
| `proxy_http_version 1.1` | Required for WebSockets and keep-alive. |
| `proxy_set_header X-Forwarded-Proto $scheme` | Tells authentik the original scheme (`https`). |
| `proxy_set_header X-Forwarded-For ...` | Client address chain. |
| `proxy_set_header Host $http_host` | The original host with port, if any. |
| `Upgrade` and `Connection` | WebSocket upgrade. |

nginx on the host reaches a Docker-published port; the address authentik then sees is not the client's. If client IPs in the audit log are wrong, or the page loops, read section 7 and set `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` to the address you find in the logs.

## 5. Traefik (from the official page)

The docs' example uses Traefik's Docker provider with Compose labels. It assumes Traefik already has an entry point named `websecure` with TLS and a valid certificate for your host name, and that Traefik and authentik share a Docker network. Add the labels to the `server` service (in `compose.override.yml`; replace `sso.domain.tld`):

```yaml
services:
  server:
    labels:
      traefik.enable: "true"
      traefik.http.routers.authentik.rule: "Host(`sso.domain.tld`)"
      traefik.http.routers.authentik.entrypoints: websecure
      traefik.http.routers.authentik.service: authentik
      traefik.http.services.authentik.loadbalancer.server.port: "9000"
```

| Label | Meaning |
|---|---|
| `traefik.enable` | Include this container. |
| `...routers.authentik.rule` | Route requests for this host name. |
| `...routers.authentik.entrypoints: websecure` | Only on the TLS entry point. |
| `...services.authentik.loadbalancer.server.port: "9000"` | Send plain HTTP to port 9000. |

From the docs: Traefik terminates TLS and forwards over HTTP on 9000, sets the forwarded headers and passes WebSocket upgrades through without extra configuration. Traffic on 9000 is unencrypted, so attach only trusted containers to the shared network, and if Traefik should be the only way in, remove the `9000` and `9443` port mappings. If the container is on more than one network, name the one Traefik should use (`traefik.docker.network` label). **If Traefik also protects other apps with authentik forward auth, do not apply that middleware to authentik's own router**: it causes a redirect loop. To encrypt the hop, route to port 9443 and give the brand a web certificate that covers your host name (the docs show the `serversTransport` settings).

## 6. The `AUTHENTIK_` settings that matter behind a proxy

| Variable | Default (docs) | Use |
|---|---|---|
| `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` | the six private ranges above | Narrow to your proxy addresses. Replaces the list. |
| `AUTHENTIK_LISTEN__HTTP` / `AUTHENTIK_LISTEN__HTTPS` | `[::]:9000` / `[::]:9443` | Container listen addresses; empty value disables a listener. |
| `COMPOSE_PORT_HTTP` / `COMPOSE_PORT_HTTPS` | `9000` / `9443` | Compose variables (not `AUTHENTIK_`): host side of the published ports. |
| `AUTHENTIK_WEB__BASE_URL` | empty (2026.8.0 and later) | Scheme and host only, no path. Copied into the **Base URL** system setting on first start if that is empty. The docs say it is currently unused until it becomes required, starting with 2026.11. Setting it now is harmless. |
| `AUTHENTIK_WEB__PATH` | `/` | Serve under a sub path such as `/authentik/` (leading and trailing slash). The base URL stays host only. |
| `AUTHENTIK_COOKIE_DOMAIN` | the domain you access authentik under | Set only when you need the session cookie on a parent domain, for example for forward auth on several sub domains. |
| `AUTHENTIK_LOG_LEVEL` | `info` | Never `trace` in production: it can put session cookies in logs. |

Also from the docs: some hosting providers and proxies challenge or block server-to-server requests. **CDNs, web application firewalls and bot protection must let the OpenID configuration and JWKS endpoints through** (they contain only public keys); an interactive challenge there makes clients fail to validate tokens. If you see `403 Forbidden`, read the proxy log and add a narrow rule for those endpoints rather than disabling protection for the whole deployment. Optional: cache `/static/*` at the proxy (not authentication pages, API responses or `/files/`).

## 7. Check it, and read the symptoms

```powershell
Invoke-RestMethod https://sso.example.com/application/o/<slug>/.well-known/openid-configuration | Select-Object issuer, jwks_uri
```

```bash
curl -s https://sso.example.com/application/o/<slug>/.well-known/openid-configuration
```

Expected (once the application exists): `issuer` is `https://sso.example.com/application/o/<slug>/` and starts with **https**. If it says `http://`, authentik does not trust the proxy's `X-Forwarded-Proto`. Symptoms from the official troubleshooting section:

| Symptom | Likely cause (docs) | Check |
|---|---|---|
| Endless loading indicator, a generic authentication error, or a browser message about blocked mixed content | authentik reads an HTTPS request as HTTP | Browser developer tools: is an `http://` authentik URL loaded from an `https://` page? Does the proxy send `X-Forwarded-Proto: https`? Is the proxy's source address in `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS`? |
| Wrong client IP in the logs | The proxy address is not trusted | Same list. |
| `502 Bad Gateway` from Traefik | Wrong port or scheme (9000 with HTTP or 9443 with HTTPS), or no shared network | Match port and scheme; check the networks. |
| CSRF error when saving an object in the admin interface | Wrong `Host` or `Origin` header | Open `https://sso.example.com/api/v3/admin/system/` (signed in as admin): `HTTP_HOST` must equal your domain and contain no port; the `Origin` header of the failing POST (browser developer tools, Network) must match too. |
| Outpost or proxy-provider connection broken | WebSocket upgrade headers missing or proxy older than HTTP/1.1 | Add the `Upgrade` and `Connection` headers. |

Next: [03 Blueprints](03-blueprints.md).
