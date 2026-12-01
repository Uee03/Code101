---
title: "Guide 05: Beyond OIDC: SAML, LDAP, proxy and forward auth, SCIM, MFA, sources, e-mail, branding"
verified: not yet run
updated: 2026-12-01
---

# Guide 05: Beyond OIDC

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). This page is short on purpose: it tells you what exists, which official page to follow and the few facts that surprise people. Each section ends with the official page to open next. Sources: the authentik *Providers*, *SAML*, *LDAP*, *Proxy*, *Forward auth*, *Caddy*, *SCIM*, *Outposts*, *Sources*, *Authenticator validation stage*, *Email*, *Branding*, *Events* and *Service accounts* pages, plus the bundled example blueprints (read 2026-12-01).

## What fits which need

| You have | Use | Needs an outpost? |
|---|---|---|
| An app with OpenID Connect or OAuth 2 | OAuth2/OIDC provider ([04](04-connect-your-project.md)) | No |
| An enterprise app that speaks SAML 2.0 | SAML provider | No |
| An app or device that can only do LDAP | LDAP provider | **Yes** |
| A network device that needs RADIUS | RADIUS provider | **Yes** |
| A web app with **no** login protocol you can use, or a legacy app | Proxy provider (proxy mode or forward auth) | **Yes** (the embedded outpost counts) |
| An app that wants users and groups **pushed** to it | SCIM provider (a backchannel provider) | No (the worker runs it) |
| Users who must come from another directory or social account | A **source** (LDAP, Kerberos, OAuth, SAML, SCIM, social logins) | No |
| Remote desktop access in the browser | RAC provider | Yes |

Facts about outposts (docs): an outpost is a separate deployment of an authentik component that connects to the authentik API with a service account and token created with it; it receives configuration changes over a WebSocket; **its version must match the server's**; the server container has an **embedded outpost** for proxy providers. Docker Compose deployments with the Docker socket mounted can let authentik deploy outposts itself; otherwise deploy them manually (docs: *Manual outpost deployment* for Docker Compose and Kubernetes). The lesson's file and the hardened option of [01](01-install.md) have no socket, so use the manual form.

## SAML

A **SAML provider** lets a service provider (SP) such as an enterprise SaaS sign users in with authentik as the identity provider. Facts from the docs:

- Two bindings: HTTP Redirect and HTTP POST. One unified endpoint handles sign-on and sign-out: `/application/saml/<application_slug>/`; IdP-initiated login: `.../init/`; metadata download: `.../metadata/`.
- The default IdP entity ID and issuer is the metadata URL `https://sso.example.com/application/saml/<slug>/metadata/`; an **EntityID/Issuer override** exists for SPs that demand another string. **Both the SP and authentik remember the host name**: another reason to fix the public URL first ([guide](../GUIDE.md)).
- You can **create the provider from the SP's metadata XML** (import) or **export** authentik's metadata to the SP.
- Certificates: a signing certificate (authentik signs assertions), optional verification and encryption certificates, signing and digest algorithm settings.
- Attributes are sent through **SAML property mappings** (a separate type from OAuth scope mappings).

Next: *SAML Provider* and *Create a SAML provider*.

## LDAP

The **LDAP provider** exposes users and groups of authentik as an LDAP directory for software that only speaks LDAP. It runs in an **LDAP outpost**.

- Default Base DN `DC=ldap,DC=goauthentik,DC=io` (**unique per provider** if you run several); users under `ou=users,<base DN>`, groups under `ou=groups,<base DN>`, a virtual group per user under `ou=virtual-groups`.
- Returned user attributes include `cn`, `uid`, `uidNumber`, `mail`, `memberOf`, `ak-active`, `ak-superuser`; custom user attributes are returned as LDAP attributes.
- LDAPS (SSL or StartTLS) through the provider's **Certificate** and **TLS Server Name** settings; code-based MFA works over LDAP.
- LDAP clients bind with a **service account** (docs: "LDAP bind users" are a typical service account).
- Listen addresses `AUTHENTIK_LISTEN__LDAP` default `[::]:3389` and `AUTHENTIK_LISTEN__LDAPS` default `[::]:6636`.

A manual LDAP outpost for Docker Compose, from the docs (add to `compose.override.yml`; replace the host and token; the token is shown for the outpost you create under **Applications > Outposts**):

```yaml
services:
  authentik_ldap:
    image: ghcr.io/goauthentik/ldap:${AUTHENTIK_TAG}
    ports:
      - 389:3389
      - 636:6636
    environment:
      AUTHENTIK_HOST: https://sso.example.com
      AUTHENTIK_INSECURE: "false"
      AUTHENTIK_TOKEN: token-generated-by-authentik
```

