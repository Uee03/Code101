---
title: "Guide 06: Operate and harden Authentik"
verified: not yet run
updated: 2026-12-01
---

# Guide 06: Operate and harden

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [05 Beyond OIDC](05-beyond-oidc.md). Sources: the authentik *Hardening*, *Configuration*, *Automated install*, *Monitoring*, *Events*, *Log forwarding*, *Upgrade*, *Backup and restore*, *High availability*, *Service accounts*, *Authenticator validation stage*, *Certificates* and *Architecture* pages (read 2026-12-01). The hardening page itself says: "Most of the changes below cost something in convenience. Apply the ones that match your threat model rather than all of them at once." The checklist at the end is the short form.

## 1. Administrator accounts

- **First sign-in.** The initial setup flow asks for the password of `akadmin`. Choose a strong, unique password and keep it in a password manager. For unattended installs use `AUTHENTIK_BOOTSTRAP_PASSWORD_HASH` (preferred over the plaintext `AUTHENTIK_BOOTSTRAP_PASSWORD`): both are read on the **first start only**, work on the worker, and cannot use the `file://` form. Create the hash with `docker compose run --rm server hash_password`; in `.env` wrap it in single quotes.
- **Do not work as `akadmin`.** Create named administrator accounts for the people who need it, each with MFA. Grant the smallest set of rights: the docs say to use **roles** and **access control** to assign specific object and global permissions instead of superuser membership, to review superuser groups regularly and to **require phishing-resistant MFA on every superuser account**. The lesson also suggests deactivating `akadmin` once named admins work; before you do, confirm that a second superuser can sign in and that you know the recovery command ([07](07-troubleshooting.md)).
- **Superuser groups.** Any account in a group with **Superuser privileges** can change every object, including the flows that protect authentik.
- **Impersonation** (System > Settings, on by default) lets an administrator act as a user. Disable it if you do not need it, keep **Require reason for impersonation** on, and add a notification rule for `impersonation_started` and `impersonation_ended`.
- **Tokens and app passwords bypass flows, including MFA** (docs). Review **Directory > Tokens and App passwords** regularly and prefer **service accounts** with scoped permissions over tokens tied to a superuser. Service-account app passwords expire after **360 days by default** unless you chose otherwise.

## 2. MFA, passwords, rate limits

- **MFA for administrators first, then everyone.** Add an Authenticator Validation stage to the authentication flow; set **Not configured action** to *Configure* or *Deny*; limit **Device Classes**; set WebAuthn **User verification** to *Required* ([05](05-beyond-oidc.md)).
- **Password policy.** The shipped policy needs 8 characters and a zxcvbn strength check (fails a score of 2 or below) and is bound **only to the default password change flow**; it does not cover enrollment flows or passwords an administrator sets. The docs bring it in line with NIST SP 800-63 with two changes: raise the minimum length to **15** (8 is acceptable only when the password is one factor of mandatory MFA), and enable **Check haveibeenpwned.com** (needs outbound access; air-gapped instances need an expression policy with a local list). Bind the policy wherever users choose passwords.
- **Account enumeration.** Keep **Pretend user exists** on; turn **Show matched user** off; limit **User Fields** of the identification stage to what you need; bind a policy to the enrollment, recovery and passwordless flows or delete them if unused.
- **Brute force.** A **Reputation policy** scores each failed login -1 and each success +1 per user name and client IP; the policy passes when the score is **at or below** its threshold, so it "passes for bad actors". Bind it to a CAPTCHA stage, or to the authentication flow with **Negate** enabled to deny low-reputation requests. **Binding it to a flow without Negate locks out everyone except the attacker.** The score limits are under System > Settings. The stored score lives for `AUTHENTIK_REPUTATION__EXPIRY` seconds (default 86400). Add a CAPTCHA stage, a GeoIP policy where it fits, notification rules on `login_failed` and `suspicious_request`, and rate limiting at the reverse proxy ([02](02-https-and-proxy.md)). Throttling of code-based factors is exponential back-off (1 s, 2 s, 4 s ...) at the default factor 1; a factor of 0 turns it off.
- **Recovery flows.** A flow that sends only a link by e-mail reduces the account to the security of the mailbox (docs). Require a second factor or an administrator step for privileged accounts.

## 3. Sessions and token lifetimes

