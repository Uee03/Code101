# Keycloak settings for Tasks and Teams (local practice)

Instance: `http://localhost:8180`, Compose project `code101-keycloak`, Keycloak 26.8.2.
Always open it as `localhost`, never `127.0.0.1`: the hostname is fixed to `http://localhost:8180` and the issuer is built from it.

## Realm
| Setting | Value |
|---|---|
| Realm name | tasksteams |
| Access Token Lifespan (Realm settings, Tokens) | 5 Minutes |
| Revoke Refresh Token (Realm settings, Tokens) | Enabled |
| Brute Force Mode (Realm settings, Security defenses, Brute force detection) | Lockout temporarily |
| Max login failures (same page) | 5 |

## Realm roles and users
| Realm role | Description | Users |
|---|---|---|
| admin | Manages teams, reads the audit log | alice |
| member | Works on tasks in the teams they belong to | bob, carol |

| Username | First name | Last name | E-mail | Realm role |
|---|---|---|---|---|
| alice | Alice | Admin | alice@tasksteams.test | admin |
| bob | Bob | Member | bob@tasksteams.test | member |
| carol | Carol | Member | carol@tasksteams.test | member |

Every user has Email verified On and a throwaway password with Temporary Off. Never reuse a real password.

## Client scopes
| Name | Type | Include in token scope | Mapper |
|---|---|---|---|
| tasks:read | None | On | none |
| tasks:write | None | On | none |
| tasks:admin | None | On | none |
| tasks-api-audience | None | Off | Audience: Included Client Audience tasks-api, Add to access token On |

The built-in scope `roles` stays as it is: its mapper `realm roles` writes the realm roles into `realm_access.roles`.

## Clients
| Client ID | Client authentication | Flows | PKCE Method | Valid redirect URIs | Valid post logout redirect URIs | Web origins |
|---|---|---|---|---|---|---|
| tasks-api | On | none | not applicable | none | none | none |
| tasks-web | Off (public) | Standard flow | S256 | http://localhost:4200/auth/callback and http://localhost:5173/auth/callback | http://localhost:4200/login and http://localhost:5173/login | http://localhost:4200 and http://localhost:5173 |
| tasks-mobile | Off (public) | Standard flow | S256 | com.code101.tasks:/oauth2redirect | com.code101.tasks:/logout | none |
| tasks-desktop | Off (public) | Standard flow | S256 | http://127.0.0.1/* | none | none |

| Client ID | Default client scopes added by hand | Optional client scopes added by hand | Full scope allowed | Role scope mappings |
|---|---|---|---|---|
| tasks-api | none | none | Off | none |
| tasks-web | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |
| tasks-mobile | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |
| tasks-desktop | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |

Optional extra client, for scripts only: `tasks-smoke`, Client authentication Off, only Direct access grants On, default client scopes tasks:read, tasks:write, tasks:admin and tasks-api-audience, Full scope allowed Off, role scope mappings admin and member.