`${AUTHENTIK_TAG}` must come from `.env` and equal the server's version. Put the real token into `.env` and reference it (`${LDAP_OUTPOST_TOKEN}`) rather than writing it into the file. `AUTHENTIK_INSECURE` set to `"true"` skips certificate verification of the connection to authentik: development only. If the outpost reaches authentik by an internal address that differs from the public URL, the docs mention the optional `AUTHENTIK_HOST_BROWSER`.

Do not confuse this with the LDAP **source**, where authentik reads from your directory ([Sources](#sources-and-social-login)).

Next: *LDAP Provider* and *Create an LDAP provider*.

## Proxy provider and forward auth, for apps with no OIDC support

The **proxy provider** protects applications that "do not support native authentication protocols such as OIDC, SAML, or LDAP". Three modes (docs):

| Mode | Use when |
|---|---|
| **Proxy** | The authentik outpost proxies traffic to one upstream application. |
| **Forward auth (single application)** | Your existing reverse proxy serves the app and asks the outpost only whether the request is authenticated and authorized. Each app can have its own policies. |
| **Forward auth (domain level)** | One provider protects many apps under one parent domain (set the **Authentication URL** and the **Cookie domain**). **No per-application rules**: use single-application mode when apps need different access. |

The outpost passes the identity to your app in headers, for example `X-authentik-username`, `X-authentik-groups` (pipe separated), `X-authentik-entitlements`, `X-authentik-email`, `X-authentik-name`, `X-authentik-uid` and meta headers about the provider and application. Sign out at `/outpost.goauthentik.io/sign_out` on the host that serves the outpost. For paths that must stay public, use the provider's **Unauthenticated Paths** or **URLs** (each line is a regular expression; a pattern that fails to compile is skipped with a warning, so a typo silently leaves a path **authenticated**). Your upstream must only trust these headers from the outpost or proxy, never from the internet.

The official **Caddy** template for forward auth (single application and domain level), as published:

```text
app.company {
    route {
        # always forward outpost path to actual outpost
        reverse_proxy /outpost.goauthentik.io/* http://outpost.company:9000

        # forward authentication to outpost
        forward_auth http://outpost.company:9000 {
            uri /outpost.goauthentik.io/auth/caddy

            # capitalization of the headers is important, otherwise they will be empty
            copy_headers X-Authentik-Username X-Authentik-Groups X-Authentik-Entitlements X-Authentik-Email X-Authentik-Name X-Authentik-Uid X-Authentik-Jwt X-Authentik-Meta-Jwks X-Authentik-Meta-Outpost X-Authentik-Meta-Provider X-Authentik-Meta-App X-Authentik-Meta-Version

            # optional, in this config trust all private ranges, should probably be set to the outposts IP
            trusted_proxies private_ranges
        }

        # actual site configuration below, for example
        reverse_proxy localhost:1234
    }
}
```

`app.company` is the external host of the app, `outpost.company` the outpost (with the embedded outpost it can be the authentik host itself). Templates for **nginx**, **Traefik**, **Envoy** and **HAProxy** are on their own pages next to it; use the one for the proxy you run. Two cautions from the docs: when the outpost proxies to an HTTPS upstream you must reach the outpost over HTTPS as well, and **do not put the forward-auth middleware in front of authentik itself** (redirect loop; [02](02-https-and-proxy.md)).

Next: *Proxy provider*, *Forward auth* and the page for your proxy.

## SCIM

SCIM (System for Cross-domain Identity Management) is an API for provisioning users and groups. In authentik the **SCIM provider** (SCIM 2.0) **pushes** users and groups from authentik to another application. Facts (docs):

- It needs the application's SCIM base URL (usually ends in `/v2`) and an authentication token; authentik must be able to reach the endpoint.
- It is always a **backchannel provider**: it is added to an application **in addition to** the main SSO provider.
- Changes are sent when a user or group is created, changed or deleted, plus a **full synchronisation once an hour**. The work runs in the **worker**, in batches of 100.
- Attributes are built by SCIM property mappings, merged in name order; invalid data stops the sync.
- Authenticating with short-lived OAuth tokens instead of a static token is an **Enterprise** feature.
- For the other direction (authentik **receives** users from another system) there is a **SCIM source**.

Next: *SCIM Provider* and *Create a SCIM provider*.

## Multi-factor authentication (TOTP, WebAuthn and more)

MFA in authentik is two kinds of stages: **setup** stages let a user enroll an authenticator (TOTP, WebAuthn / FIDO2 / passkeys, static recovery codes, Duo, SMS, e-mail) and the **Authenticator Validation stage** checks one during sign-in. Facts (docs, authenticator validation and hardening pages):

- The validation stage normally sits after identification and password and before **User Login** in the authentication flow.
- **Not configured action**: *Skip* (no MFA), *Deny*, or *Configure* (inject a setup stage and continue). The stock flow lets users without an authenticator through. The hardening page calls this the biggest single change you can make to a flow: choose *Configure* or *Deny*. (The hardening page uses the older labels "Continue" and "Force the user to configure"; the stage page uses *Skip*, *Deny*, *Configure*. The meaning is the same.)
- Restrict **Device Classes** (all are enabled by default); WebAuthn alone removes phishable factors such as TOTP and SMS. Set **WebAuthn User verification** to *Required*. Leave the four throttling factors at their default of 1 (exponential back-off).
- To require two different methods, add two validation stages with different device classes, each set to *Configure*.
- An example flow with 2FA ships as a blueprint (`flows-login-2fa.yaml` in the bundled `blueprints/example/` folder; import it from **Flows > Import** with **Local path**).

Next: *Authenticator validation stage* and the pages of the setup stages.

## Sources and social login

A **source** connects authentik to an external user directory or social login. Docs: categories are protocols (Kerberos, LDAP, OAuth, SAML, SCIM), property mappings (how data from the source becomes authentik fields), directory synchronisation (Active Directory, FreeIPA) and social logins (Apple, Discord, Twitch, Twitter and many more). To show a source on the sign-in page, edit the **default-authentication-identification** stage of the **default-authentication-flow** and add it to **Selected Sources**. You can bind a policy to a source to control whether its users may use an application. Create the application on the other side (GitHub, Google and so on) with the redirect URI that authentik's source page shows, then enter its client ID and secret in the source. Users who arrive through a source become authentik users; decide in the source's enrollment flow whether they may sign up.

Next: *Sources* and the page for your provider.

## Self-service: sign-up, recovery, profile

Self-service features are **flows** selected in the **brand** (System > Brands): *Recovery flow* (adds a "forgot password" link), *Unenrollment flow*, *User settings flow*, the authentication and invalidation flows, and others. Example blueprints for enrollment (two-stage and with e-mail verification), invitation-based enrollment, e-mail recovery, e-mail magic-link login and unenrollment ship in the bundled `blueprints/example/` folder. Important hardening facts from the docs: unlinking a flow from the login screen does **not** disable it, it stays reachable at `/if/flow/<slug>/`; bind a policy to the enrollment, recovery and passwordless flows or delete the ones you do not want. **A recovery flow that only needs an e-mailed link makes the account as secure as the mailbox.** Users can also be created by **invitation** (docs: *Invitations*) and users manage their own settings in the user interface (`/if/user/`).

## E-mail (SMTP)

The worker sends e-mail: administrator alerts, release notices, notification rules and any **Email stage** (verification, recovery) that uses the global settings. Configure it with environment variables and recreate the containers (docs). In `.env`:

```dotenv
AUTHENTIK_EMAIL__HOST=smtp.example.com
AUTHENTIK_EMAIL__PORT=587
AUTHENTIK_EMAIL__USERNAME=authentik@example.com
AUTHENTIK_EMAIL__PASSWORD=<smtp password, no quotation marks>
AUTHENTIK_EMAIL__USE_TLS=true
AUTHENTIK_EMAIL__USE_SSL=false
AUTHENTIK_EMAIL__TIMEOUT=10
AUTHENTIK_EMAIL__FROM=authentik@example.com
```

| Variable | Meaning (docs) |
|---|---|
| `AUTHENTIK_EMAIL__HOST` / `__PORT` | SMTP server (defaults `localhost` and `25`). Common ports: 25, 587 (STARTTLS), 465 (implicit TLS). |
| `__USERNAME` / `__PASSWORD` | Empty means no SMTP authentication is attempted. Do not add quotation marks. |
| `__USE_TLS` | STARTTLS ("explicit TLS"), usually with 587. |
| `__USE_SSL` | Implicit TLS, usually with 465. **Never enable both.** |
| `__TIMEOUT` | Connection timeout in seconds (default 10). |
| `__FROM` | Sender address; `Name <account@domain>` shows a display name. Use a valid address of your domain. |

Apply with `docker compose up -d`, then test from the worker:

```text
docker compose exec worker ak test_email you@example.com
```

Expected: the command reports success and the message arrives (typical; exact wording not captured). Some hosting providers block outgoing SMTP ports; then use a relay on another port. For a private CA put the CA file into the server and worker containers and point `SSL_CERT_FILE` at it (docs). An Email stage may use its **own** SMTP settings instead of the global ones; `ak test_email <address> -S <stage name>` tests that stage.

## Branding

A **brand** applies to one domain, a wildcard or as the default (System > Brands). Settings: **Branding title** (browser tab and UI), **Logo**, **Favicon**, **Default flow background** and **Custom CSS** (both from 2025.4.0), the default flows (authentication, user switch, invalidation, recovery, unenrollment, user settings, device code), and an optional **default application** for external users. Logo, favicon and background use the shared file picker: uploads need the `/data` volume (or S3), otherwise use external URLs ([01](01-install.md) section F). Brand settings can be kept in a blueprint (`authentik_brands.brand`; check the schema for the fields).

Next: [06 Operate and harden](06-operate-and-harden.md).