| Setting | Where | Default (docs) | Advice |
|---|---|---|---|
| Session duration | User Login stage | `seconds=0`: ends when the browser closes | Any value makes the session persistent; set one only if needed and keep it short. |
| Remember device | User Login stage | `days=30` (a signed cookie that outlives the session) | `seconds=0` to switch off. |
| Remember me offset | User Login stage | `seconds=0` (option hidden) | Leave it. |
| Terminate other sessions | User Login stage | off | Turn on so a new sign-in invalidates the user's other sessions. |
| Network and GeoIP session binding | User Login stage | none | Needs the ASN or GeoIP database mounted (`AUTHENTIK_EVENTS__CONTEXT_PROCESSORS__ASN` and `__GEOIP`, default paths `/geoip/GeoLite2-ASN.mmdb` and `/geoip/GeoLite2-City.mmdb`). **A missing database counts as a broken binding and ends the session**, and this stays hidden until a client's IP changes. Start loose; read the logout events before tightening. |
| Unauthenticated session age | `AUTHENTIK_SESSIONS__UNAUTHENTICATED_AGE` | `days=1` | Does not affect signed-in sessions. |
| Access token validity | OAuth2 provider | the lesson read `hours=1` in the source | `minutes=5` to `minutes=15` is a common choice; a token cannot be revoked at your API before it expires. |
| Refresh token validity | OAuth2 provider | the lesson read `days=30` | Decide with your policy; refresh tokens exist only for clients that request `offline_access`. |

Every session is stored in the database (since 2025.4 sessions are exclusively database-backed, per the configuration page).

## 4. Secrets and rotation

| Secret | What happens when it changes | Procedure |
|---|---|---|
| `AUTHENTIK_SECRET_KEY` | Every active session is invalidated (cookie signing). | Rotate **if it leaks**, not as routine (hardening page). Update `.env` or the secret store, restart server and worker, tell users to sign in again. |
| PostgreSQL password | The authentik containers cannot connect until updated. | Change it inside PostgreSQL (`ALTER USER ... PASSWORD ...`) **and** in `.env`; restart server and worker. Keep a backup first. |
| OAuth2 client secret (confidential clients) | The client fails to get tokens until updated. | Change the provider's secret (or the blueprint's `!Env` value and re-apply, [03](03-blueprints.md)) and the client's configuration together. Public clients have no secret. |
| Service-account app password or API token | The caller is locked out. | Create a new one, deploy it, delete the old one. Give it an expiry. |
| Signing certificate of a provider | New tokens carry the new key's `kid`; APIs must pick up the new JWKS. | The built-in `authentik Self-signed Certificate` is valid for **one year**. The docs (certificates page) add that for OAuth/OIDC "certificate expiry does not matter in the vast majority of cases", because verifiers check the signature against the JWKS, not the expiry; but keep the date on a calendar anyway if you pin it. **Rotation procedure (read in `views/jwks.py` at the tag 2026.8.7):** a provider has **one** signing key, and its JWKS lists only that key (plus the encryption key if one is set), so there is **no overlap period**: create or import a new certificate-key pair, select it as the provider's **Signing key**, and from that moment the JWKS holds only the new key. Access tokens signed with the old key (at most `access_token_validity`, 5 minutes in the capstone) fail at every API that has already refetched the JWKS; APIs with a cached JWKS reject new tokens until they refetch (most libraries refetch when they see an unknown `kid`; test yours). The refresh tokens are opaque and survive the change, so clients just refresh. Do it in a quiet window, keep access tokens short, and expect one failed call per client at most. The docs also warn against frequent certificate changes. |
| Email, source and webhook credentials | The feature stops. | Update the stage or source; test with `ak test_email`. |

Store secrets in a secret manager when you can (hardening page); `file://` values are read from files for most settings. Never put secrets into blueprints, Git, screenshots or logs. `AUTHENTIK_LOG_LEVEL=trace` can put session cookies into logs: never use it in production.

## 5. Audit events, logs and metrics

