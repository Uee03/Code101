---
title: "Guide 05: Beyond OIDC: SAML, LDAP, brokering, apps without login support, SCIM, MFA, self-service, e-mail, themes, organizations"
verified: not yet run
updated: 2026-12-11
---

# Guide 05: Beyond OIDC

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). This page is a map, not a manual: it tells you what exists in Keycloak, which official page to follow and the facts that surprise people. Version: **Keycloak 26.8.2** (the repo pin). Sources: the Keycloak *Server Administration Guide* (SAML clients, user federation, identity brokering, user profile, authentication flows, WebAuthn and passkeys, organizations, SCIM, themes, e-mail, vault), the *Enabling and disabling features*, *Configuring the hostname*, *Configuring a reverse proxy*, *Configuring trusted certificates* and *Working with themes* guides, and the oauth2-proxy *Keycloak OIDC* and *Configuration overview* pages (all read 2026-12-11, version 26.8.2 docs and oauth2-proxy 7.15.x docs). Where something depends on the Keycloak version it says so; features that are switched on or off by a **feature flag** are named with their flag (see the [feature table](#feature-flags-used-on-this-page)).

## What fits which need

| You have | Use in Keycloak | Extra component? |
|---|---|---|
| An app with OpenID Connect or OAuth 2 | OIDC client ([04](04-connect-your-project.md), [04a](04a-clients-spa-mobile-desktop.md), [04b](04b-apis-and-server-apps.md)) | No |
| An enterprise app that speaks SAML 2.0 | SAML client | No |
| Users that already live in LDAP or Active Directory | **User federation** (Keycloak reads from the directory) | No |
| Users that sign in with another identity provider or a social account | **Identity brokering** (Google, GitHub and so on, or any OIDC or SAML provider) | No |
| Windows domain users who should sign in without typing a password | Kerberos (SPNEGO), see the *Kerberos* chapter | A Kerberos setup |
| An app or device that can **only** speak LDAP or RADIUS | **Not offered.** The docs describe Keycloak as an LDAP *client* (federation); they describe no LDAP-server or RADIUS mode | Another product |
| A web app with **no** usable login protocol, or a legacy app | A reverse proxy that does OIDC in front of it (oauth2-proxy, Apache `mod_auth_openidc`, Envoy) | **Yes**, see below |
| An external system that should **create** users and groups in Keycloak | The built-in **SCIM API** (Keycloak is the receiver) | No |
| An app that wants users and groups **pushed** to it | Not found in the docs I read (see [SCIM](#scim)) | Check the app's own OIDC or SCIM client |
| Business partners or customers whose members must be kept apart inside one realm | **Organizations** | No |

Compared with the [Authentik guide](../../authentik/guide/05-beyond-oidc.md): Keycloak has **no outposts**. Everything above runs inside the one Keycloak server, except the proxy for apps without login support, which you run yourself.

## Feature flags used on this page

The *Enabling and disabling features* guide lists these as **supported and enabled by default** in 26.8: `organization`, `scim-api`, `passkeys`, `web-authn`, `recovery-codes`, `step-up-authentication`, `identity-brokering-api` (v1), `update-email`, `impersonation`, `admin-fine-grained-authz` (v2), `client-secret-rotation`. `twitter-broker` is enabled by default; `instagram-broker` is **deprecated** and disabled by default. Feature flags are **build options**: if you ever change one, run `build` again or start without `--optimized` ([06](06-operate-and-harden.md), section 9). A feature that is "enabled" at server level may still need a per-realm switch (organizations, SCIM).

## SAML clients

A **SAML client** lets a service provider (SP) such as an enterprise SaaS sign users in with Keycloak as the identity provider (IdP). Facts from the docs:

- **Admin Console > Clients > Create client > Client type SAML.** The **Client ID** is "often a URL" and **must match the issuer** that the SP puts into its `AuthnRequest`; Keycloak finds the client by that value.
- Both **POST** and **Redirect** bindings are supported; **Force POST Binding** makes Keycloak answer with POST even when the request used Redirect. There is also an Artifact binding option.
- **Metadata for the SP:** `https://<keycloak host>/realms/<realm>/protocol/saml/descriptor` (the *IDP entity descriptor*). Or the other way round: **Clients > Import client** reads the SP's own entity descriptor XML.
- **IdP-initiated login** is off until you fill **IDP-Initiated SSO URL name**; the URL is then `https://<keycloak host>/realms/<realm>/protocol/saml/clients/<url name>`.
- **Valid redirect URIs** must cover the SP's Assertion Consumer Service URL (a wildcard may only be at the end). **Master SAML Processing URL** is used for both the ACS and the single-logout URL unless the **Fine Grain SAML Endpoint Configuration** (Advanced tab) overrides them.
- **Signing and encryption.** **Sign Documents** and **Sign Assertions** use the realm key ([06](06-operate-and-harden.md), keys). **Signature Algorithm**: the docs say SHA1-based algorithms are deprecated and do not verify on Java 17 or higher SPs: choose an `*_SHA256` or stronger one. **Client Signature Required** and **Encrypt Assertions** need the SP's certificate: turn on **Use metadata descriptor URL** (Keycloak downloads and caches it) or import the certificate on the **Keys** tab. Generating the SP key pair inside Keycloak is **deprecated**: generate it outside and upload only the certificate.
- **Name ID Format** applies when the request names none (or always, with **Force Name ID Format**). Leave **Include AuthnStatement** on: switching it off hides the session length from the SP and "can create client sessions that do not expire".
- Attributes and roles are sent by **protocol mappers** on the client (the SAML counterpart of OIDC mappers).
- **Both sides remember the host name.** The descriptor URLs, the issuer and the endpoints use the public host name from `KC_HOSTNAME` ([02](02-https-and-proxy.md)); fix it before you give metadata to an SP.

**26.8.2 notes** (*Upgrading* guide): all SAML **SOAP** endpoints now reject request bodies over **120000 bytes** (raise with `--spi-login-protocol--saml--max-soap-message-request-size=<bytes>`); when Keycloak *consumes* SAML from an upstream IdP (brokering), an assertion must carry a valid **bearer** `SubjectConfirmation` and must not carry a `ProxyRestriction` condition, otherwise the login is rejected.

Next: the *Creating a SAML client* and *SAML* chapters of the Server Administration Guide.

## LDAP and Active Directory (user federation)

**User federation** connects Keycloak to an existing directory. Keycloak does **not** serve an LDAP directory itself (see the table above). **Admin Console > User Federation > Add LDAP providers.** Facts from the docs:

- **Passwords are never imported.** Keycloak copies user data into its own database (when **Import Users** is on) but "password validation always occurs on the LDAP server".
- **Decide Edit mode and Import Users when you create the provider.** `READ_ONLY` (no change from Keycloak, password updates not supported), `WRITABLE` (changes and passwords are written back to LDAP), `UNSYNCED` (changes stay in Keycloak). The initial **mappers** are generated from vendor, edit mode and import switch, and **changing the mode later does not rewrite them**.
- **Synchronisation:** a **Periodic full sync** and a **Periodic changed users sync**; the docs recommend clicking **Synchronize all users** once after creating the provider, then enabling the periodic *changed users* sync.
- **Mappers** copy more than attributes: user attribute, full name, hardcoded attribute and role, **role** and **group** mappers (LDAP groups become Keycloak roles or groups), a certificate mapper, and for Active Directory the **MSAD user account mapper** (disabled accounts and `pwdLastSet` become Keycloak account state).
- **LDAPS:** use a `ldaps://host:636` connection URL and add the directory's CA to the Keycloak truststore: put PEM or `.p12` files in `conf/truststores` or point `--truststore-paths` (an option or `KC_TRUSTSTORE_PATHS`) at them; without it Keycloak cannot trust the directory's certificate.
- **Failover:** several URLs **separated by spaces** (not commas; a comma plus space "silently discards the first URL"). They are tried left to right, the first reachable one wins, and all must be replicas of **one** directory (same `entryUUID` or `objectGUID`).
- **Directory passwords on OpenLDAP** are stored in clear text unless you enable the **LDAPv3 Password Modify Extended Operation**; the docs tell you to check a changed entry with `ldapsearch`.
- **A failing provider does not fail over.** Keycloak looks in its **local** database first, then in each provider; a failing high-priority provider makes logins and user searches fail. The docs advise a **local administrator account** that does not depend on LDAP, and the provider has an **Enabled** switch.
- **Secrets:** the bind credential can come from the vault (`${vault.key}`; the plain-text file and Java KeyStore vaults are built in), so it need not sit in the database in clear text.
- **Debugging:** raise the log level of the category `org.keycloak.storage.ldap` to `trace` (every LDAP query is logged). In Compose: `KC_LOG_LEVEL: "INFO,org.keycloak.storage.ldap:trace"`. Switch it back afterwards.

Next: the *Lightweight Directory Access Protocol (LDAP) and Active Directory* chapter. Federation is a user *source*: the realm, clients, roles and tokens of [03](03-realm-as-code.md) and [04](04-connect-your-project.md) work the same for federated users.

## Identity brokering and social login

An **identity provider** (IdP) entry in a realm makes Keycloak a **broker**: the login page shows a button, the user signs in at the other provider, and Keycloak issues **its own** tokens to your app. Your app never learns which provider was used. Facts from the docs:

- **Admin Console > Identity Providers > Add provider.** Social providers: Bitbucket, Facebook, GitHub, GitLab, Google, LinkedIn, Microsoft, OpenShift 4, PayPal, Stack Overflow, Twitter (Instagram is deprecated). Protocol providers: **OpenID Connect v1.0** (also generic OAuth 2.0) and **SAML v2.0**; for OIDC and SAML you can import from a discovery URL or metadata.
- **The recipe is always the same.** Add the provider in Keycloak, **copy the Redirect URI the page shows**, create an application on the other side (GitHub, Google, ...) with that redirect URI, then paste its client ID and secret back into Keycloak. The redirect URI is built from the provider's **alias** and your public host name, so choose the alias first and fix the host name ([02](02-https-and-proxy.md)).
- **Common settings:** **Hide on login page** (clients request the provider with `kc_idp_hint`), **Account linking only**, **Store tokens**, **Trust Email** (treat the provider's e-mail as verified; only turn it on for providers you trust), **Sync mode** (`import`, `force`, `legacy`), **First login flow** and **Post login flow**.
- **Skip the login form:** Authentication > Browser flow > gear icon on **Identity Provider Redirector** > **Default Identity Provider**. Authentication is then delegated and the rest of the browser flow does not run, so MFA after the upstream login needs a **Post login flow** (the docs show OTP as an example).
- **First login flow.** The default **first broker login** flow reviews the profile, creates the user if the e-mail or username is new, and otherwise lets the user **link** to the existing account after confirming by **e-mail or by re-authenticating**. The docs call the **Automatically Set Existing User** (auto-link) authenticator "dangerous" wherever users can self-register with arbitrary e-mail addresses: do not use it unless you curate registration. To allow only people who already exist, build the *Detect existing user* flow from the docs. The first login flow and the realm's **User registration** switch are independent.
- **SAML upstream providers** also have an **SP descriptor** at `https://<keycloak host>/realms/<realm>/broker/<alias>/endpoint/descriptor` to hand to the other side; see the 26.8.2 SAML notes above.

Next: *Integrating identity providers* and the page of your provider.

## Apps with no OIDC or SAML support

**Keycloak has no built-in proxy or forward-auth component** (Authentik's *proxy provider* and *outpost* have no counterpart here). The *Securing applications* guide says to use the OpenID Connect and SAML support of "the programming language, framework, or reverse proxy" you already run, and lists **Apache `mod_auth_openidc`** (OIDC) and **`mod_auth_mellon`** (SAML) among the recommended modules. The old Keycloak Gatekeeper became `louketo-proxy`, whose GitHub repository was **archived on 2020-12-07**: do not start with it. A maintained option that documents a Keycloak setup is **oauth2-proxy** (the *Keycloak OIDC* provider page); **Envoy** also has an OAuth2 HTTP filter (not read for this page: follow Envoy's own docs). The rest of this section is oauth2-proxy.

How it works: oauth2-proxy sits in front of the app, sends the browser to Keycloak (authorization code flow), keeps the session in a cookie, and forwards only authenticated requests to the **upstream** with the identity in headers. Create the Keycloak client first (Admin Console, as in the oauth2-proxy docs):

1. **Clients > Create client**: type OpenID Connect, **Client ID** `legacy-app`. **Client authentication On**, **Standard flow** only (untick *Direct access grants*).
2. **Valid redirect URIs**: `https://app.example.com/oauth2/callback` (exact; this is oauth2-proxy's `--redirect-url`).
3. **Credentials** tab: note the client secret.
4. **Client scopes > legacy-app-dedicated > Configure a new mapper > Audience**: *Included Client Audience* = `legacy-app`, **Add to ID token** On, **Add to access token** On. oauth2-proxy rejects a token whose `aud` is neither `--client-id` nor `--oidc-extra-audience` (the page above says so).
5. For role or group checks: realm role `app-user` assigned to the users (the stock `roles` scope maps realm roles; the docs warn that with **Full scope allowed** off you must add the role under *Scope*). For groups add a **Group Membership** mapper with claim name `groups` and, if you keep *Full group path*, write `/group` in `--allowed-group`.
6. Users need a verified e-mail: oauth2-proxy fails an unverified one unless you set `--insecure-oidc-allow-unverified-email`.

Then run oauth2-proxy. This file is **an example to adapt, not part of the repo stack**; the oauth2-proxy image tag is the release listed on its install page on 2026-12-11. Create the two secrets first and keep them in `.env`, not in the file. The cookie secret generator is the one from the oauth2-proxy docs:

```bash
python -c 'import os,base64; print(base64.urlsafe_b64encode(os.urandom(32)).decode())'
```

```yaml
services:
  oauth2-proxy:
    image: quay.io/oauth2-proxy/oauth2-proxy:v7.15.6
    restart: unless-stopped
    command:
      - --provider=keycloak-oidc
      - --http-address=0.0.0.0:4180
      - --upstream=http://legacy-app:8000/
      - --client-id=legacy-app
      - --redirect-url=https://app.example.com/oauth2/callback
      - --oidc-issuer-url=https://sso.example.com/realms/tasksteams
      - --skip-oidc-discovery=true
      - --login-url=https://sso.example.com/realms/tasksteams/protocol/openid-connect/auth
      - --redeem-url=http://keycloak:8080/realms/tasksteams/protocol/openid-connect/token
      - --oidc-jwks-url=http://keycloak:8080/realms/tasksteams/protocol/openid-connect/certs
      - --code-challenge-method=S256
      - --email-domain=*
      - --allowed-role=app-user
      - --cookie-secure=true
      - --reverse-proxy=true
      - --trusted-proxy-ip=<IP or CIDR of your TLS proxy>
    environment:
      OAUTH2_PROXY_CLIENT_SECRET: ${LEGACY_APP_CLIENT_SECRET:?set it in .env}
      OAUTH2_PROXY_COOKIE_SECRET: ${OAUTH2_PROXY_COOKIE_SECRET:?set it in .env}
```

| Line | Meaning |
|---|---|
| `image: ...:v7.15.6` | Pinned release; read the release notes before you change it. |
| `--provider=keycloak-oidc` | The Keycloak-aware OIDC provider; it is the one that understands `--allowed-role`. |
| `--http-address=0.0.0.0:4180` | Listen address inside the container (the default `127.0.0.1:4180` would not be reachable from another container). Do not publish it to the internet; your TLS proxy forwards `app.example.com` to it. |
| `--upstream=http://legacy-app:8000/` | The protected app. A trailing slash matches every path below it. |
| `--redirect-url` | Must equal the client's valid redirect URI. |
| `--oidc-issuer-url` | The **issuer exactly as it appears in tokens**: your public Keycloak URL plus `/realms/<realm>` (no `/auth` prefix in current versions). |
| `--skip-oidc-discovery`, `--login-url`, `--redeem-url`, `--oidc-jwks-url` | **Docker split address.** The browser reaches Keycloak at the public host name, the container at `http://keycloak:8080`. With `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true` (the repo's root `compose.yaml` sets it, [02](02-https-and-proxy.md)) the discovery document fetched through the internal name still reports the **public** issuer, so discovery against the internal URL cannot match the configured issuer. This is my reading of the Keycloak hostname docs and the oauth2-proxy option table, **not run**: if the container can reach the public URL, delete these four lines and let discovery work. |
| `--code-challenge-method=S256` | PKCE (the oauth2-proxy docs recommend `S256`). |
| `--email-domain=*` | Accept any e-mail domain; narrow it to your domain. |
| `--allowed-role=app-user` | Realm role required; a client role is written `<client id>:<role>`. |
| `--cookie-secure=true`, `--reverse-proxy=true`, `--trusted-proxy-ip` | The session cookie is HTTPS only. With `--reverse-proxy` set, give the proxies allowed to send `X-Forwarded-*`; if you leave it unset, oauth2-proxy "currently trusts all source IPs" (its docs). |
| `OAUTH2_PROXY_CLIENT_SECRET`, `OAUTH2_PROXY_COOKIE_SECRET` | Every flag has an environment form: upper case, `OAUTH2_PROXY_` prefix. The cookie secret must decode to 16, 24 or 32 bytes. |

What the app receives: by default (`--pass-basic-auth`, on by default) `X-Forwarded-User`, `X-Forwarded-Email` and `X-Forwarded-Preferred-Username`; `--pass-access-token` adds `X-Forwarded-Access-Token`. **The app must accept these headers only from oauth2-proxy**, never from the internet (Keycloak's own *reverse proxy* guide names the same spoofing risk for `X-Forwarded-Access-Token`: a client can forge it). Public paths: `--skip-auth-route` (method and regular expression). If you prefer your own proxy to ask oauth2-proxy per request (nginx `auth_request`), see `--set-xauthrequest` and the `/oauth2/auth` endpoint in the oauth2-proxy docs.

Next: oauth2-proxy *Keycloak OIDC* and *Configuration overview*; Keycloak *Securing applications* overview.

## SCIM

SCIM (System for Cross-domain Identity Management, RFC 7643 and 7644) is a REST API for users and groups. **In Keycloak it is a *server*:** an HR system or identity-governance product **sends** users and groups **to** Keycloak. This is the opposite direction of Authentik's SCIM *provider*. What I found in the 26.8 docs:

- It is the **`scim-api`** feature, listed as supported and enabled by default, **plus a per-realm switch**: Realm settings > General > **SCIM API** > On > Save. (Version-dependent: the SCIM chapter exists in the 26.8 docs; check the release notes of other versions.)
- Base URL: `https://<keycloak host>/realms/<realm>/scim/v2`; endpoints `/Users`, `/Groups` (GET, POST, PUT, PATCH, DELETE, plus `/.search`), `/ServiceProviderConfig`, `/ResourceTypes`, `/Schemas`.
- **Not supported** (the `ServiceProviderConfig` says so): bulk, sorting, ETags and **password changes** (`password` cannot be set through SCIM). Lists return at most **100** results per request; use `startIndex` and `count`. Only the **first** e-mail is stored.
- **Authentication:** an OAuth 2.0 **bearer token** from a **confidential** client with a service account. The token's **`aud` must equal the SCIM base URL exactly** (add an *Audience* mapper with *Included Custom Audience*); otherwise 401. Roles (on the `realm-management` client, in **both** the client's scope and the service account): `manage-users` for everything, or `view-users`, `query-users`, `query-groups` for read-only use. The docs say **Full Scope Allowed** is deprecated: switch it off on this client.
- **Administrators are protected:** users and groups that hold admin roles can be read only in a minimal form and cannot be changed through SCIM (403).
- **Attribute mapping** uses the realm's **User profile**: `username`, `email`, `firstName`, `lastName`, `enabled` map by default; other attributes need a SCIM mapping on the profile attribute and **admin view** (and **admin edit** to write) permission.

A first request against the repo stack (realm `tasksteams`, public URL `http://localhost:8180`; replace the secret placeholder; derived from the docs' curl examples, **not run**). Create the client `scim-client` as above, then in PowerShell:

```powershell
$body = @{
  grant_type    = "client_credentials"
  client_id     = "scim-client"
  client_secret = $env:SCIM_CLIENT_SECRET
}
$token = (Invoke-RestMethod -Method Post -Uri "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token" -Body $body).access_token
Invoke-RestMethod -Uri "http://localhost:8180/realms/tasksteams/scim/v2/Users" -Headers @{ Authorization = "Bearer $token"; Accept = "application/scim+json" }
```

or in bash with `jq`, as in the docs:

```bash
ACCESS_TOKEN=$(curl -s -X POST http://localhost:8180/realms/tasksteams/protocol/openid-connect/token \
  -d "grant_type=client_credentials" -d "client_id=scim-client" -d "client_secret=$SCIM_CLIENT_SECRET" | jq -r '.access_token')
curl http://localhost:8180/realms/tasksteams/scim/v2/Users -H "Authorization: Bearer $ACCESS_TOKEN" -H "Accept: application/scim+json"
```

Expected (not captured): a SCIM `ListResponse` JSON with `totalResults`, `itemsPerPage`, `startIndex` and `Resources`; the alice, bob and carol users appear, but a user that holds an admin role would show only `id`, `schemas` and `userName`.

**Provisioning *out* of Keycloak:** the docs I read describe no SCIM client and no connector that pushes users to other applications. (The 26.x **workflows** feature automates user lifecycle steps inside Keycloak; it is not a SCIM client.) If an application needs pushed users, check whether it can read from Keycloak through OIDC at login (just-in-time creation), through the Admin REST API, or through a custom provider (*Server Developer Guide*).

Next: the *Managing users and groups through SCIM* chapter.

## Multi-factor authentication (OTP, WebAuthn, passkeys, recovery codes)

Keycloak MFA is built from **authentication flows**: a flow is a tree of steps whose **requirement** is Required, Alternative, Disabled or (for sub-flows) Conditional. The built-in flows cannot be edited, but their requirements can, and you can duplicate a flow. Facts from the docs:

- **The default browser flow does not force MFA.** Its **Browser - Conditional 2FA** sub-flow runs only for users who already have a second factor (it starts with *Condition - User Configured*); **OTP Form** is Alternative in it, **WebAuthn Authenticator** and **Recovery Authentication Code Form** are **Disabled**. A user without a second factor signs in with the password alone.
- **Require OTP for everyone** (docs, "2FA conditional workflow examples", *OTP default*): keep the conditional 2FA sub-flow, then add a second step that, when the first was **not executed** (condition *sub-flow executed* with *not-executed*), requires **OTP Form**; the user is then pushed through OTP setup. The same chapter shows the stricter variant with **Deny Access** instead.
- **Require WebAuthn for everyone** (docs): in the browser flow set **Browser - Conditional 2FA** to **Required**, **OTP Form** to **Disabled** and **WebAuthn Authenticator** to **Required**. Users without a credential are made to register one. Before this, check **Authentication > Required actions > Webauthn Register** is enabled.
- **OTP** (Authentication > Policies > OTP Policy): the default algorithm is **SHA1** (SHA256 and SHA512 exist), **look around window** `1`, and "reusable code" is off. The look-around window exists for clock drift, so wrong codes with a drifting phone clock are a time problem ([07](07-troubleshooting.md)). Authenticator apps may not support every algorithm: test before changing.
- **WebAuthn** (Policy tabs **WebAuthn Policy** for two-factor and **WebAuthn Passwordless Policy** for passwordless): relying party name defaults to `keycloak`; the **Relying Party ID** defaults to the host part of Keycloak's base URL, and a credential is bound to it, so **changing the public host name later orphans every registered key**. Set **User Verification Requirement** to `required` for the strong setting; the passwordless policy defaults to `required` for user verification and discoverable credentials.
- **Passkeys** (feature `passkeys`, enabled by default): Realm settings > Login > **Enable Passkeys**, using the **WebAuthn Passwordless Policy** and the **Webauthn Register Passwordless** required action. The login form then offers autofill (conditional UI) and a **Sign in with Passkey** button; **Passkey Mediation** (`conditional` by default, `none`, `optional`, `required`, `silent`) controls what happens on page load and browser behaviour varies. When a passkey was used, the default flow skips the OTP step (*Condition - credential*); to always ask for a second factor, disable that condition.
- **Recovery codes** (feature `recovery-codes`): 12 sequential one-time codes, a backup for another factor: enable the **Recovery Authentication Codes** required action and set the *Recovery Authentication Code Form* to Alternative in the conditional 2FA sub-flow.
- **Lock-out safety:** an administrator can delete a user's second factor in the console (Users > user > Credentials). If **everyone including the admin** is locked out by an enforced factor, the docs' recovery route is a temporary admin **service account** and `kcadm` to delete the credential ([07](07-troubleshooting.md)).
- **Brute force on OTP:** set **Maximum Secondary Authentication Failures** ([06](06-operate-and-harden.md)); OTP can actually be brute forced once the password is known.
- **Step-up authentication** (`step-up-authentication`, `step-up-authentication-saml`): different authentication levels per request, via the `acr_values` and LoA mapping; see the *Creating a browser login flow with step-up mechanism* section.
- **Users enrol and manage factors themselves** in the **Account Console** (`/realms/<realm>/account`): *Signing in*.

Next: *Configuring authentication* (password policies, OTP policies, flows, WebAuthn, passkeys, recovery codes).

## Self-service: sign-up, recovery, profile

All of these are switches in **Realm settings > Login** plus flows and required actions:

- **User registration** adds a *Register* link (Authentication > Flows > *registration*; optional **Terms and Conditions**, and **reCAPTCHA** after you set the site key and secret). Even with registration off, users can still appear through an administrator, **identity brokering** (first login flow) or **user federation**.
- **Verify email** (realm switch, needs SMTP below): with registration on, the password is then set **after** the e-mail is verified (the docs recommend this; the older "always set password on register form" option is deprecated).
- **Forgot password** adds the link and uses the *Reset Credentials* flow. **A reset link means the account is only as safe as the mailbox.** By default the reset also asks users who have OTP to set it up again; the docs show how to disable that (*Reset - Conditional OTP* sub-flow), which I would not do for privileged accounts. You can also choose **Force login after reset** (`only-federated` is the default).
- **Remember me** turns the session cookie into a persistent one; **Edit username** and **Email as username** override username settings of the user profile.
- **Required actions** (Authentication > Required actions; per user or **Set as default action** for every new user): Update Password, Configure OTP, Verify Email, Update Profile, Terms and Conditions, Webauthn Register and others. **They also run in the background:** *Verify Profile* appears whenever a user's data no longer satisfies the user profile, and an *Update Password* is forced when a password policy expires. A pending required action blocks the password grant ([07](07-troubleshooting.md), "Account is not fully set up").
- **Application-initiated actions**: an OIDC app can send `kc_action=UPDATE_PASSWORD` (or `CONFIGURE_TOTP`, `webauthn-register`, ...) in the login URL. The user can cancel it (you get `kc_action_status=cancelled`) or remove the parameter, so an app that must *know* an OTP exists has to check, for example the `acr` claim.
- **User profile** (Realm settings > **User profile**): the declarative definition of which attributes exist, who may view or edit them and how they are validated. By default only `username`, `email`, `firstName` and `lastName` are managed; **other attributes are ignored** ("unmanaged attributes" are `Disabled`). Prefer `Disabled` or `Admin can edit`; avoid `Enabled`, which exists for old realms. The **JSON editor** tab holds the same data. To add an attribute `department` that users may read but only administrators change, add this object to the existing `attributes` list (do not replace the list; the four default attributes must stay):

```json
{
  "name": "department",
  "displayName": "Department",
  "validations": {
    "length": { "max": 64 }
  },
  "permissions": {
    "view": ["admin", "user"],
    "edit": ["admin"]
  }
}
```

| Line | Meaning |
|---|---|
| `"name"` | The attribute key in the user, in the Admin API and in mappers. |
| `"displayName"` | The label on forms (may be an i18n key). |
| `"validations": { "length": ... }` | A cap on the value: the docs say attributes "should have a validation that restricts the amount of data". |
| `"permissions"` | `view` and `edit` take `user` and/or `admin`; edit implies view. |

An optional `"required": {}` would make the field mandatory (the docs: an empty object means always required); a required attribute that existing users lack triggers *Verify Profile* at their next login, so add it in a quiet window. To put the attribute into tokens, add a **User Attribute** mapper to a client scope ([04](04-connect-your-project.md)).

Next: *Managing user attributes*, *Allowing users to self-register*, *Defining actions required at login*.

## E-mail (SMTP)

In Keycloak SMTP is a **realm setting stored in the database**, not a server environment variable: **Realm settings > Email tab**. Fields (docs): **From**, **From display name**, **Reply to**, **Envelope from**, **Host**, **Port**, **Encryption** (tick one of the checkboxes, SSL or StartTLS; the docs say you will most likely need port 465 for SSL/TLS), **Authentication** (username, and password **or** a token fetched from an OAuth 2.0 token URL with client credentials), **Allow UTF-8**.

- **The password and token client secret can come from the vault** (`${vault.smtp_password}`-style expression), so the secret need not sit in the realm. The vault expression is combined with the realm name to find the entry (default resolver `REALM_UNDERSCORE_KEY`); see the *Using a vault to obtain secrets* chapter.
- **Realm as code:** `smtpServer` is part of the realm JSON of [03](03-realm-as-code.md); keep the password out of Git (placeholder or vault). Import runs only when the realm does not exist yet.
- **Token authentication (XOAUTH2)** is documented for Microsoft 365 (verified by a test, contributed by the community); the docs say Google Mail is **not** supported this way and AWS SMTP needs a password.
- **Test it** with a real action: **Users > user (with an e-mail) > Credentials > Credential Reset**, choose **Verify Email**, *Send Email* (docs). If nothing arrives, the docs point at the realm SMTP settings and the user's address. Also read the server log.
- **Link hosts come from the hostname setting:** the e-mail links use `KC_HOSTNAME` ([02](02-https-and-proxy.md)); a wrong value sends users to a wrong or unreachable address.
- The **Email event listener** (Realm settings > Events > Event listeners > `email`) mails the user on login errors, password and credential changes ([06](06-operate-and-harden.md)); it only mails users with a **verified** e-mail address.

## Themes and branding

Themes change the look of the **login**, **account**, **admin** and **email** pages (and the *welcome* page by server option). Facts (*Working with themes*, *Configuring themes*):

- **Select per realm:** Realm settings > **Themes** tab (login, account, admin console, email). The *master* realm's Admin Console theme sets the master console.
- **Do not edit the bundled themes** (they live inside a JAR); create your own theme that **extends** a bundled one so upgrades stay simple. A theme is a folder `themes/<name>/<type>/` (type `login`, `account`, `admin`, `email`) with a `theme.properties`, optional `resources/css`, `resources/img`, `messages` and `.ftl` templates.
- **Minimal login theme** from the docs (a stylesheet only): `themes/mytheme/login/theme.properties`:

```properties
parent=base
import=common/keycloak
styles=css/styles.css
```

and `themes/mytheme/login/resources/css/styles.css`:

```css
.login-pf body {
    background: DimGrey none;
}
```

The docs' example **replaces** the parent styles ("the only styles being applied are those from your custom stylesheet"); to keep them, list the parent stylesheet first, as in `styles=css/login.css css/styles.css`. **26.x caveat:** the new login theme (feature `login`, version 2) is the default in 26.8, and I did not verify which `parent` and stylesheet names it expects; open the *Working with themes* guide and the bundled themes' `theme.properties` before copying this to a real realm.
- **While developing**, start with `--spi-theme--static-max-age=-1 --spi-theme--cache-themes=false --spi-theme--cache-templates=false`; **turn caching back on in production** (the docs say it "will significantly impact performance").
- **Deploy:** copy the folder into `themes/` (in the container: mount it to `/opt/keycloak/themes/<name>`), or ship a **JAR** with `META-INF/keycloak-themes.json` (better in production and clusters: versioned). **Templates execute on the server**: install only themes you trust and restrict write access to `themes/` and `providers/` (docs).
- **E-mail text** lives in the theme's `email/messages/messages_en.properties` (for example `passwordResetSubject`, `passwordResetBody`, `passwordResetBodyHtml`). Email images need **absolute** URLs: `${url.resourcesUrl}`, not `Path`.
- **Identity provider icons:** `kcLogoIdP-<alias> = fa fa-lock` in the login `theme.properties`.
- **Templates are upgrade debt:** the docs advise using CSS and the user profile before overriding `.ftl` files, and comparing your templates with the new base theme after every upgrade ([06](06-operate-and-harden.md)).

## Organizations

An **organization** (feature `organization`, enabled by default in 26.8; a **per-realm** switch) represents a business partner or customer inside one realm: its own members, groups, domains and identity providers. Facts from the docs:

- **Realm settings > Organizations > On > Save**, then **Organizations** appears in the menu. Name and **alias** (URL-friendly, **cannot be changed later**), optional **redirect URL**, **domains**, attributes.
- **Members** are *managed* (exist only through the organization) or *unmanaged* (ordinary realm users added to it); onboarding by **invitation link** or through an **identity provider** linked to the organization (auto-membership).
- **Domains** match the e-mail domain: *exact* (`example.com`) or *wildcard* (`.example.com`, with subdomains); the most specific match wins. With **identity-first login**, a user is routed to the identity provider of their organization by e-mail domain.
- **Tokens:** a client that requests the **`organization`** scope receives an `organization` claim with the organizations the user belongs to.
- **Permissions:** the admin roles `manage-organizations`, `view-organizations` and `query-organizations`; fine-grained permissions include an Organizations resource type.
- **Disabling an organization** stops its members from signing in (including through its identity providers) but does not disable the providers themselves.
- Not a replacement for realms: users still live in **one** realm, with one set of realm roles and clients. Use separate realms when tenants must not share any configuration.

Next: *Managing organizations*.

Next: [06 Operate and harden](06-operate-and-harden.md).
