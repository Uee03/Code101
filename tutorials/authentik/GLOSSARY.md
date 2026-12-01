# Authentik glossary

| Term | Plain meaning | First lesson |
|---|---|---|
| Identity provider (IdP) | A program that signs people in and issues tokens, such as Authentik or Keycloak | 01 |
| Authentik | An open-source identity provider built around flows and stages | 01 |
| Keycloak | The identity provider the Tasks and Teams capstones use; the comparison in Step 1 | 01 |
| Flow | An ordered list of stages that ends with a result: sign in, enroll, recover, authorize, sign out | 01 |
| Stage | One step of a flow, such as identification, password or user login | 01 |
| Policy | A rule that answers yes or no, for example "only members of this group" | 01 |
| Binding | The link that attaches a stage, policy, group or user to a flow or an application | 01 |
| Provider | The protocol an application uses to talk to authentik (OAuth2/OpenID Connect, SAML, LDAP, proxy) | 01 |
| Application | What a user sees on the dashboard; it needs exactly one provider | 01 |
| Slug | A short URL-safe name, for example `tasks-teams`, used in addresses | 01 |
| Group | A named set of users | 01 |
| Scope | A permission label an app asks for, such as `tasks:read` | 01 |
| Claim | One fact in a token, such as `roles` or `aud` | 01 |
| Scope mapping | A small expression that returns the claims a scope adds to a token (a property mapping of type scope mapping) | 01 |
| Public client | An app that cannot keep a secret (browser, phone, desktop), so it has no client secret and uses PKCE | 01 |
| Client ID | The public name of the client in authentik, here `tasks-clients`; it becomes the `aud` claim | 01 |
| PKCE | Proof Key for Code Exchange (RFC 7636): the app sends a hash of a secret first and the secret last; `S256` names the SHA-256 method | 01 |
| Redirect URI | The only addresses authentik may send the user back to after sign-in; strict means identical, regex means it must match a pattern | 01 |
| Loopback address | `127.0.0.1`, the address that always means "this computer"; desktop apps use it for the sign-in return (RFC 8252) | 01 |
| Issuer (`iss`) | The name of the server that signed a token; backends compare it character for character | 01 |
| Discovery document | The JSON file at `.well-known/openid-configuration` that lists all addresses of an OpenID Connect server | 01 |
| JWKS | JSON Web Key Set: the public keys that verify token signatures | 01 |
| Signing key | The certificate whose private key signs the tokens; without one authentik signs with HS256 | 01 |
| Subject (`sub`) | The id of the user in a token; the Subject mode of the provider decides how it is built | 01 |
| Named volume | Storage managed by Docker that survives container removal; `down -v` deletes it | 01 |
| Healthcheck | A command Docker repeats to ask whether a container is ready | 01 |
| Compose project | A named group of containers, networks and volumes (`-p code101-authentik`) removed together | 01 |
| `.env` / `.env.example` | The file with the real values (never committed) and the safe template | 01 |
| Worker | The authentik container that runs background jobs such as e-mail and cleanup | 01 |
| MFA | Multi-factor authentication: a second proof besides the password, such as WebAuthn | 01 |
| Reverse proxy | A server in front of authentik that terminates HTTPS | 01 |
| Blueprint | A YAML file that describes authentik objects (groups, providers, applications) so they can be applied again and kept in Git; applied atomically | Guide 03 |
| Blueprint instance | One applied copy of a blueprint, with its own context values | Guide 03 |
| Outpost | A separate authentik component (proxy, LDAP, RADIUS, RAC) that connects to the authentik API; its version must match the server | Guide 05 |
| Embedded outpost | The proxy outpost that runs inside the authentik server container | Guide 05 |
| Proxy provider | A provider that protects an app with no login protocol, either by proxying it or by answering forward-auth checks | Guide 05 |
| Forward auth | Your own reverse proxy asks the outpost whether a request is signed in and allowed, then serves the app itself | Guide 05 |
| SAML provider | A provider that signs users in to a service provider with SAML 2.0 (metadata, assertions, certificates) | Guide 05 |
| LDAP provider | A provider that shows authentik users and groups as an LDAP directory, served by an LDAP outpost | Guide 05 |
| SCIM provider | A provider that pushes users and groups from authentik to another application (a backchannel provider) | Guide 05 |
| Source | A connection from authentik to an outside user directory or social login (LDAP, OAuth, SAML, SCIM, Kerberos) | Guide 05 |
| Brand | Settings per domain: title, logo, background, CSS and the default flows | Guide 05 |
| Authenticator validation stage | The stage that asks for a second factor (TOTP, WebAuthn and more) during sign-in | Guide 05 |
| Reputation policy | A policy that scores failed and successful logins per user name and address and passes at or below a threshold | Guide 06 |
| Service account | A non-human user for scripts and integrations; uses app passwords or API tokens | Guide 03 |
| App password | A token used instead of a password by a service account or a protocol client | Guide 03 |
| Application entitlement | A named permission inside one application, bound to users or groups; the `entitlements` scope returns it | Guide 04 |
| Recovery key | A one-time sign-in link for an administrator, created from the command line when locked out | Guide 07 |
| Issuer mode | Whether each provider has its own issuer (default, based on the slug) or all share the root address | Guide 04 |
| Access token | The signed JWT a client sends to an API as a bearer token | Guide 04 |
| ID token | The signed JWT that tells the client who signed in; not meant for APIs | Guide 04 |
| Refresh token | A long-lived token that gets a new access token without a new sign-in; issued only with `offline_access` | Guide 04 |
| Audience (`aud`) | Who a token is meant for; in authentik the client ID of the provider that issued it | Guide 04 |
| Resource server | The API that checks tokens | Guide 04 |
| Confidential client | An app that keeps a client secret on a server, for example a server-rendered web app or a daemon | Guide 04 |
| RP-initiated logout | The app sends the browser to the end-session endpoint to sign the user out | Guide 04 |
| Back-channel logout | Authentik tells an app by a server-to-server call that a session ended | Guide 04 |
| Helm chart | The packaged way to install authentik on Kubernetes (`authentik/authentik`) | Guide 01 |
| Ingress | The Kubernetes object that routes outside HTTP(S) traffic to a service | Guide 01 |
| Pinned version | A fixed tag such as `2026.8.7` instead of a moving one, so upgrades happen when you decide | Guide 01 |
