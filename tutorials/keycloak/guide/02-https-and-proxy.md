---
title: "Guide 02: HTTPS, the hostname and a reverse proxy for Keycloak"
verified: not yet run
updated: 2026-12-11
---

# Guide 02: HTTPS, the hostname and a reverse proxy

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [01 Install](01-install.md). Sources: the Keycloak server guides *Configuring the hostname (v2)*, *Configuring a reverse proxy*, *Configuring TLS*, *Configuring the Management Interface*, *Health checks*, *Configuring Keycloak for production* and *Running Keycloak in a container* (all read 2026-12-11, version 26.8.2), the Caddy `reverse_proxy` and *Automatic HTTPS* pages. The nginx, Traefik and Cloudflare snippets are the author's, written from those proxies' documented behaviour and the Keycloak rules, and **not run**; the Keycloak rules they implement are quoted from the guides.

## 1. Why HTTPS, and when plain HTTP is fine

An identity provider handles passwords, session cookies and tokens. Over plain HTTP anyone on the network path can read or change them. The Keycloak guide says it plainly: "For production environments, you should never expose Keycloak endpoints through HTTP". Production mode (`start`) therefore refuses to start without a hostname and HTTPS (configuration guide). The OIDC clients you will connect also care: browsers only treat `localhost` as a secure context over HTTP, and several client libraries refuse HTTP endpoints unless you opt in (see [04a](04a-clients-spa-mobile-desktop.md)).

| Where | HTTP allowed? |
|---|---|
| Your laptop, `http://localhost:8080`, throwaway data, `start-dev` | **Yes.** This is what the quick start and the dev lab do. |
| A server other people sign in to | **No.** Terminate TLS at a reverse proxy with a real certificate (this page, section 3) or give Keycloak the certificate (section 4). |
| Between the proxy and Keycloak on the same trusted host or a private network | Acceptable, and the official "edge termination": the guide says it is "generally considered less secure than re-encrypt", and requires that only the proxy can reach Keycloak. Re-encrypt adds TLS on that hop. |
| The management port 9000 inside a private network | Plain HTTP is fine if nothing outside can reach it. Never publish it (section 5). |

## 2. The hostname options in Keycloak 26

The guide's title says "(v2)": this is the only hostname model described for 26.x. The old options of the previous model (such as `hostname-url`, `hostname-admin-url`, `hostname-strict-https` and `proxy=edge`) are not in the 26.8.2 option tables I read; I did not look up the release that removed them, so do not use them. The guide opens with the reason for the whole page: "By default, Keycloak mandates the configuration of the `hostname` option and does not dynamically resolve URLs. This is a security measure": Keycloak publishes its own URLs (the discovery document, password-reset links in e-mails), so a hostname taken from a request header would let an attacker plant a fake domain in those links.

| Environment variable | CLI option | Meaning (from the guides) | Default |
|---|---|---|---|
| `KC_HOSTNAME` | `--hostname` | The address at which the server is exposed. A **full URL** (`https://sso.example.com`, with scheme, optional port and path) fixes everything; a bare host name (`sso.example.com`) fixes only the host and takes scheme, port and path from the request. | none; required in production unless `hostname-strict` is false |
| `KC_HOSTNAME_ADMIN` | `--hostname-admin` | Address of the admin console and the Admin REST API when they are exposed on a different address. Needs `hostname` as a full URL. Does **not** block the Admin REST API on the public URL: restrict that at the proxy. | none |
| `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` | `--hostname-backchannel-dynamic` | Resolve the **backchannel** URLs (the endpoints servers call: token, introspection, userinfo, JWKS and so on) from the incoming request instead of from `hostname`. For applications that reach Keycloak over a private network. Needs `hostname` as a full URL. | `false` |
| `KC_HOSTNAME_STRICT` | `--hostname-strict` | `false` = resolve the hostname dynamically from request headers. The option's text: "Should always be set to true in production, unless your reverse proxy overwrites the Host header". **Ignored when `hostname` is set.** | `true` |
| `KC_HOSTNAME_DEBUG` | `--hostname-debug` | Turns on a debug page that shows how URLs are resolved (section 7). | `false` |
| `KC_HTTP_ENABLED` | `--http-enabled` | The plain-HTTP listener (8080). Required when TLS ends at a proxy. | `false` (on in `start-dev`) |
| `KC_PROXY_HEADERS` | `--proxy-headers` | Which proxy headers to parse: `forwarded` (RFC 7239 `Forwarded`) or `xforwarded` (`X-Forwarded-For`, `-Proto`, `-Host`, `-Port`, `-Prefix`). Without it, requests through a proxy that perform origin checking get `403 Forbidden`. | unset |
| `KC_PROXY_TRUSTED_ADDRESSES` | `--proxy-trusted-addresses` | A comma-separated list of proxy addresses (IPv4, `[IPv6]`, CIDR like `127.0.0.0/8`, with an optional port); headers from other sources are ignored. Hostnames are deprecated. | any source is trusted |
| `KC_PROXY_PROTOCOL_ENABLED` | `--proxy-protocol-enabled` | The PROXY protocol, for TLS passthrough. Mutually exclusive with `proxy-headers` (setting both is a configuration error). | `false` |
| `KC_HTTP_RELATIVE_PATH` | `--http-relative-path` | A path prefix served by Keycloak itself (for example `/auth`). | `/` |
| `KC_HTTP_PORT`, `KC_HTTPS_PORT` | `--http-port`, `--https-port` | The ports Keycloak **listens on**. The hostname and proxy options do not change them; they change only the addresses written into pages and endpoints. | 8080, 8443 |
| `KC_HTTP_MANAGEMENT_PORT` | `--http-management-port` | The management port (section 5). | 9000 |