- **Events** are the built-in audit log (Events > Logs): every event is logged, with credentials stripped. Retention is **`days=365`** by default (System > Settings); it applies to events recorded **afterwards**. **GDPR compliance**, on by default, deletes a user's events with the user; disable it only if your audit rules outweigh that and local data-protection law allows.
- **Notification rules** turn events into messages through **transports**: local (in the interface), e-mail, or webhook. Useful actions: `login_failed`, `suspicious_request`, `model_created`, `model_updated`, `model_deleted`, `secret_view`, `impersonation_started`, `update_available`. The built-in rule `default-notify-update` sends release notices to the **authentik Admins** group, by e-mail once global e-mail is configured.
- **Forwarding.** Every event creation is also written to the container logs at `info` level. The recommended way to keep a complete copy elsewhere is to **forward the logs of all authentik containers** to your logging system, and then shorten the internal retention (the docs suggest `days=1` as an example). To forward only selected events create an event matcher policy, a webhook transport and a notification rule (the docs show Splunk through HEC as an example).
- **Metrics.** The server, the worker and all outposts expose **Prometheus metrics on port 9300**, **without authentication**, "hosted on a separate, non-exposed port by default". Do not publish that port to the internet. The docs offer an example Grafana dashboard (a JSON file). Scrape from inside the Compose network:

```yaml
scrape_configs:
  - job_name: authentik
    static_configs:
      - targets: ["server:9300", "worker:9300"]
```

The path is **`/metrics`** (the docs name only the port; `internal/web/metrics.go` at the tag serves `m.Path("/metrics")` on the metrics listener, `AUTHENTIK_LISTEN__METRICS`, default `[::]:9300`, empty value disables it). **OpenTelemetry:** none at the tag 2026.8.7: no OpenTelemetry setting in `authentik/lib/default.yml` or the Configuration page, and the OpenTelemetry libraries appear in `go.mod` only as indirect dependencies, so do not assume a trace or OTLP export; the supported observability is Prometheus metrics, logs and events. Error reporting to Sentry is opt-in (`AUTHENTIK_ERROR_REPORTING__ENABLED`, default off, `AUTHENTIK_ERROR_REPORTING__SENTRY_DSN`, `AUTHENTIK_ERROR_REPORTING__ENVIRONMENT`, `AUTHENTIK_ERROR_REPORTING__SEND_PII`, default `false`); if you enable it keep `SEND_PII` off or point the DSN at a Sentry you control.
- **Health checks.** `/-/health/live/` (200 while running), `/-/health/ready/` (200 when PostgreSQL is reachable; the worker serves the ready endpoint on the port of `AUTHENTIK_LISTEN__HTTP`), `ak healthcheck` in the worker container, and `/outpost.goauthentik.io/ping` on port 9300 of outposts. Docker Compose and Kubernetes use these to decide readiness and restarts.
- **Housekeeping.** Admin interface: **Dashboards > System Tasks** shows the worker's background tasks and schedules (blueprint discovery, notifications, synchronisation). A failing or empty list means the worker is not healthy ([07](07-troubleshooting.md)).

## 6. Backups, upgrades, rollback

Everything is in [01 Install, sections E and F](01-install.md). In short: back up PostgreSQL (`pg_dump`) and the `/data` folder on a schedule, store copies off the host, **test a restore**, read the release notes before each upgrade, upgrade one release at a time, upgrade outposts together with the server, and remember that **downgrading is not supported**: rollback means restoring the backup.

## 7. Resource sizing (only what the docs say)

