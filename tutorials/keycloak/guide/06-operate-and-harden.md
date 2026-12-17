---
title: "Guide 06: Operate and harden Keycloak"
verified: not yet run
updated: 2026-12-11
---

# Guide 06: Operate and harden

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [05 Beyond OIDC](05-beyond-oidc.md). Version: **Keycloak 26.8.2** (the repo pin). Sources: the Keycloak *Configuring Keycloak for production*, *Configuring the hostname*, *Configuring a reverse proxy*, *Configuring the Management Interface*, *Configuring the database*, *Configuring distributed caches*, *Configuring logging*, *Running Keycloak in a container*, *Bootstrapping and recovering an admin account*, *Importing and exporting realms*, *Health checks*, *Metrics*, *Event metrics*, *Tracing*, *High availability* (single-cluster and multi-cluster) guides, the *Server Administration Guide* (admin roles, brute force, events, keys, sessions, vault, client secret rotation) and the *Upgrading* guide (all read 2026-12-11). Nothing below was run. Every number comes from those pages or from this repo's realm file and is labelled; where the docs are silent, this page says "measure". The checklist at the end is the short form.

## 1. Administrator accounts and admin permissions

- **The first admin is temporary.** `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` create an administrator in the **master** realm **only when the master realm does not exist yet** (first start). The docs call it **temporary**: the console shows a warning banner and "the account needs to be removed manually". If the variables are still set on a later start, Keycloak logs that creating the initial admin failed and starts normally. Names default to `temp-admin` when you omit the username. The repo's root `compose.yaml` creates `kcadmin` this way ([01](01-install.md)); that is fine for the lab, not for production.
- **Replace the temporary admin (do these in order):**
  1. Sign in with the bootstrap account. Master realm > **Users > Add user**: a named person, e-mail, first and last name. **Credentials > Set password** with *Temporary* off, from a password manager.
  2. **Role mapping > Assign role** > the realm role **`admin`** (superuser, full access to every realm). Prefer narrower roles for people who do not need it (next bullets).
  3. Open a **private window** and sign in as the new admin. Enrol the second factor ([section 2](#2-mfa-passwords-brute-force)). Do not delete anything before this works.
  4. Create a **second** named admin, so one forgotten password or lost phone is not an incident. The documented last-resort recovery is the `bootstrap-admin` command ([07](07-troubleshooting.md)).
  5. Delete the temporary admin (Users > user > Delete). Remove `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` from the Compose file and `.env`, and recreate the container.
- **Use the master realm only to manage realms** (docs). Applications and their users live in other realms ([03](03-realm-as-code.md)). Admin roles are **not** for application access control: admin roles are not put into tokens through protocol mappers.
- **Least privilege.** The master realm has two global roles: `admin` (superuser) and `create-realm`. Each realm is also a client `<realm>-realm` in the master realm, and each realm has its own `realm-management` client, with roles such as `manage-users`, `view-users`, `query-users`, `manage-clients`, `view-clients`, `manage-realm`, `view-realm`, `manage-events`, `view-events`, `manage-identity-providers`, `manage-organizations`, `impersonation` and `realm-admin`. An admin with `manage-users` can assign admin roles only **that they hold themselves**. Admin roles count only when **mapped directly or through a group**, not via a protocol mapper.
- **Realm-local administrators.** Each realm has its own console at `/admin/<realm>/console`; give a team admin roles inside **their** realm instead of the master realm. If you do not want the master realm to administer a realm at all, see *Dedicated realm admin consoles* in the docs.
- **Delegated administration (fine-grained admin permissions v2).** The feature `admin-fine-grained-authz` (v2) is enabled by default; switch it on **per realm** under Realm settings > **Admin Permissions** and a **Permissions** section appears: create permissions on resource types (users, groups, clients, roles, organizations) with scopes such as `view`, `manage`, `map-roles`, and attach policies (user, group, role, aggregated). Each operation needs its own permission (`manage` without `view` makes the user invisible). Version 1 is **deprecated**.
- **Impersonation** is a role (`impersonation`) and a feature flag; a holder can become any user of the realm. Keep it for few people and watch it in the admin events ([section 5](#5-events-and-audit)).
- **Automation uses a service account, not a person.** `kc.sh bootstrap-admin service` creates a temporary admin service account (docs); for ongoing tools (Terraform, scripts) create a **confidential client with service accounts** and give it only the roles it needs. **26.8.2 changes** (*Upgrading* guide): the Admin REST API now requires the token's `aud` to contain the realm's Admin API URL and the `kc-admin-api` scope; the built-in `admin-cli` and `security-admin-console` have it, **your own clients need the `kc-admin-api` client scope assigned or get 401**. Creating or changing **protocol mappers** through the Admin API now needs the `manage-realm` role unless you list allowed mapper types under **Allowed protocol mapper types for client administrators** (realm settings; empty by default).

## 2. MFA, passwords, brute force

- **MFA for administrators first, then everyone.** Flows belong to a **realm**: the **master** realm has its own browser flow, so enforce the second factor **there** for the admins ([05](05-beyond-oidc.md), MFA: the *WebAuthn required* or the *OTP default* recipe). Enrol your factor and a second admin **before** you make it mandatory, and keep recovery codes.
- **Password policy.** A new realm "does not associate password policies with the realm": a one-character password is allowed. Set **Authentication > Policies > Password policy** *before* users exist: the policy applies to **new** passwords, so for existing users add **Update Password** or the **Expire password** policy. The guide lists: hashing algorithm (Argon2 is the default for non-FIPS and "significantly" cheaper in CPU than PBKDF2; changing the algorithm only affects a stored hash at the user's next login) and iterations (leave the default, -1), digits, lowercase, uppercase, special characters, not username, not e-mail, regular expression, expire password, not recently used (count or days), **password blacklist** (a UTF-8 file in `data/password-blacklists/`, Bloom-filter, 0.01 % false positives by default) and maximum authentication age. **I found no minimum-length entry in the 26.8.2 guide text**; check the console's *Add policy* list, and if none is offered enforce a length with the **Regular expression** policy, for example `.{14,}` (my suggestion, test it). Federated users (LDAP) are validated by the directory's own rules.
- **Brute force detection is OFF by default.** Realm settings > **Security defenses > Brute force detection** (per realm, **including master**). It applies to password, OTP and recovery codes. Modes: lock **permanently** (until an admin re-enables), **temporarily** (growing waits), temporary then permanent, plus **Maximum Secondary Authentication Failures** (`0` = off; the docs suggest about `100`) that locks an account permanently when an attacker already has the password and is guessing OTP. Documented defaults: **30** max login failures, quick login check 1000 ms, minimum quick login wait 1 minute; temporary mode: wait increment 1 minute, max wait 15 minutes, failure reset time 12 hours (keep it **greater than** max wait). A locked user still sees the **normal** "Invalid username or password" message (so the attacker cannot tell). Downside, in the docs' words: an attacker can **lock out accounts** (denial of service); pair it with proxy rate limits and an IPS fed from the log (`LOGIN_ERROR` lines carry the IP). Since **26.8** failure data is stored in the **database** (feature `login-failures` v2) and survives restarts. The repo's capstone realm sets `bruteForceProtected: true`.
- **Account enumeration and recovery.** Do not make "invalid user" distinguishable; a **reset-by-e-mail only** flow makes the account as safe as the mailbox ([05](05-beyond-oidc.md)). Self-registration with **reCAPTCHA** (Registration flow) and **Verify email** reduce abuse.
- **Read-only attributes and validation.** Keep **unmanaged attributes** `Disabled` or `Admin can edit` and give every profile attribute a **length validator** (docs: otherwise attackers can add "an unlimited number of attributes" and large values fill the caches).

## 3. Sessions and token lifetimes

Realm settings > **Sessions** and **Tokens**. The docs describe each field; they state few defaults, so the right-hand column shows what **this repo's realm file** sets and where the docs give a number.

| Setting | Where | Docs / repo value | Advice |
|---|---|---|---|
| Access token lifespan | Tokens | repo realm: `accessTokenLifespan` 300 s | Short is the main defence: an API cannot revoke a token before it expires. 5 minutes is a common choice. |
| SSO session idle | Sessions | repo realm: 1800 s | Inactivity timeout of the browser session. Refresh requests reset it. |
| SSO session max | Sessions | repo realm: 36000 s | Hard upper limit, even for active users. |
| Client session idle / max | Sessions and client Advanced tab | 0 = use the SSO values (docs) | Set shorter than the SSO values for sensitive clients; they bound the refresh token. |
| Offline session idle / max | Sessions | docs: offline tokens must be used at least once per **30 days** (or the idle value); with **Offline Session Max Limited** on, offline sessions end after **60 days** (editable) | Offline tokens survive logout: issue them only to clients that need them. |
| Login timeout / login action timeout | Sessions | docs: the authentication session "usually expires after 30 minutes" (login timeout) | Total time to finish a login, and per page. |
| Authorization-code lifetime (*Client login timeout*) | Tokens | docs: keep it **under 10 seconds** | A code is single-use; use PKCE. |
| Revoke refresh token | Tokens | off unless enabled | On = each refresh token usable once. Clients must store the newest one; offline tokens too. |
| Remember me | Login tab | off | Turns the SSO cookie into a persistent cookie (with its own idle/max values). |
| Action lifespans (verify e-mail, forgot password, admin-initiated) | Tokens | per action | User-initiated: short. Admin-initiated: long enough for offline users. |

Facts to remember: **Sign out all active sessions** invalidates SSO cookies but **does not revoke outstanding access tokens**; they expire on their own. To invalidate tokens issued before now set a **revocation (not-before) policy** (Sessions > Actions > Revocation > *Set to now*) and **Push** it to clients (only OIDC clients with the Keycloak adapter and an *Admin URL* honour the push). Since 26.x user sessions are persisted in the database (`persistent-user-sessions`, on by default), so they survive restarts and upgrades; **disabling that feature is deprecated since 26.8**. **Full scope allowed** (every realm role in the token) is **deprecated**: turn it off per client and add explicit role scope mappings, or enforce it for the whole realm with a client policy using the *Full Scope Disabled* executor. The repo realm still has it on for three test clients ([03](03-realm-as-code.md)); do not copy that to production.

## 4. Secrets and rotation

| Secret | What happens when it changes | Procedure |
|---|---|---|
| **Client secret** (confidential client) | The client cannot get tokens until updated. | Clients > client > **Credentials > Regenerate**, then update the app. With the **client secret rotation** policy (feature on by default; Realm settings > Client policies: profile with the `secret-rotation` executor, policy with condition `client-access-type = confidential`) a client can have **two** valid secrets at once; set *Secret expiration* and *Rotated secret expiration* (smaller). Rotation is **not automatic**: it happens when the client is updated (console *Regenerate*, Admin API, or a dynamic registration update). |
| **Realm signing key** | New tokens are signed with the new key. Tokens signed with the old key stay valid while the old key is **passive**. | See below: add a new key with higher priority, keep the old one passive, delete it later. |
| **PostgreSQL password** | Keycloak cannot connect until updated. | Change it in PostgreSQL (`ALTER USER ... PASSWORD ...`) and in `KC_DB_PASSWORD` (or a keystore); recreate Keycloak. Back up first. If it contains `$`, pass it as `KCRAW_DB_PASSWORD` (docs: `KC_` values are expression-evaluated and `$$` collapses). |
| **Bootstrap admin password** | Only used at first start. | Delete the account and the variables ([section 1](#1-administrator-accounts-and-admin-permissions)). |
| **SMTP password, LDAP bind credential, IdP client secrets** | The feature stops. | Update in the realm, or keep them in the **vault** (`${vault.key}`; file or Java KeyStore vault; the key is combined with the realm name). |
| **TLS certificate** | Browsers or proxies reject the connection. | Renew at the proxy ([02](02-https-and-proxy.md)); for Keycloak's own HTTPS replace `--https-certificate-*` files and restart. |

**Rotate realm keys (documented procedure).** Keycloak has **one active key pair at a time and any number of passive ones**; the active pair signs, passive pairs only verify, so rotation needs no downtime. The realm JWKS (`/realms/<realm>/protocol/openid-connect/certs`) lists the keys the realm has **enabled** (active and passive), so an API that refetches the JWKS can verify old and new tokens (the Authentik guide describes a single-key provider with no overlap; Keycloak is different).

1. Realm settings > **Keys > Providers > Add provider > `rsa-generated`** (or `rsa` to upload your own key, `java-keystore`). Set a **Priority higher than the current key**; the highest priority becomes active.
2. From now on new tokens and SSO cookies carry the new key; every login or refresh moves a session to it.
3. Leave the old provider in place (or set **Active** off to make it **passive**). The docs advise creating new keys every **three to six months** and deleting the old ones **one to two months** after. A user inactive in between must sign in again; **offline tokens** must be refreshed (by the app) before the old key is removed.
4. Delete the old provider (or set **Enabled** off). Do this in a quiet window and watch the 401 rate of your APIs.

**If a key is compromised** (docs): generate a new pair, **immediately** remove the compromised one, and push a not-before policy (Clients > `security-admin-console` > fill **Admin URL** > Advanced > Revocation **Set to now** > **Push**); REST and confidential clients need an Admin URL to receive the push.

**Where secrets must not go.** `build` options are **persisted in plain text** in the image (docs): never put passwords there (`db-password` is a runtime option for that reason). No secrets in Git, screenshots, realm JSON that you commit, or logs. The Java **KeyStore config source** (`--config-keystore`, with `kc.db-password` style aliases) keeps runtime secrets off the command line.

## 5. Events and audit

- **User events are not stored by default**: "only the error events are logged to the Admin Console and the server's log file". Realm settings > **Events > User events settings > Save events On**, set **Expiration**, choose saved types (LOGIN, LOGOUT, REGISTER, CODE_TO_TOKEN, REFRESH_TOKEN, UPDATE_CREDENTIAL, REMOVE_CREDENTIAL, SEND_RESET_PASSWORD, brute-force lockout events, identity-link events and others; each has an *error* twin). **Events fill the database**: always set an expiration.
- **Admin events** (Realm settings > Events > **Admin events settings > Save events On**) record every Admin Console and Admin API action, including who. **Include representation** stores the request JSON; it "can lead to storing a lot of information", so cap it with `--spi-events-store--jpa--max-field-length=2500` (the docs' example) and mind that representations can hold secrets. Turn both kinds of events on in **every** realm, including the master realm.
- **Listeners** (Realm settings > Events > **Event listeners**): `jboss-logging` writes events to the **server log** (category `org.keycloak.events`; error events at `WARN`; choose levels with `--spi-events-listener--jboss-logging--success-level=info --spi-events-listener--jboss-logging--error-level=error`). The log line looks like `type=LOGIN_ERROR, realmId=..., clientId=..., userId=..., ipAddress=..., error=invalid_user_credentials, ...` (the docs' example). `email` mails the user on login errors and credential changes (only if their e-mail is **verified**; lockout events are opt-in with `--spi-events-listener--email--include-events=...`).
- **Forwarding (my recommendation).** The database store is for browsing in the console and grows with traffic. For a long-term audit trail also keep the **log** (the `jboss-logging` listener above, JSON, [section 6](#6-logs-metrics-health-tracing)) in a log system, and keep the database retention short. Event **metrics** (`keycloak_user_events_total`) give counts for alerts (logins, failures, refreshes).
- **Watch for:** `LOGIN_ERROR` bursts, `USER_DISABLED_BY_TEMPORARY_LOCKOUT` / `..._PERMANENT_LOCKOUT`, admin events creating users or role mappings in `master`, impersonation, client secret changes, key provider changes.

## 6. Logs, metrics, health, tracing

**Management interface.** Health and metrics are served on a **separate management port, 9000** (option `http-management-port`), not on 8080/8443, so you can keep them off the public proxy; the reverse-proxy guide says **do not proxy 9000** and expose only `/realms/`, `/resources/`, `/.well-known/` (and block `/metrics`, `/health`). The management interface **inherits HTTPS** from the main server when TLS is configured (`http-management-scheme=http` switches it to plain HTTP). Both are **build options**: `KC_HEALTH_ENABLED=true`, `KC_METRICS_ENABLED=true` (the Containerfile in section 10 sets them).

**Logging.** Console logging is the default; for a log shipper use JSON: `KC_LOG_CONSOLE_OUTPUT=json` (format `ecs` with `KC_LOG_CONSOLE_JSON_FORMAT=ecs` for Elastic). Levels: root `KC_LOG_LEVEL=INFO`, per category `KC_LOG_LEVEL="INFO,org.keycloak.events:debug"` (comma list, as in the docs). `--log-mdc-enabled=true` adds `kc.clientId` and `kc.realmName` to every line (feature `log-mdc`, on by default). Debug and trace levels are verbose and can contain sensitive data: raise them for one category, for a short time.

**Health** (docs): `/health/started`, `/health/live` (only "is it running"; non-blocking, safe for restarts), `/health/ready` (initialised and the database reachable; use it for traffic) and `/health`. Answers: **200** or **503** with JSON such as `{"status": "UP", "checks": []}`. The image has **no `curl`**, so a Compose health check opens a TCP socket with bash (the form the repo's `compose.yaml` and the capstone chapter use, and the docs show for `HEALTHCHECK`):

```yaml
healthcheck:
  test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
```

That works for **plain HTTP** on 9000 (dev, or edge TLS with `http-management-scheme=http`). If the management interface uses HTTPS the bash trick no longer works; check from outside: `curl --head -fsS https://localhost:9000/health/ready` (docs). The docs say the `ready` health check **should not decide a restart** (the container may be busy; use `live` for that). With health on, the HTTP ports open **while** the database migration still runs and `ready` stays DOWN until it ends; `--server-async-bootstrap=false` makes the ports open only after init. The *Database* check needs metrics enabled too.

**Metrics** (docs): `GET /metrics` on 9000, OpenMetrics text format. Scrape from inside the network (add `scheme: https` and TLS settings if the management interface uses HTTPS):

```yaml
scrape_configs:
  - job_name: keycloak
    metrics_path: /metrics
    static_configs:
      - targets: ["keycloak:9000"]
```

For user-event counters start with `--metrics-enabled=true --event-metrics-user-enabled=true`; `--event-metrics-user-tags=realm,idp,clientId` adds dimensions (not for installations with many clients, memory). HTTP latency histograms: `--http-metrics-histograms-enabled=true` or `--http-metrics-slos=...`. The sizing guide names the metrics to read: `keycloak_user_events_total` (types `login`, `refresh_token`, `client_login`) and `keycloak_credentials_password_hashing_validations_total`.

**Tracing** (OpenTelemetry; feature `opentelemetry`, on by default; Authentik has no counterpart): `--tracing-enabled=true`. Default exporter: gRPC to **`http://localhost:4317`**, which inside a container is the container itself, so set `--tracing-endpoint=http://<collector>:4317`. Spans cover HTTP requests, database calls, LDAP calls and outgoing brokering calls; trace IDs appear in the log lines. **Default sampler `traceidratio` with ratio `1.0` samples every request: lower `--tracing-sampler-ratio` in production** (docs). Strip incoming `traceparent`, `tracestate`, `baggage`, `b3` and similar headers at the proxy (the reverse-proxy guide's header table), or outsiders can inject trace context.

## 7. Backups, upgrades, rollback

**The database is the source of truth. A realm export is not a backup.** The docs: the import/export process "has limitations to be used as a backup and restore mechanism"; consistency "is not guaranteed unless all Keycloak nodes are stopped"; exports do **not** include user and admin events, persisted sessions, workflow state or revoked tokens. The Server Administration Guide adds that console exports are "not suitable for backups" and that only **boot-time** exports (`kc.sh export` with the server stopped) are. Even those leave out the items above, so treat an export as a **configuration transfer** (see [03](03-realm-as-code.md)), never as your only recovery copy.

**What to back up:** (1) the PostgreSQL database; (2) the things outside it: your Containerfile or image tag, `conf/keycloak.conf` or environment, `providers/` JARs, `themes/`, TLS material, the truststore, the vault files, and the secrets store. Keep copies **off the host** and **test a restore** into an empty database.

Backup and restore with the example Compose file of section 10 (the `./backups` folder is mounted at `/backup` in the `postgres` container; a file written inside the container avoids PowerShell's redirect encoding):

```text
docker compose exec postgres pg_dump -U keycloak -d keycloak -Fc -f /backup/keycloak-2026-12-11.dump
```

Restore into a **stopped** Keycloak and a fresh or emptied database:

```text
docker compose stop keycloak
docker compose exec postgres pg_restore -U keycloak -d keycloak --clean --if-exists /backup/keycloak-2026-12-11.dump
docker compose start keycloak
```

Expected: no output from `pg_dump`; a `.dump` file in `./backups`; `pg_restore` prints nothing on success (typical, not captured). On Linux the `postgres` user in the container must be allowed to write to the bind-mounted folder; if it is not, create the folder with matching permissions. If the target database is not empty and `--clean` is not suitable for your case, create a new database and point `KC_DB_URL_DATABASE` to it.

**Upgrade procedure** (the *Upgrading* guide, 26.8.2):

1. **Read the migration changes** for every release between yours and the target. Examples in 26.8.2: the Admin API audience check and the protocol-mapper restriction (section 1), the SAML SOAP size limit and stricter SAML brokering ([05](05-beyond-oidc.md)).
2. **Back up the database** (above) and your configuration, themes and providers.
3. **Rolling updates** of **patch** releases are supported since 26.6 (feature `rolling-updates`, see the *Rolling Updates* guide to check that yours qualifies). For **minor and major** upgrades, **stop all old nodes** first.
4. Change the image tag (`FROM quay.io/keycloak/keycloak:26.8.2` in the Containerfile, rebuild so the optimized build matches) and start. **The database schema migrates automatically on the first start** of the new version; the default migration timeout is **30 minutes** (`--transaction-setup-timeout=60m` to raise it). Indexes on huge tables (over **300000 records**) are created later in the background where the database supports it. For a reviewed migration set `--spi-connections-jpa--quarkus--migration-strategy=manual`: Keycloak writes `keycloak-database-update.sql` and exits, you run it, then start.
5. **Custom installs** copy `providers/`, `themes/` and `conf/` (except `cache-ispn.xml`, which you re-apply on top of the new file) to the new directory. Compare custom **templates** with the new base theme.
6. **Expect side effects:** with `persistent-user-sessions` disabled all non-offline sessions are lost at upgrade; users in the middle of a login, password change or reset must restart (authentication sessions live in memory); migration is **not supported on the dev-file (H2) database**.

**Rollback = restore.** The schema is no longer compatible with the old server and "Keycloak does not support rolling back the database changes": put the **old image** back **and** restore the **database backup** taken before the upgrade. During a rolling update, old nodes issue Admin API tokens without the new audience, which new nodes reject with 401 (docs).

## 8. High availability and caching: what the docs promise, and the limits

- **`start` clusters by default.** Production mode enables distributed caches (`--cache=ispn`), nodes find each other with the **`jdbc-ping`** stack **through the database**, and node-to-node traffic is TLS-encrypted by default. `start-dev` forces `--cache=local`: **no cluster at all**. Firewalls must allow the cluster ports (see *Configuring distributed caches*).
- **What is cached where** (docs): realms, users, authorization data and keys are **local caches** per node (10,000 entries each by default; keys 1,000 for one hour) with invalidation messages over the replicated `work` cache. **User, client and offline sessions are in the database**, with an in-memory cache of up to 10,000 entries per node (`--cache-embedded-sessions-max-count` and siblings). **Authentication sessions** (a login in progress) and action tokens are distributed in memory; brute-force data is in the database since 26.8. `--spi-user-sessions--infinispan--use-caches=false` reads every session from the database (less memory and cluster traffic, more database load).
- **Tested topology (docs):** a single cluster on Kubernetes/OpenShift across three availability zones, Aurora PostgreSQL with a primary and **synchronously replicated** readers, **round-trip latency under 10 ms** between Keycloak instances. Tested load: 1,000,000 users at 300 requests per second; the docs scaled one setup to 30,000,000 users and 1,000 logins plus 20,000 refreshes per second using 6 pods with 40 vCPU and 8 GB each and a `db.r8g.16xlarge` database. Those are **their** hardware numbers, not yours.
- **Honest limits (docs):** even with three zones **downtime can still occur** on simultaneous node failures, **during Keycloak upgrades** (outside rolling patch updates), and when the platform fails; the database is a **single point of failure unless you replicate it synchronously**; "Keycloak depends on the underlying database to remain available". Deployers must design and test the end-to-end architecture themselves. Observed restore times in their tests: pod or node failure under 30 seconds.
- **Multi-cluster:** v2 (no external Infinispan, needs an external load balancer, sessions and authentication data in the database, "approximately twice the CPU usage and write IOPS" on the database, feature `stateless`) is the current design; **v1 (`multi-site`) is deprecated**. Single-cluster is the simple one; start there.
- **Sticky sessions are no longer a recommendation** (since the 26.6 optimisations): aim for even load distribution; the options `spi-sticky-session-encoder--infinispan--should-attach-route` (and `--remote--...`) are deprecated since 26.8 (set them to `false` to silence the warning).
- **Docker Compose is not HA.** The docs describe Kubernetes, OpenShift, virtual machines and bare metal. Two Keycloak containers on one host still share one host and one database: you would test clustering, not gain availability. I found no Compose HA blueprint in the docs.
- **Load shedding:** the request queue is unbounded by default; set `--http-max-queued-requests` (docs example: with about 200 requests per second per pod a queue of 1000 means waits up to about 5 seconds) so overload returns an immediate **503** instead of timing out. Readiness may flap under heavy load because it checks the database.

## 9. Resource sizing (only what the docs say)

From *Concepts for sizing CPU and memory resources* (single cluster; "use these values as a starting point and perform your own load tests"):

| Item | Docs figure | Notes |
|---|---|---|
| Base memory per node | **1250 MB** with realm data and **10,000 cached sessions** | Do not size to the quiet state: caches refill after a restart. |
| Heap in a container | **70 %** of the memory limit (JVM `-XX:MaxRAMPercentage=70`, initial 50 %), plus about **300 MB** non-heap | **Always set a container memory limit**: the heap is computed from it. Limit = (requested − 300 MB) / 0.7; the docs' example turns 1250 MB into about 1360 MB. |
| Password logins | **1 vCPU per 15 per second** (tested to 300/s) | Most CPU time is password hashing. |
| Client credential grants | 1 vCPU per 120 per second (tested to 2000/s) | Mostly TLS handshakes. |
| Refresh token requests | 1 vCPU per 120 per second (tested to 435/s) | |
| CPU headroom | add **150 %** | For spikes, start-up and failover; the docs saw performance drop sharply when pods were throttled. |
| More than 2500 concurrent clients | raise `users` cache to 2x and `realms` cache to 4x the client count | Otherwise the database is hit constantly. |
| Database (Aurora, multi-AZ) | per 100 login/logout/refresh per second: **1400 write IOPS**, **0.35 to 0.7 vCPU** | |

Measure your own inputs with the metrics from section 6 before you decide; no number above is a promise for another platform. **Thread and connection pools** (docs): make the initial, minimum and maximum database pool sizes **equal** (new connections are expensive); the request thread pool (`http-pool-max-threads`) defaults to 50 or more depending on CPU cores. **Minimum host:** the docs give no figure for a small Docker host; the capstone chapter advises at least 4 GB for Docker Desktop with the dev stack (an observation, not a Keycloak requirement).

## 10. Start-dev against start, and a production shape

| | `start-dev` (the repo's root `compose.yaml`) | `start` (production) |
|---|---|---|
| HTTP | enabled | **disabled** until you set `--http-enabled=true` (edge TLS) or configure HTTPS (`--https-certificate-file`, `--https-certificate-key-file`) |
| Hostname | strict hostname **off**; URLs from request headers | **required**: `--hostname` (or the explicit, unsafe `--hostname-strict=false`); URLs are fixed ([02](02-https-and-proxy.md)) |
| Database | `dev-file` (H2, inside the container): "not suitable for production", **cannot be migrated** | a supported database (`--db=postgres` and the `db-*` options) |
| Cache | `local`: no clustering | `ispn`: clustered, TLS-encrypted |
| Themes and templates | caching off | caching on |
| Build | `build` runs implicitly at every start | run `build` once, then `start --optimized` |
| Failure to be configured | starts | **refuses to start** (secure by default) |

Notes on the repo's file: `command: ["start-dev", "--import-realm"]` with H2 means the data lives in the container's file system, and `--import-realm` skips realms that already exist. It is a lab, not a template.

**Optimized image.** Build options (`db`, `health-enabled`, `metrics-enabled`, `features`, `cache`...) are fixed in a `build` step; runtime options (host names, credentials, proxy) are passed at start. A start with `--optimized` that finds a build option with a **different** value than the one built in **fails**; an equal value is ignored (docs). A `Containerfile` adapted from the docs (no keytool, because TLS ends at the proxy):

```dockerfile
FROM quay.io/keycloak/keycloak:26.8.2 AS builder

ENV KC_DB=postgres
ENV KC_HEALTH_ENABLED=true
ENV KC_METRICS_ENABLED=true

WORKDIR /opt/keycloak
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:26.8.2
COPY --from=builder /opt/keycloak/ /opt/keycloak/
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
```

| Line | Meaning |
|---|---|
| `FROM ...:26.8.2 AS builder` | The pinned version; never `latest` in production. |
| `ENV KC_DB`, `KC_HEALTH_ENABLED`, `KC_METRICS_ENABLED` | Build options: stored **in plain text** in the image, so no secrets here. |
| `RUN ... kc.sh build` | Applies them and creates the optimized server. |
| second `FROM` and `COPY --from=builder` | The final image carries the build result. |
| `ENTRYPOINT` | `kc.sh`, so `command: ["start", "--optimized"]` becomes `kc.sh start --optimized`. |

A production-shaped Compose file for a host that already has a TLS reverse proxy (an example to adapt; **not run**; put the secrets into `.env`, never into the file):

```yaml
name: keycloak-prod

services:
  postgres:
    image: postgres:17-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: keycloak
      POSTGRES_USER: keycloak
      POSTGRES_PASSWORD: ${KC_DB_PASSWORD:?set it in .env}
    volumes:
      - kc_pg_data:/var/lib/postgresql/data
      - ./backups:/backup
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U keycloak -d keycloak"]
      interval: 5s
      timeout: 5s
      retries: 20

  keycloak:
    build:
      context: .
      dockerfile: Containerfile
    image: code101/keycloak:26.8.2-optimized
    restart: unless-stopped
    command: ["start", "--optimized"]
    mem_limit: 2g
    depends_on:
      postgres:
        condition: service_healthy
    environment:
      KC_DB_URL_HOST: postgres
      KC_DB_URL_DATABASE: keycloak
      KC_DB_USERNAME: keycloak
      KC_DB_PASSWORD: ${KC_DB_PASSWORD:?set it in .env}
      KC_HOSTNAME: https://sso.example.com
      KC_HOSTNAME_ADMIN: https://sso-admin.internal.example.com
      KC_HTTP_ENABLED: "true"
      KC_PROXY_HEADERS: xforwarded
      KC_PROXY_TRUSTED_ADDRESSES: ${PROXY_ADDRESS:?set it in .env}
      KC_LOG_CONSOLE_OUTPUT: json
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KC_BOOTSTRAP_ADMIN_USERNAME:?first start only}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KC_BOOTSTRAP_ADMIN_PASSWORD:?first start only}
    ports:
      - "127.0.0.1:8080:8080"
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 10s
      timeout: 5s
      retries: 30
      start_period: 60s

volumes:
  kc_pg_data:
```

| Line | Meaning |
|---|---|
| `postgres` service, `kc_pg_data`, `./backups:/backup` | The database with a persistent volume and a folder for dumps (section 7). The `POSTGRES_PASSWORD` is read only when the data directory is first created. |
| `build`, `image` | Builds the optimized image from the Containerfile above. |
| `command: ["start", "--optimized"]` | Production mode, skipping the build check. |
| `mem_limit: 2g` | A limit is **mandatory** for the heap calculation. 2 GB is above the docs' 1360 MB calculation example; measure and adjust. |
| `KC_DB_URL_HOST`, `KC_DB_URL_DATABASE`, `KC_DB_USERNAME`, `KC_DB_PASSWORD` | Runtime database options (the vendor is the built-in `KC_DB`). For TLS to the database add `KC_DB_TLS_MODE=verify-server` and `KC_DB_TLS_TRUST_STORE_FILE` (docs). |
| `KC_HOSTNAME` | The **public** URL: it becomes `iss` in every token and the base of every link ([02](02-https-and-proxy.md)). Production mode refuses to start without it. |
| `KC_HOSTNAME_ADMIN` | Where the Admin Console lives (see "Restrict the Admin Console" below). Requires `KC_HOSTNAME` to be a full URL. |
| `KC_HTTP_ENABLED: "true"` | Plain HTTP between the proxy and Keycloak (**edge TLS termination**); production mode disables HTTP otherwise. Because no HTTPS certificate is configured, the management port 9000 is plain HTTP as well (it inherits the main server's TLS settings, docs), so the bash health check works. Keep both ports off the internet. For re-encrypt give Keycloak certificates instead ([02](02-https-and-proxy.md)); then 9000 is HTTPS too. |
| `KC_PROXY_HEADERS: xforwarded`, `KC_PROXY_TRUSTED_ADDRESSES` | Read `X-Forwarded-*` **only from your proxy** (the docs: by default headers are accepted from any source; without `proxy-headers` requests through a proxy get **403**). Use the proxy's IP or CIDR. If `start --optimized` ever reports that a **build** option differs from the built image, move that option to the `ENV` lines of the builder stage (the all-config page marks build options). |
| `KC_LOG_CONSOLE_OUTPUT: json` | Structured logs for a log system. |
| `KC_BOOTSTRAP_ADMIN_*` | First start only; delete after section 1. |
| `ports: "127.0.0.1:8080:8080"` | The proxy on the same host reaches 8080; nothing else does. |
| `healthcheck` | The repo's tested form, on port 9000 over HTTP. |

**Restrict the Admin Console to an internal host name.** The docs recommend a **different host name** for the Admin Console and Admin REST API than for the login pages, so administration is not exposed to the internet. Two parts, and the second is not optional:

1. `--hostname-admin https://sso-admin.internal.example.com` (above): the console and its resources use that address.
2. **Block the admin paths on the public proxy.** The docs state that `hostname-admin` "does not prevent accessing the Administration REST API endpoints via the frontend URL": you must restrict it **at the reverse proxy**. The recommended public paths are `/realms/`, `/resources/` and `/.well-known/` only; `/admin/` and the master realm (`/realms/master/`) stay internal; `/metrics` and `/health` are never proxied. In nginx (an example from those rules; **not run**; the TLS lines are in [02](02-https-and-proxy.md)):

```nginx
server {
    listen 443 ssl;
    server_name sso.example.com;

    proxy_set_header Host              $host;
    proxy_set_header X-Forwarded-For   $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-Host  $host;
    proxy_set_header X-Forwarded-Port  $server_port;

    location ^~ /realms/master/ { return 404; }
    location ^~ /realms/        { proxy_pass http://127.0.0.1:8080; }
    location ^~ /resources/     { proxy_pass http://127.0.0.1:8080; }
    location ^~ /.well-known/   { proxy_pass http://127.0.0.1:8080; }
    location /                  { return 404; }
}

server {
    listen 443 ssl;
    server_name sso-admin.internal.example.com;

    allow 10.0.0.0/8;
    deny  all;

    proxy_set_header Host              $host;
    proxy_set_header X-Forwarded-For   $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-Host  $host;
    proxy_set_header X-Forwarded-Port  $server_port;

    location / { proxy_pass http://127.0.0.1:8080; }
}
```

| Part | Meaning |
|---|---|
| `proxy_set_header X-Forwarded-*` | Headers are **overwritten** with the proxy's own values (docs: overwrite, do not append). Also strip the other spoofable headers of the docs' *header filtering* table. |
| `location ^~ /realms/master/ { return 404; }` | The administrative realm is not reachable from the internet. The longer prefix wins over `/realms/`. |
| `/realms/`, `/resources/`, `/.well-known/` | The public paths the docs list. Keep `/lb-check` only if you use the `stateless` or `multi-site` feature. |
| `location / { return 404; }` | Everything else, including `/admin/`, is not public. |
| second `server`, `allow`/`deny` | The internal admin host, limited to a private range (replace it with yours). Admin users also reach `/realms/master/` through this host. |

**Headers (CSP and friends).** Keycloak sets `X-Frame-Options` and `Content-Security-Policy` on **every response** by default, with a same-origin policy for iframes (docs: *Clickjacking*); change them in Realm settings > **Security defenses** per realm, and test every login page afterwards, because a wrong policy breaks pages silently. The docs I read do not list the other security headers; that tab shows more than two. Read its values **before** you add the same header at the proxy (duplicates are confusing), and add at the proxy what is missing: `Strict-Transport-Security` (only when every host of the domain is HTTPS), `Referrer-Policy`, `X-Content-Type-Options: nosniff`. Do not set a CSP at the proxy for the admin host without testing the Admin Console.

## 11. Smaller settings that matter

- **Realm "Require SSL"** (`sslRequired`): `external` allows plain HTTP only from private addresses, `none` is for experiments, **`all` in production** (docs). The repo realm uses `external`.
- **Truststore:** extra CA certificates for LDAPS, brokering to an internal IdP or an internal SMTP server go into `conf/truststores` or `--truststore-paths`; never turn hostname verification off (`tls-hostname-verifier=ANY` is "not for production").
- **Outgoing requests and SSRF:** clients can make Keycloak fetch URLs (JWKS URI, for example). Use client policies with the **Secure Client URIs** executors and keep Keycloak's DNS resolver from resolving public names to internal addresses (docs: *Mitigating SSRF*, *DNS rebinding*).
- **Redirect URIs:** exact and specific; never a bare `*`. Client policy *Secure redirect URIs enforcer* stops client administrators registering broad ones.

## 12. Production checklist

Tick each line before real users arrive.

| # | Check | Page |
|---|---|---|
| 1 | Public host name and scheme decided and final; HTTPS with a real certificate; `start` (not `start-dev`) with `--hostname`; proxy overwrites `X-Forwarded-*`; `KC_PROXY_TRUSTED_ADDRESSES` set | [02](02-https-and-proxy.md), section 10 |
| 2 | Image pinned (`26.8.2`), optimized build in CI; release notes and migration changes read for every upgrade | [01](01-install.md), section 7 |
| 3 | Secrets outside Git and outside the image; build options contain none; `KCRAW_` for passwords with `$` | section 4 |
| 4 | PostgreSQL (supported version) with TLS (`verify-server`) and a volume; **never** the dev-file database | section 10 |
| 5 | Port 9000 and 8080 not exposed to the internet; only `/realms/`, `/resources/`, `/.well-known/` proxied | section 6, 10 |
| 6 | Bootstrap admin replaced by named admins; temporary account and variables removed; a second admin exists; recovery command known | section 1, [07](07-troubleshooting.md) |
| 7 | MFA enforced in the **master** realm and for privileged users elsewhere; WebAuthn or passkeys preferred | section 2, [05](05-beyond-oidc.md) |
| 8 | Password policy set before users exist (length by regex if needed), blacklist considered; brute force detection **on** in every realm including master | section 2 |
| 9 | Admin console on an internal host name **and** admin paths blocked on the public proxy | section 10 |
| 10 | Realm `Require SSL` = `all`; user profile unmanaged attributes disabled; validators on attributes | section 2, 11 |
| 11 | Clients: exact redirect URIs, PKCE, short access tokens, Full scope allowed off, audience set | [03](03-realm-as-code.md), [04](04-connect-your-project.md) |
| 12 | APIs check signature, `iss`, `aud`, `exp`, scope and role; RS256 pinned; JWKS refetch tested against a **key rotation rehearsal** | [04b](04b-apis-and-server-apps.md), section 4 |
| 13 | Realm key rotation scheduled (3 to 6 months); client secret rotation policy for confidential clients | section 4 |
| 14 | SMTP configured and tested with a real action; verify-email and reset flows tried | [05](05-beyond-oidc.md) |
| 15 | User and admin events saved with an expiration; logs shipped (JSON); event metrics and alerts for failed logins and lockouts | section 5, 6 |
| 16 | Health (`ready`) and metrics monitored; tracing sampled low if enabled | section 6 |
| 17 | Backups of the **database** scheduled, off-host, **restore tested**; realm export not mistaken for a backup | section 7 |
| 18 | Sizing measured; memory limit set; `http-max-queued-requests` decided; HA design only as far as the database and platform allow | section 8, 9 |
| 19 | Upgrade **and** rollback (old image plus database restore) rehearsed on a copy | section 7 |
| 20 | Security headers checked in Security defenses and at the proxy; CSP changes tested on every login page | section 10 |

Next: [07 Troubleshooting](07-troubleshooting.md).