The validation rules (hostname guide):

- `hostname` and `hostname-admin` must be full URLs with scheme and host; a port is checked only if present.
- In production mode either `--hostname` or `--hostname-strict false` must be set. Development mode defaults to `hostname-strict=false`.
- If `hostname-admin` or `hostname-backchannel-dynamic` is set, `hostname` must be a full URL.
- If `hostname` is not set, `hostname-backchannel-dynamic` and `hostname-strict` must both be false.

**Recipes** (environment-variable form, as used in the Compose files; the guide shows the CLI form):

```properties
# 1. The normal production setup: TLS ends at the proxy, everything fixed
KC_HOSTNAME=https://sso.example.com
KC_HTTP_ENABLED=true
KC_PROXY_HEADERS=xforwarded
KC_PROXY_TRUSTED_ADDRESSES=172.28.10.0/24
```

```properties
# 2. Admin console and Admin REST API on their own address
KC_HOSTNAME=https://sso.example.com
KC_HOSTNAME_ADMIN=https://admin.sso.example.com
```

```properties
# 3. Backends that reach Keycloak over a private network (section 6)
KC_HOSTNAME=https://sso.example.com
KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true
```

```properties
# 4. Partly dynamic: host fixed, scheme, port and path from X-Forwarded-*
KC_HOSTNAME=sso.example.com
KC_PROXY_HEADERS=xforwarded
```

```properties
# 5. Fully dynamic (only if the proxy overwrites the headers and nothing else can reach Keycloak)
KC_HOSTNAME_STRICT=false
KC_PROXY_HEADERS=forwarded
```

| Recipe | When and what to know |
|---|---|
| 1 | The default choice. The guide: with a full URL "nothing is dynamically resolved from the X-Forwarded-* headers", but they are still used "to determine the correct origin of the request", so `proxy-headers` is still needed. |
| 2 | Recommended by the production guide: "a best practice to expose the Keycloak Administration REST API and Console on a different hostname or context-path". Access to the REST API "needs to be blocked on the reverse proxy level" if it is not meant to be public: the Caddy and nginx files in this guide do it. |
| 3 | The repository's root `compose.yaml` uses it for the dev lab. Section 6 explains the consequences. |
| 4 | The proxy decides scheme and port. Useful when the same Keycloak is reachable under a path (`X-Forwarded-Prefix`), see below. |
| 5 | The guide's warning: it "disables hostname verification" and trusts `Host` and `X-Forwarded-Host`; if untrusted clients can set them they can mount Host header injection attacks. **Opinion:** avoid it; with it every endpoint, including those in e-mails, is only as trustworthy as your proxy. |

**A different context path on the proxy** (reverse-proxy guide): either use a bare host name for `hostname`, `xforwarded`, and have the proxy set `X-Forwarded-Prefix`; or put the path in the full URL (`--hostname=https://my.keycloak.org/auth` if the proxy exposes Keycloak on `/auth`); or change Keycloak's own path with `http-relative-path` to match. If you use a relative path and the `.well-known` discovery of RFC 8414, the proxy must also map `/.well-known/` without the prefix to the path with the prefix.

**A different public port:** `docker run -p 3000:8443 ... start --optimized --hostname=https://localhost:3000` is the container guide's way: the host port changes, so the full URL must say so.

## 3. TLS at a proxy

### 3.1 The three modes and what the proxy must do

| Mode | TLS client to proxy | Proxy to Keycloak | Keycloak options (guide) |
|---|---|---|---|
| **Edge termination** | yes | plain HTTP | `--hostname <full URL> --http-enabled true --proxy-headers xforwarded` |
| **Re-encrypt** | yes | a second TLS connection, its own certificate | `--proxy-headers`, a certificate for Keycloak (section 4) |
| **Passthrough** | end to end to Keycloak | none (a TCP tunnel) | **no** `--proxy-headers`; `--proxy-protocol-enabled true`; Keycloak holds the certificate |