- **Minimum host** for Docker Compose: 2 CPU cores and 2 GB of RAM. The docs give no larger reference figures; **measure** (`docker stats`, the Prometheus metrics, a load test of your own sign-in rate) before you decide.
- **Scale out** by running several server and worker instances: they are stateless, state is in the database (high-availability page). Active-passive deployments with a load balancer that watches health are described as well.
- **Tuning knobs and their defaults** (configuration page): `AUTHENTIK_WEB__WORKERS` 2 (below 2 not recommended), `AUTHENTIK_WEB__THREADS` 4, `AUTHENTIK_WEB__MAX_REQUESTS` 1000, `AUTHENTIK_WORKER__PROCESSES` 1, `AUTHENTIK_WORKER__THREADS` 2 (below 2 not recommended unless you run several worker replicas). Where you cannot add replicas, raise these.
- **Database:** PostgreSQL 14 to 18; read replicas and connection poolers are supported with their own settings. With **transaction-mode** pooling (PgBouncer, Cloud SQL's managed pooler) set `AUTHENTIK_POSTGRESQL__DISABLE_SERVER_SIDE_CURSORS=true` **and** an `AUTHENTIK_POSTGRESQL__DIRECT__HOST` to PostgreSQL itself, because the worker's LISTEN/NOTIFY and advisory locks break otherwise.
- After an upgrade, slow admin pages may need `ANALYZE;` ([01](01-install.md)).

## 8. Smaller settings that matter

- **Trusted proxies:** narrow `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` to your real proxies ([02](02-https-and-proxy.md)).
- **PostgreSQL TLS:** set `AUTHENTIK_POSTGRESQL__SSLMODE` explicitly. The real default is `disable` (`authentik/lib/default.yml` at the tag and the Hardening page; the Configuration page's "Default: `verify-ca`" is wrong for this version). Use `verify-ca` or `verify-full` (with `AUTHENTIK_POSTGRESQL__SSLROOTCERT`) unless the database is on a trusted local socket.
- **Embedded outpost:** if you use no proxy providers or run standalone outposts, `AUTHENTIK_OUTPOSTS__DISABLE_EMBEDDED_OUTPOST=true`.
- **Content Security Policy** is not set by authentik on its own interface: set it at the reverse proxy, start from the docs' minimal policy (`default-src 'self'; img-src https: data:; object-src 'none'; frame-ancestors 'self'; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'`) and test, because a wrong policy silently breaks pages. Do not overwrite headers authentik already sets on `/media`. Consider `Strict-Transport-Security` (only when every host of the domain is HTTPS), `Referrer-Policy: strict-origin-when-cross-origin` or stricter.
- **Restrict configuration changes** (expressions, property mappings, prompts, blueprints, CAPTCHA stages) by blocking the API paths at the proxy if no one should edit them live: `/api/v3/policies/expression*`, `/api/v3/propertymappings*`, `/api/v3/stages/prompt/prompts*`, `/api/v3/managed/blueprints*`, `/api/v3/stages/captcha*`. Objects then change only through file-based blueprints.
- **Update checks** go to `version.goauthentik.io` every hour; `AUTHENTIK_DISABLE_UPDATE_CHECK=true` for air-gapped installs.
- **Do not mount** `/etc/timezone` or `/etc/localtime` (docs).

## 9. Production checklist

Tick each line before real users arrive.

| # | Check | Page |
|---|---|---|
| 1 | Public host name and scheme decided and final; HTTPS with a real certificate; proxy sets `X-Forwarded-Proto`, `Host`, `X-Forwarded-For`; trusted CIDRs narrowed | [02](02-https-and-proxy.md) |
| 2 | Version pinned in `.env` (`AUTHENTIK_TAG`); release notes read for every upgrade | [01](01-install.md) |
| 3 | `.env` / secrets outside Git; generated, unique; secret manager if possible | [01](01-install.md) |
| 4 | Ports 9000/9443 and 9300 not exposed to the internet; Docker socket not mounted unless needed | [01](01-install.md), this page |
| 5 | Named admins with MFA; superuser membership minimal; `akadmin` password strong or account deactivated; recovery command known | this page |
| 6 | MFA flow enforced (Not configured action = Configure or Deny); WebAuthn preferred | [05](05-beyond-oidc.md) |
| 7 | Password policy raised (15 characters, breach check) and bound to every place passwords are set | this page |
| 8 | Reputation policy with **Negate**, or CAPTCHA; notification rules for `login_failed`; proxy rate limits | this page |
| 9 | Unused flows (enrollment, recovery, passwordless) bound to policies or deleted; enumeration protection on | this page |
| 10 | OIDC clients: strict redirect URIs; only needed grants; PKCE; short access tokens; signing key on every provider | [03](03-blueprints.md), [04](04-connect-your-project.md) |
| 11 | APIs check signature, `iss`, `aud`, `exp`, scope and role; RS256 pinned | [04b](04b-apis-and-server-apps.md) |
| 12 | Signing certificate expiry on the calendar; rotation rehearsed | this page |
| 13 | SMTP configured and tested (`ak test_email`) | [05](05-beyond-oidc.md) |
| 14 | PostgreSQL TLS mode set explicitly; backups scheduled, off-host, **restore tested** | [01](01-install.md) |
| 15 | Health checks and metrics monitored; logs forwarded; event retention decided | this page |
| 16 | Blueprints in Git, mounted read-only; the config-changing API paths listed above blocked at the reverse proxy (only if no one edits them live) | [03](03-blueprints.md) |
| 17 | Sizing measured; replicas or a failover plan for the availability you promise | this page |
| 18 | Upgrade and rollback rehearsed on a copy | [01](01-install.md) |

Next: [07 Troubleshooting](07-troubleshooting.md).