The guide calls re-encrypt "the most common choice for production deployments", says edge termination is "generally considered less secure", and recommends passthrough when you use X.509 client-certificate authentication (the certificate reaches Keycloak directly and cannot be forged in a header). Passthrough means the proxy cannot set headers or filter paths; there are official blueprints for [HAProxy](https://www.keycloak.org/server/haproxy-passthrough) and [Traefik](https://www.keycloak.org/server/traefik-passthrough) with TLS passthrough. The rest of this page uses edge termination, the simplest one, and notes where re-encrypt differs.

When Keycloak sits behind a proxy (edge or re-encrypt), the proxy must (reverse-proxy guide):

| Rule | Why |
|---|---|
| **Overwrite** `Forwarded` or `X-Forwarded-For`, `-Proto`, `-Host`, `-Port`, `-Prefix` with its own values, "rather than removing them" and not just appending | Keycloak reads them when `proxy-headers` is set; a client-sent copy would let it spoof its IP address, scheme or host. |
| **Strip** these headers entirely: `X-Original-Forwarded-For`, `X-Real-IP`, `X-Original-URL`, `X-Original-Method`, `X-Forwarded-Access-Token`, and the tracing headers `traceparent`, `tracestate`, `baggage`, `b3`, `x-b3-traceid`, `x-b3-spanid`, `x-b3-parentspanid`, `x-b3-sampled`, `x-b3-flags`, `uber-trace-id`, `x-ot-span-context` | They influence identity, access control or observability. You may allow tracing headers from callers you trust; that is your decision. The assumption is one proxy layer in front of Keycloak. |
| Accept connections to Keycloak **only from the proxy** (network design or firewall) and set `proxy-trusted-addresses` to the proxy's addresses | Without it clients could bypass the proxy and send forged headers. The guide calls the address list "only weak protection because IP addresses can be spoofed". |
| **Expose only the paths Keycloak needs** (table below) | Smaller attack surface. |
| Proxy **only port 8443 (or 8080 when HTTP is enabled)**, never 9000 | Health and metrics use 9000 directly (section 5). |

The recommended paths (reverse-proxy guide):

| Keycloak path | Expose? | Reason |
|---|---|---|
| `/realms/` | yes | OIDC and SAML endpoints and the account console |
| `/resources/` | yes | Static assets (may be served from a CDN) |
| `/.well-known/` | yes | RFC 8414 authorization server metadata |
| `/` (everything) | no | Exposes the admin paths needlessly |
| `/admin/` | only internally | The admin console and the Admin REST API |
| `/realms/master/` | only internally | The administrative realm. Isolating it from public addresses is a documented best practice |
| `/metrics`, `/health` | no | Live on port 9000 in any case (section 5) |
| `/lb-check` | yes, for an external load balancer | Exists only when the `stateless` or `multi-site` feature is enabled |

Sticky sessions: the guide says that since the optimizations of 26.6 they "no longer bring a significant benefit" and recommends an even distribution of load instead; the SPI options that attach the node route to the cookie are deprecated since 26.8.

### 3.2 Caddy

The stack in [01, A2](01-install.md#a2-the-production-mode-stack) already uses Caddy with the two sites (public and admin). Caddy obtains and renews certificates for public DNS names by itself ("Caddy serves public DNS names over HTTPS using certificates from a public ACME CA such as Let's Encrypt or ZeroSSL" and redirects HTTP to HTTPS; Caddy docs). Its requirements: your DNS A and AAAA records point to your server, ports 80 and 443 reach Caddy, and the data directory is writable and persistent (the volume `caddy_data`). For `reverse_proxy`, Caddy passes `Host` through and sets `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` itself, ignoring incoming values unless you configure `trusted_proxies`. That is the "overwrite" rule.

What 01's Caddyfile leaves out, because the Keycloak guide recommends it, is stripping the other headers. A complete version of the public site:

**File: `Caddyfile`** (public site only; the admin site gets the same `header_up` lines)

```text
{$KC_PUBLIC_HOST} {
	@admin path /admin /admin/* /realms/master /realms/master/*
	respond @admin 404
	reverse_proxy keycloak:8080 {
		header_up -X-Real-IP
		header_up -X-Original-Forwarded-For
		header_up -X-Original-URL
		header_up -X-Original-Method
		header_up -X-Forwarded-Access-Token
		header_up -Traceparent
		header_up -Tracestate
		header_up -Baggage
		header_up -B3
		header_up -X-B3-Traceid
		header_up -X-B3-Spanid
		header_up -X-B3-Parentspanid
		header_up -X-B3-Sampled
		header_up -X-B3-Flags
		header_up -Uber-Trace-Id
		header_up -X-Ot-Span-Context
	}
}
```

| Line | Meaning |
|---|---|
| `header_up -Name` | Deletes a request header before it goes to Keycloak (Caddy's `reverse_proxy` `header_up` subdirective; a leading minus removes the header). Header names are case-insensitive. |
| the rest | As explained in 01. |

**Re-encrypt with Caddy** (Keycloak with its own certificate, section 4): `reverse_proxy https://keycloak:8443 { transport http { tls_trusted_ca_certs /certs/ca.pem } }`. The name of that CA option changed in recent Caddy versions: check the Caddy `reverse_proxy` page for the current one. The certificate Keycloak presents must be valid for the name Caddy connects to (`keycloak` here, or set a server name in the transport).

### 3.3 nginx and Traefik

**nginx** (edge termination, two sites, the same rules as the Caddyfile). Not from the Keycloak guide; `http2 on;` needs nginx 1.25.1 or newer. Certificates come from your CA or certbot and are mounted into the container (obtaining them is out of scope here).

**File: `snippets/keycloak-proxy.conf`**

```nginx
proxy_pass http://keycloak:8080;
proxy_http_version 1.1;
proxy_set_header Host $host;
proxy_set_header X-Forwarded-For $remote_addr;
proxy_set_header X-Forwarded-Proto $scheme;
proxy_set_header X-Forwarded-Host $host;
proxy_set_header X-Forwarded-Port $server_port;
proxy_set_header Forwarded "";
proxy_set_header X-Real-IP "";
proxy_set_header X-Original-Forwarded-For "";
proxy_set_header X-Original-URL "";
proxy_set_header X-Original-Method "";
proxy_set_header X-Forwarded-Access-Token "";
proxy_set_header traceparent "";
proxy_set_header tracestate "";
proxy_set_header baggage "";
proxy_set_header b3 "";
proxy_set_header x-b3-traceid "";
proxy_set_header x-b3-spanid "";
proxy_set_header x-b3-parentspanid "";
proxy_set_header x-b3-sampled "";
proxy_set_header x-b3-flags "";
proxy_set_header uber-trace-id "";
proxy_set_header x-ot-span-context "";
proxy_buffer_size 128k;
proxy_buffers 4 256k;
proxy_busy_buffers_size 256k;
```

**File: `conf.d/keycloak.conf`**

```nginx
server {
    listen 80;
    server_name sso.example.com admin.sso.example.com;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl;
    http2 on;
    server_name sso.example.com;

    ssl_certificate     /etc/nginx/certs/sso.example.com.fullchain.pem;
    ssl_certificate_key /etc/nginx/certs/sso.example.com.key;
    ssl_protocols TLSv1.2 TLSv1.3;

    location ~ ^/(admin|realms/master)(/|$) {
        return 404;
    }

    location / {
        include /etc/nginx/snippets/keycloak-proxy.conf;
    }
}

server {
    listen 443 ssl;
    http2 on;
    server_name admin.sso.example.com;

    ssl_certificate     /etc/nginx/certs/admin.sso.example.com.fullchain.pem;
    ssl_certificate_key /etc/nginx/certs/admin.sso.example.com.key;
    ssl_protocols TLSv1.2 TLSv1.3;

    allow 203.0.113.0/24;
    deny all;

    location / {
        include /etc/nginx/snippets/keycloak-proxy.conf;
    }
}
```

| Line | Meaning |
|---|---|
| `proxy_pass http://keycloak:8080` | Edge termination: plain HTTP to the Keycloak service. For re-encrypt use `https://keycloak:8443`, `proxy_ssl_verify on;` and `proxy_ssl_trusted_certificate` with the CA that signed Keycloak's certificate. |
| `proxy_set_header Host $host` | Pass the host the client asked for. |
| `X-Forwarded-For $remote_addr` | **Overwrite** with the connection's address. `$proxy_add_x_forwarded_for` would append to a client-sent value, which is what the guide forbids. |
| `X-Forwarded-Proto $scheme`, `-Host $host`, `-Port $server_port` | The original scheme, host and port. With `xforwarded` the port header wins over a port inside `X-Forwarded-Host` (guide). |
| `proxy_set_header Name ""` | An empty value means "do not pass this header" (nginx documentation). These lines are the guide's strip list. `Forwarded` is blanked because with `proxy-headers=xforwarded` Keycloak reads only the `X-Forwarded-*` family, and a client-sent `Forwarded` must not leak through. |
| `proxy_buffer_size`, `proxy_buffers`, `proxy_busy_buffers_size` | Larger response-header buffers. Keycloak sets several cookies and redirects with long query strings; the nginx default buffer is a common source of `502 Bad Gateway`. This is general nginx experience, not from the Keycloak docs; tune it. |
| `location ~ ^/(admin\|realms/master)(/\|$)` | A regular-expression location that outranks `location /` and returns 404 for the administrative paths on the public host. (In the file the pipe characters are plain `|`; they are written escaped here only because of the Markdown table.) |
| `allow 203.0.113.0/24; deny all;` | Only your office or VPN range reaches the admin host. As with Caddy, nginx sees the connection's address: if a load balancer sits in front, use the real-IP module with that load balancer's address, and only then. |

**Traefik** (Docker provider, edge termination). Replace the `caddy` service of the 01 stack with this service and add the labels to the `keycloak` service. **Pin an exact Traefik v3 tag you have read the release notes of; I did not look up the latest.** Traefik reads the Docker socket: whoever controls the socket controls Docker (the same warning as for any container that mounts it); the read-only flag limits the API surface but is not a security boundary.

```yaml
  traefik:
    image: docker.io/library/traefik:v3
    restart: unless-stopped
    command:
      - --providers.docker=true
      - --providers.docker.exposedbydefault=false
      - --providers.docker.network=keycloak-prod_edge
      - --entrypoints.web.address=:80
      - --entrypoints.web.http.redirections.entrypoint.to=websecure
      - --entrypoints.web.http.redirections.entrypoint.scheme=https
      - --entrypoints.websecure.address=:443
      - --certificatesresolvers.le.acme.email=${ACME_EMAIL:?e-mail for the certificate account required}
      - --certificatesresolvers.le.acme.storage=/letsencrypt/acme.json
      - --certificatesresolvers.le.acme.tlschallenge=true
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - /var/run/docker.sock:/var/run/docker.sock:ro
      - traefik_acme:/letsencrypt
    networks:
      - edge
```

Labels for the `keycloak` service:

```yaml
    labels:
      - traefik.enable=true
      - traefik.http.routers.kc-public.rule=Host(`${KC_PUBLIC_HOST}`) && !PathPrefix(`/admin`) && !PathPrefix(`/realms/master`)
      - traefik.http.routers.kc-public.entrypoints=websecure
      - traefik.http.routers.kc-public.tls.certresolver=le
      - traefik.http.routers.kc-public.service=kc
      - traefik.http.routers.kc-admin.rule=Host(`${KC_ADMIN_HOST}`)
      - traefik.http.routers.kc-admin.entrypoints=websecure
      - traefik.http.routers.kc-admin.tls.certresolver=le
      - traefik.http.routers.kc-admin.middlewares=kc-admin-allow
      - traefik.http.routers.kc-admin.service=kc
      - traefik.http.middlewares.kc-admin-allow.ipallowlist.sourcerange=${ADMIN_ALLOWED_CIDR}
      - traefik.http.services.kc.loadbalancer.server.port=8080
```

| Line | Meaning |
|---|---|
| `--providers.docker.exposedbydefault=false` | Only containers with `traefik.enable=true` are routed. |
| `--providers.docker.network=keycloak-prod_edge` | Traefik talks to Keycloak over the `edge` network (the Compose project name plus the network name), so the connection comes from the range in `KC_PROXY_TRUSTED_ADDRESSES`. |
| `--entrypoints.web...redirections` | Sends HTTP to HTTPS. |
| `--certificatesresolvers.le.acme...tlschallenge=true` | Obtains certificates from Let's Encrypt with the TLS-ALPN challenge on port 443; the account and certificates go to `acme.json` in the persistent volume `traefik_acme` (declare it under `volumes:`). |
| `rule=Host(...) && !PathPrefix(...)` | The public router does not match the administrative paths, so they get Traefik's 404. |
| `kc-admin ... ipallowlist.sourcerange` | The admin router accepts only your range (the middleware is called `ipWhiteList` in Traefik v2). |
| `loadbalancer.server.port=8080` | The container port to forward to. |

As far as I know, and **not from the Keycloak docs**, Traefik sets the `X-Forwarded-*` headers and removes client-sent ones from sources it does not trust (its `forwardedHeaders.trustedIPs` setting controls that): verify in the Traefik documentation, and use the strip list above (a Traefik `headers` middleware with `customRequestHeaders` set to an empty value removes a header) for the others.

### 3.4 Cloudflare and other edge services in front

An edge service such as Cloudflare (a CDN and proxy you do not run) terminates TLS for the public host name and talks to your origin. The Keycloak side of that is the same set of rules, and the risk is the same: headers must come from a source you trust. **Not from the Keycloak docs; check the provider's documentation:**

- **Origin reachable from the internet** (the "orange cloud" proxy mode): set `KC_PROXY_HEADERS=xforwarded`, and make `KC_PROXY_TRUSTED_ADDRESSES` the address ranges that provider publishes for its proxies, **and** make the origin refuse everything else at the firewall. If your origin proxy (Caddy, nginx) sits between, the trusted address is that proxy, and the origin proxy must itself take the client address from the provider's header with its real-IP or `trusted_proxies` setting, limited to the provider's ranges. Without that, the client IP that Keycloak records (brute-force detection, events) is the edge's.
- **A tunnel** (`cloudflared` and similar): the connector runs on your network and opens the connection outward, so the origin needs no public port. Point it at `http://keycloak:8080` (edge) from a container on the `edge` network, and trust only that container's address.
- **Hostname:** keep `KC_HOSTNAME` a full `https://` URL; the edge terminates TLS, so Keycloak must be told the public scheme, and `KC_HTTP_ENABLED=true` is needed for the plain hop.
- **Caching and filtering:** do not cache `/realms/` responses; static `/resources/` may be cached. **Opinion:** bot-protection and challenge pages on `/realms/*/protocol/openid-connect/token` and `/certs` can break server-to-server calls from your backends, which cannot solve a challenge. Exempt those paths, or let backends reach Keycloak by an internal address (section 6).
- **The admin host:** put it behind the provider's access control or an IP allow list, in addition to Keycloak's login.

## 4. TLS inside Keycloak

Keycloak can serve HTTPS itself (port 8443) with certificates in PEM format or from a Java keystore; PEM files take precedence when both are set (TLS guide). Use this for re-encrypt, passthrough, or a single host without a proxy.

```properties
KC_HTTPS_CERTIFICATE_FILE=/opt/keycloak/certs/tls.crt
KC_HTTPS_CERTIFICATE_KEY_FILE=/opt/keycloak/certs/tls.key
KC_HTTP_MANAGEMENT_SCHEME=http
```

In Compose, mount the files read-only and drop `KC_HTTP_ENABLED` (production mode has HTTP off, so Keycloak serves HTTPS only):

```yaml
    environment:
      KC_HOSTNAME: https://${KC_PUBLIC_HOST}
      KC_HTTPS_CERTIFICATE_FILE: /opt/keycloak/certs/tls.crt
      KC_HTTPS_CERTIFICATE_KEY_FILE: /opt/keycloak/certs/tls.key
      KC_HTTP_MANAGEMENT_SCHEME: http
    volumes:
      - ./certs:/opt/keycloak/certs:ro
    ports:
      - "443:8443"
```

| Setting | Meaning |
|---|---|
| `https-certificate-file` and `https-certificate-key-file` | A certificate (or chain) and its private key, both PEM. An **encrypted** PKCS#8 key needs `https-certificate-key-file-password`; the guide says to give that password through a vault, a mounted secret or `KC_HTTPS_CERTIFICATE_KEY_FILE_PASSWORD`, "not on the command line or in `keycloak.conf`". |
| keystore alternative | `--https-key-store-file=/path/file.p12` (extensions `.p12`, `.pkcs12`, `.pfx` and `.jks`, `.keystore` are recognised; set `https-key-store-type` for other names) and `--https-key-store-password`. If no password is set the default is `password`: always set one. When HTTP is off and no keystore is configured, Keycloak looks for `conf/server.keystore`. |
| `https-port` | Changes the HTTPS listener (default 8443). |
| `https-certificates-reload-period` | Keycloak reloads certificate, key and keystore files every hour by default (`1h`, must be greater than 30 seconds, `-1` disables), so a renewed certificate (certbot, cert-manager) works without a restart. |
| `KC_HTTP_MANAGEMENT_SCHEME=http` | When TLS is set for the main server, the management interface (port 9000) uses HTTPS too, and the image has no `curl` to check an HTTPS endpoint from inside (health guide). This keeps health checks on plain HTTP, reachable only on the internal network. Without it, the check from 01 must speak TLS. |
| `ports: "443:8443"` | Publishes Keycloak directly. The container user is not root, so the mounted key must be readable by it (a mode 644 certificate and a key readable by group or other; handle the key's permissions deliberately). With the public host on 443, `KC_HOSTNAME=https://sso.example.com` has no port. |

**A throwaway certificate** for the zip install or a lab: the container guide's demo keystore command (for demonstration only; the guide says to use proper certificates in production):

```text
keytool -genkeypair -storepass password -storetype PKCS12 -keyalg RSA -keysize 2048 -dname "CN=server" -alias server -ext "SAN:c=DNS:localhost,IP:127.0.0.1" -keystore conf/server.keystore
```

It writes `conf/server.keystore`, which Keycloak finds on its own when HTTP is off and no other keystore is set. `keytool` comes with a JDK. Browsers will warn about it.

**mTLS:** `https-client-auth` set to `required` is inherited by the management interface (health and operator guides); then also set `https-management-client-auth` to `request` or `none`, otherwise probes without a client certificate fail.

## 5. The management port: health and metrics

Keycloak serves health and metrics on a **separate management port, 9000 by default**, not on 8080 or 8443. The management guide says the interface "provides the possibility to hide endpoints like `/metrics` or `/health` from the outside world and, therefore, hardens the security"; it is turned on only when something is exposed on it, that is when health or metrics are enabled. The reverse-proxy guide: "You should not proxy port 9000".

| Option (build option where noted) | Meaning |
|---|---|
| `KC_HEALTH_ENABLED=true` (build) | Exposes `/health`, `/health/live`, `/health/ready`, `/health/started`. The default is `false`: without it the endpoints answer 404 (the usual reason a health check fails in a new setup). |
| `KC_METRICS_ENABLED=true` (build) | Exposes `/metrics`; some health checks (the database check) need it too. |
| `KC_HTTP_MANAGEMENT_PORT` | The port, default 9000. |
| `KC_HTTP_MANAGEMENT_RELATIVE_PATH` | A path prefix for the management endpoints; if unset it inherits `http-relative-path`. |
| `KC_HTTP_MANAGEMENT_HOST` | The bind address; if unset it is inherited from the HTTP options (the guide: management properties that are not set are inherited from the main server). |
| `KC_HTTP_MANAGEMENT_SCHEME` | `inherited` (default: HTTPS if the main server has TLS) or `http`. |
| `KC_HTTP_MANAGEMENT_HEALTH_ENABLED` | Default `true`. If `false`, health endpoints move to the main port and "you should block unwanted external traffic to `/health` at your proxy". |
| `KC_LEGACY_OBSERVABILITY_INTERFACE` | Deprecated; serves health and metrics on the main port. Do not use. |

The health endpoints (health guide): `/health/started` (startup probe), `/health/live` (is it running; failing means restart), `/health/ready` (can it serve requests; failing means send traffic elsewhere) and `/health` (all checks). They answer `200 OK` or `503 Service Unavailable` with a JSON body such as `{"status": "UP", "checks": [...]}`. For container checks and Kubernetes probes use `/health/ready` for traffic decisions and do not use a liveness *command*: the guide says to define an HTTP probe, and that the `HEALTHCHECK` shown (a bash `/dev/tcp` request) "should not be used to determine if the container needs restarted".

During a long database migration the server opens its ports early and reports `UP` for `started` and `live` but `DOWN` for `ready` until initialisation is complete (production guide: asynchronous bootstrap, on by default when health is enabled). Configure the proxy's health check on `/health/ready`, or start with `--server-async-bootstrap=false` to open the endpoints only when ready.

Check from the host in the lab (`http://localhost:9000/health/ready` as in the quick start), or inside the production stack:

```text
docker compose exec keycloak bash -c "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.0\r\n\r\n' >&3 && cat <&3"
```

Expected: an HTTP `200` status line and a JSON body containing `"status": "UP"` (typical; not captured). From outside the container the official `curl` example is `curl --head -fsS http://localhost:9000/health/ready` (and `https://` when TLS is on).

Prometheus scrapes `/metrics` on the same port from inside your network: put Prometheus on a network that reaches `keycloak:9000` and publish nothing.

## 6. The issuer-must-match rule, and backends in Docker

**The rule.** Every token carries an `iss` claim, and the discovery document (`/realms/<realm>/.well-known/openid-configuration`) has an `issuer` field. Both are built from Keycloak's **frontend URL**: the public address you configured (`hostname`) plus `/realms/<realm>`. A resource server compares `iss` with the issuer it was configured with, character for character: scheme, host, port, path, no trailing slash. This is the single most common integration failure, and the guide says why the hostname is fixed: "By explicitly setting the `hostname` option, we avoid a situation where tokens could be issued by a fraudulent issuer."

Where the string comes from, in order of precedence as the hostname guide lists the sources: server-wide configuration (`hostname`, `hostname-admin`), the realm's **Frontend URL** setting, and, only when the hostname is not fixed, the request itself (the `Host` header, scheme, port and context path, or the proxy's forwarded headers). With a full-URL `hostname` the issuer does not depend on how the browser or backend reached the server (with a dynamic backchannel I did not confirm that the `issuer` field of the discovery document stays on the public value: check it with the comparison at the end of this section).

**Consequences.**

1. **`localhost` is not one address.** `http://localhost:8080` and `http://127.0.0.1:8080` are different strings; with a fixed `hostname` only the configured one is the issuer. Always write the same one in the client, the API and Keycloak.
2. **Inside a container `localhost` is the container itself.** A backend container cannot reach Keycloak at `http://localhost:8080`, even though your browser can. It needs the Compose service name (`http://keycloak:8080`) or another route.
3. **The issuer a backend validates is the public one, even when the backend fetches keys over an internal address.** These are two settings that people conflate. In the platform capstone the issuer is `http://localhost:8180/realms/tasksteams`; a backend running in a container would still validate that string.
4. **The browser cannot use the internal name.** Redirects that go through the user's browser (the authorization endpoint, logout) must use the public URL. Only server-to-server calls (token, JWKS, introspection, userinfo) may use an internal address, which is exactly what the "backchannel" is (hostname guide: "the authorization endpoint, token and token introspection endpoint, userinfo endpoint, JWKS URI endpoint, etc." are the backend group).

**Three ways to let a backend in Docker work**, from simplest to most involved:

| Way | How | Trade-off |
|---|---|---|
| **A. Explicit issuer and explicit key address** (for APIs) | Configure the JWT validator with the public issuer string and with the JWKS address `http://keycloak:8080/realms/<realm>/protocol/openid-connect/certs` (join the Compose network `keycloak-apps` from 01). No Keycloak option is needed: Keycloak answers the JWKS request whatever `Host` it carries. | You must configure two values and use a library that does not insist on deriving the JWKS address from the issuer ([04b](04b-apis-and-server-apps.md) shows this per language). The cleanest for APIs: they never need the discovery document. |
| **B. Resolve the public name inside Docker** | Give the proxy container an alias with the public host name on the `keycloak-apps` network (below). Backends then use `https://sso.example.com` everywhere, through the proxy, with its real certificate. | Needs a proxy on the Docker network and a certificate valid for the name; one more hop. Good for server-side apps that run a full login and read the discovery document. |
| **C. Dynamic backchannel** | `KC_HOSTNAME` as a full URL **and** `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`: the backchannel endpoints in the discovery document are resolved from the request, so a backend that reads the document from `http://keycloak:8080` gets internal endpoint addresses. | The dev lab and the repository's root `compose.yaml` use it. The guide's caveats: `hostname` must be a full URL; with TLS passthrough dynamic backchannel HTTPS requests "will not pass hostname validation" because the certificate is for the public name; and the internal path must not carry forwarded headers (keep the backend out of the trusted proxy range, which is why 01 has the separate `apps` network). **I did not read which discovery fields change** (see the command below): do not assume. |

For way B add the alias to the proxy service of 01:

```yaml
  caddy:
    networks:
      edge: {}
      apps:
        aliases:
          - ${KC_PUBLIC_HOST}
```

The Compose `networks` entry of a service can carry `aliases`: the other containers on `apps` then resolve `sso.example.com` to Caddy. Not run.

**Look at what changes**, instead of believing a description. Fetch the discovery document the way a browser or a backend would, simulating the internal call with a different `Host` header (this works because dynamic backchannel looks at the request), then compare. Dev lab shown; `python -m json.tool` just formats the JSON so a line diff is readable:

```powershell
curl.exe -s http://localhost:8080/realms/myrealm/.well-known/openid-configuration | python -m json.tool > public.json
curl.exe -s -H "Host: keycloak:8080" http://localhost:8080/realms/myrealm/.well-known/openid-configuration | python -m json.tool > internal.json
Compare-Object (Get-Content public.json) (Get-Content internal.json)
```

```bash
curl -s http://localhost:8080/realms/myrealm/.well-known/openid-configuration | python3 -m json.tool > public.json
curl -s -H "Host: keycloak:8080" http://localhost:8080/realms/myrealm/.well-known/openid-configuration | python3 -m json.tool > internal.json
diff public.json internal.json
```

If `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` is `false`, expect no differences; if `true`, expect the lines for the backchannel endpoints to show `keycloak:8080`. Whatever you see, **the `issuer` line is the string the backend must be configured with**; decide how to treat it from the output, not from this page (output not captured here).

## 7. Check and troubleshoot

Turn on the debug page, look, turn it off. It shows how Keycloak resolves its URLs for the request you send it:

```properties
KC_HOSTNAME_DEBUG=true
```

The guide's address is `/realms/<your-realm>/hostname-debug`; the option table says `/realms/master/hostname-debug`. On the production stack that path is blocked on the public host (it is under `/realms/master/`), so open it on the admin host from an allowed address. Remove the setting afterwards.

| Symptom | Likely cause and fix |
|---|---|
| Production start stops with a message about the hostname, or about missing key material for HTTPS (typical; not an exact quote) | Production mode needs either `KC_HOSTNAME` (or `KC_HOSTNAME_STRICT=false`) **and** HTTPS or `KC_HTTP_ENABLED=true`. For a proxy: sections 2 and 3. |
| `403 Forbidden` when signing in through the proxy | `KC_PROXY_HEADERS` is not set (the reverse-proxy guide names exactly this), or the proxy's address is not in `KC_PROXY_TRUSTED_ADDRESSES`, so the headers are ignored. |
| The login page loads but redirects or links point to `http://` or to the internal name | The proxy does not send `X-Forwarded-Proto` and `-Host`, or `proxy-headers` is `forwarded` while the proxy sends `X-Forwarded-*` (or the reverse). Use a full-URL `KC_HOSTNAME`. |
| Admin console on the wrong host or a redirect loop | `KC_HOSTNAME_ADMIN` does not match the host you open, or the proxy answers 404 for `/admin/` on that host. |
| `Invalid token issuer` or a similar message in your API (library-specific wording) | The configured issuer differs from `iss`: check scheme, host, port, trailing slash. Decode the access token payload and compare. |
| Works with `localhost`, not with the machine's name or IP | A fixed `KC_HOSTNAME` makes `localhost` the only issuer. Use one name everywhere, or the real DNS name. |
| `/health/ready` answers 404 | Health is not enabled (a **build** option: it needs `kc.sh build`, or a rebuilt image), or the request went to port 8080 instead of 9000. |
| `502 Bad Gateway` from nginx after login | Response-header buffers too small for Keycloak's cookies: the `proxy_buffer_size` lines above (general nginx experience). |
| Client IP in events is always the proxy's | `proxy-headers` not set, or the proxy does not forward `X-Forwarded-For`; behind an edge service see section 3.4. |
| A backend container gets `connection refused` on `localhost` | Section 6, consequence 2. |

More symptoms and their fixes: [07 Troubleshooting](07-troubleshooting.md). Hardening and the production checklist: [06 Operate and harden](06-operate-and-harden.md).

Next: [03 Realm as code](03-realm-as-code.md).
