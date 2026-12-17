---
title: "Guide 04a: Clients for Keycloak: Angular, React, Flutter, mobile and desktop"
verified: not yet run
updated: 2026-12-11
---

# Guide 04a: Clients (Angular, React, Flutter, mobile, desktop)

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Read [04 Connect your project](04-connect-your-project.md) first: it explains the endpoints, client types, redirect URIs, scopes, audience and the PKCE exchange. Every snippet below is adapted from the library's own documentation or from the repository's capstone lessons (named in each section), uses the values of [04](04-connect-your-project.md) (realm `myrealm`, public client `myapp-web`, audience scope `myapp-api-audience`, API `https://api.example.com`) and was **not run**. For local development replace `https://sso.example.com` by `http://localhost:8080` (the capstones use `http://localhost:8180`).

Versions checked on the package registries on 2026-12-11: `keycloak-js` 26.2.5, `angular-oauth2-oidc` 22.0.2, `oidc-client-ts` 3.5.0, `react-oidc-context` 3.3.1 (npm); `flutter_appauth` 13.2.0, `flutter_secure_storage` 11.2.0 (pub.dev). The capstone lessons pin `angular-oauth2-oidc` 22.0.2, `oidc-client-ts` 3.5.0, `react-oidc-context` 3.3.1 and `flutter_appauth` 13.0.0. Pin the version you install and read its changelog before you upgrade.

All of these are **public clients**: no client secret, PKCE with S256, tokens kept in memory or in the platform's secure storage. For the clients of the **Tasks and Teams** capstones (Angular, React, Flutter, C, C++) the exact files are in the capstone chapters (`capstones/web-angular/tutorials/phase-2-auth/02-sign-in-keycloak.md`, `capstones/web-react/tutorials/phase-2-auth/02-sign-in.md`, `capstones/mobile-flutter/tutorials/phase-2-auth/02-auth.md`, `capstones/desktop-c` and `capstones/desktop-cpp`, folder `phase-3-auth`) and in the 201 lesson on Angular [OIDC login with PKCE and route guards](../../angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md); this page is the generic version for your own project.

## 0. keycloak-js or a plain OIDC library?

Keycloak documents two routes for a browser app. The official page *Planning for securing applications and services* says that most protocol support already exists in the language or framework, that leveraging it "is a key aspect to make your application fully compliant with security standards and best practices, so that you avoid vendor lock-in", and that Keycloak's own client adapters "should be used as a last resort if you cannot rely on what is available from the application ecosystem". At the same time its recommended client-side route for JavaScript is its own `keycloak-js` adapter (the Node.js adapter is marked end of life on that page). So you choose:

| | `keycloak-js` (official adapter) | A standard OIDC library (`angular-oauth2-oidc`, `oidc-client-ts`, AppAuth, ...) |
|---|---|---|
| Fit | Keycloak only | Any OpenID Connect provider: you can move to another provider by changing the issuer and claims |
| Setup | `url`, `realm`, `clientId`; it builds the addresses itself | `issuer` (discovery) and `clientId`; you check which discovery rules the library enforces |
| Features | PKCE `S256` by default, silent `check-sso`, session status iframe (single sign-out detection), `updateToken()`, parsed token (`tokenParsed.realm_access`), DPoP support, per-version docs from the Keycloak team | Code flow with PKCE, silent refresh through the refresh token, logout through `end_session_endpoint`, framework helpers (Angular DI, React context) |
| Limits | The docs: the iframe features "rely on third-party cookies" and are limited or disabled in browsers that block them; the built-in Cordova adapters are deprecated | Single sign-out detection is up to you (short tokens, back-channel logout, or refresh failing) |
| Version coupling | Published separately from the server since 26.x; the server docs say which versions work together; test after every upgrade | Standards only |

**Opinion:** for one Keycloak-only application the adapter is the shortest path and it is the one Keycloak maintains; for a library or product that may meet other providers, or when your framework has a strong OIDC package (Angular), use the standard library. Both are public-client flows with PKCE; the checks in [04 section 9](04-connect-your-project.md) are the same.

## 1. Angular with angular-oauth2-oidc

Source: the library README (code flow with PKCE, `provideOAuthClient`, `logOut`) and the repository's Angular lesson, which runs it against the capstone realm. The README states that code flow plus PKCE needs `responseType: 'code'`. Install: `npm install angular-oauth2-oidc` (22.0.2 on 2026-12-11; the version number follows the Angular major).

| What to set | Value |
|---|---|
| `issuer` | `https://sso.example.com/realms/myrealm` (no trailing slash; the library adds `/.well-known/openid-configuration`) |
| `clientId` | `myapp-web` |
| `redirectUri` | exactly one of the client's **Valid redirect URIs**, here `<origin>/auth/callback` |
| `postLogoutRedirectUri` | one of the **Valid post logout redirect URIs**, here `<origin>/` |
| `scope` | `openid profile email myapp:read` (an optional scope such as `myapp:read` must be in this list to be granted; default scopes need not be) |
| `responseType` | `code` |
| `strictDiscoveryDocumentValidation` | `true`, the default: **every Keycloak endpoint starts with the issuer**, so the check passes (the capstone lesson keeps it on) |
| Roles for the UI | `realm_access.roles` of the **access token** (the ID token has no roles by default) |

**File: `src/app/auth/auth.config.ts`**

```typescript
import { AuthConfig } from 'angular-oauth2-oidc';

export const authConfig: AuthConfig = {
  issuer: 'https://sso.example.com/realms/myrealm',
  clientId: 'myapp-web',
  redirectUri: window.location.origin + '/auth/callback',
  postLogoutRedirectUri: window.location.origin + '/',
  responseType: 'code',
  scope: 'openid profile email myapp:read',
  requireHttps: 'remoteOnly',
  strictDiscoveryDocumentValidation: true,
  timeoutFactor: 0.75,
  showDebugInformation: false,
};
```

`requireHttps: 'remoteOnly'` allows plain `http` for `localhost` only. `timeoutFactor: 0.75` renews at 75 percent of the token's life. Both settings, and `strictDiscoveryDocumentValidation: true`, are the values of the repository's Angular lesson.

**File: `src/app/auth/claims.ts`** (shared helper, used again in the React section)

```typescript
// For showing or hiding screens only. It does not verify anything: the API verifies the token.
export function claimsOf(token: string): Record<string, unknown> {
  const payload = token.split('.')[1] ?? '';
  const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
  const bytes = Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
  return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
}
```

A JWT is three base64url parts separated by dots; the middle part is the claims JSON. `atob` needs the ordinary base64 alphabet, hence the two `replace` calls, and `TextDecoder` turns the bytes into text so that non-ASCII names survive.

**File: `src/app/auth/auth.service.ts`**

```typescript
import { Injectable, inject } from '@angular/core';
import { OAuthService } from 'angular-oauth2-oidc';
import { authConfig } from './auth.config';
import { claimsOf } from './claims';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly oauth = inject(OAuthService);

  async init(): Promise<void> {
    this.oauth.configure(authConfig);
    await this.oauth.loadDiscoveryDocumentAndTryLogin();
    this.oauth.setupAutomaticSilentRefresh();
  }

  login(): void {
    this.oauth.initCodeFlow();
  }

  logout(): void {
    this.oauth.logOut();
  }

  get isLoggedIn(): boolean {
    return this.oauth.hasValidAccessToken();
  }

  get accessToken(): string {
    return this.oauth.getAccessToken();
  }

  // For hiding menu items only. The API decides.
  get roles(): string[] {
    const token = this.oauth.getAccessToken();
    if (!token) return [];
    const claims = claimsOf(token) as { realm_access?: { roles?: string[] } };
    return claims.realm_access?.roles ?? [];
  }
}
```

**File: `src/app/auth/auth.interceptor.ts`**

```typescript
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

const apiBase = 'https://api.example.com';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  if (!request.url.startsWith(apiBase) || !auth.accessToken) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${auth.accessToken}` } }));
};
```

Only requests to your own API get the token: sending it to every URL would hand it to third parties.

**File: `src/app/app.config.ts`**

```typescript
import { ApplicationConfig, inject, provideAppInitializer } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideOAuthClient } from 'angular-oauth2-oidc';
import { routes } from './app.routes';
import { AuthService } from './auth/auth.service';
import { authInterceptor } from './auth/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor])),
    provideOAuthClient(),
    provideAppInitializer(() => inject(AuthService).init()),
  ],
};
```

**File: `src/main.ts`**

```typescript
import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { appConfig } from './app/app.config';

bootstrapApplication(App, appConfig).catch((error) => console.error(error));
```

(`App` in `./app/app` is the root component name of a recent Angular CLI; a project created with an older CLI calls it `AppComponent` in `app.component.ts`. `app.routes.ts` is your router file; it must contain a route for `/auth/callback`, which may be an empty component, because Keycloak redirects there.)

| Piece | Why |
|---|---|
| `loadDiscoveryDocumentAndTryLogin()` | Downloads the discovery document, then, if the URL carries `code` and `state`, exchanges the code (README: "you have to execute the following code when bootstrapping"). |
| `initCodeFlow()` | Starts the redirect to Keycloak (with `code_challenge`, method S256). |
| `logOut()` | Clears the stored tokens and goes to the `end_session_endpoint` from discovery. Keycloak needs `id_token_hint` or `client_id` together with `post_logout_redirect_uri` ([04 section 8](04-connect-your-project.md)); the repository's Angular lesson uses this call against the capstone realm. `revokeTokenAndLogout()` revokes the tokens first. |
| `setupAutomaticSilentRefresh()` | Renews before expiry. With the code flow it uses the **refresh token**, which Keycloak returns by default; you do **not** need `offline_access` (which would give an offline token that outlives the SSO session). With **Revoke Refresh Token** on, the library stores the new refresh token from each refresh. |
| `provideAppInitializer` | Angular 19 and later. For older Angular call `init()` from `APP_INITIALIZER` or from your root component. |
| Tokens in `sessionStorage` | The library's default store; any script on the page can read it. The capstone lesson replaces it with an in-memory store (see section 4). |

**Common mistakes**

1. **Redirect URI mismatch:** a different port, `127.0.0.1` against `localhost`, a trailing slash, or the route `/auth/callback` missing. Keycloak shows its "Invalid parameter: redirect_uri" page (typical text) and never comes back.
2. **Issuer typed with a trailing slash or another host:** the library compares the document's `issuer` with yours; typical symptom: a rejected discovery document in the console, no redirect. Use exactly the issuer of [04 section 2](04-connect-your-project.md).
3. **Optional scope missing from `scope`:** the token has no `myapp:read` in `scope`, and the API answers 403.
4. **Roles read from the ID token:** `realm_access` is in the access token only (04 section 5). Decode the access token for the UI, or switch **Add to ID token** on for the `realm roles` mapper.
5. **CORS error on the token request:** the SPA's origin is not in the client's **Web origins** (04 section 4).

## 2. React with oidc-client-ts and react-oidc-context

Source: the README of `react-oidc-context` (which wraps `oidc-client-ts`), the `oidc-client-ts` documentation, and the repository's React lesson (it pins `oidc-client-ts` 3.5.0 and `react-oidc-context` 3.3.1 and keeps the user store in memory). `oidc-client-ts` implements the authorization code grant with PKCE and does not support the implicit grant. It builds the discovery address from `authority` by adding `/.well-known/openid-configuration`. `automaticSilentRenew` is on by default and renews with the refresh token shortly before the access token expires. Install: `npm install oidc-client-ts react-oidc-context`.

| What to set | Value |
|---|---|
| `authority` | `https://sso.example.com/realms/myrealm` |
| `client_id` | `myapp-web` |
| `redirect_uri` | one of the client's **Valid redirect URIs**, here `<origin>/auth/callback` |
| `post_logout_redirect_uri` | one of the **Valid post logout redirect URIs**, here `<origin>/` |
| `scope` | `openid profile email myapp:read` |
| Role claim | `realm_access.roles` in the **access token** |

**File: `src/main.tsx`**

```tsx
import React from "react";
import ReactDOM from "react-dom/client";
import { AuthProvider, type AuthProviderProps } from "react-oidc-context";
import App from "./App";

const oidcConfig: AuthProviderProps = {
  authority: "https://sso.example.com/realms/myrealm",
  client_id: "myapp-web",
  redirect_uri: window.location.origin + "/auth/callback",
  post_logout_redirect_uri: window.location.origin + "/",
  scope: "openid profile email myapp:read",
  // The README: remove the code and state from the URL after sign-in,
  // otherwise silent renewal breaks after a page refresh.
  onSigninCallback: () => {
    window.history.replaceState({}, document.title, "/");
  },
};

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <AuthProvider {...oidcConfig}>
      <App />
    </AuthProvider>
  </React.StrictMode>
);
```

**File: `src/claims.ts`**

```typescript
// For showing or hiding screens only. It does not verify anything: the API verifies the token.
export function claimsOf(token: string): Record<string, unknown> {
  const payload = token.split(".")[1] ?? "";
  const base64 = payload.replace(/-/g, "+").replace(/_/g, "/");
  const bytes = Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
  return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
}
```

**File: `src/App.tsx`**

```tsx
import { useAuth } from "react-oidc-context";
import { claimsOf } from "./claims";

export default function App() {
  const auth = useAuth();

  if (auth.isLoading) return <p>Loading...</p>;
  if (auth.error) return <p>Sign-in error: {auth.error.message}</p>;

  if (!auth.isAuthenticated || !auth.user) {
    return <button onClick={() => void auth.signinRedirect()}>Log in</button>;
  }

  const access = claimsOf(auth.user.access_token) as { realm_access?: { roles?: string[] } };
  const roles = access.realm_access?.roles ?? [];

  const call = async () => {
    const response = await fetch("https://api.example.com/me", {
      headers: { Authorization: `Bearer ${auth.user?.access_token}` },
    });
    console.log(response.status);
  };

  return (
    <div>
      <p>
        Hello {auth.user.profile.preferred_username as string} ({roles.join(", ")})
      </p>
      <button onClick={call}>Call the API</button>
      <button onClick={() => void auth.signoutRedirect()}>Log out</button>
    </div>
  );
}
```

| Piece | Why |
|---|---|
| `AuthProvider` | Holds the `UserManager` and the `User` in a React context and handles the callback by reading `code` and `state` from the URL; you need no route component for the callback. |
| `useAuth()` | `isLoading`, `isAuthenticated`, `user`, `error`, `signinRedirect`, `signoutRedirect`, `removeUser`. |
| `user.access_token` | The JWT for your API. The library's default `userStore` is `window.sessionStorage`; the capstone lesson replaces it with an in-memory store (section 4). |
| `signoutRedirect()` | Uses `end_session_endpoint` from discovery, with `post_logout_redirect_uri`, and the `id_token_hint` of the stored user. |
| `React.StrictMode` | In development React runs effects twice; the provider is built to cope with that, but a duplicate sign-in redirect is the first thing to check if you see two logins. |

**Common mistakes**

1. **`onSigninCallback` missing:** after sign-in the URL keeps `?code=...&state=...`, and a refresh can break silent renewal (the README says so).
2. **A slash or the wrong realm in `authority`:** discovery answers 404, or the document's `issuer` differs from the ID token's `iss`. Copy the address from **Realm settings > OpenID Endpoint Configuration**.
3. **Reading roles from the ID token or `profile`:** `profile.realm_access` is `undefined` unless **Add to ID token** is on for the `realm roles` mapper; use the access token for the UI as above.
4. **CORS error** on the discovery or token request: the app's origin is missing from **Web origins** of the client (`oidc-client-ts` accepts a `metadata` object too, for servers that do not allow CORS on discovery). See [07](07-troubleshooting.md).
5. **Post logout redirect not registered:** Keycloak ends the session but shows its own "invalid redirect" page, or asks the user to confirm; register the address in **Valid post logout redirect URIs**.

## 3. keycloak-js (the Keycloak adapter, any framework)

Source: the Keycloak page *Keycloak JavaScript adapter* (install, `init`, `check-sso` and `login-required`, `silentCheckSsoRedirectUri`, `updateToken`, the bearer header) and the `keycloak.d.ts` types of version 26.2.5 (`pkceMethod` "will default to 'S256'", `KeycloakLogoutOptions.redirectUri`, `tokenParsed.realm_access`). The adapter needs a **public** client with **Client authentication** Off, and the docs say the redirect URIs and web origins must be "as specific as possible". Install: `npm install keycloak-js`.

**File: `src/keycloak.ts`**

```typescript
import Keycloak from 'keycloak-js';

export const keycloak = new Keycloak({
  url: 'https://sso.example.com',
  realm: 'myrealm',
  clientId: 'myapp-web',
});

let started: Promise<boolean> | undefined;

// Call once, before the router starts: the adapter changes the URL while it processes the redirect.
export function startAuth(): Promise<boolean> {
  started ??= keycloak.init({
    onLoad: 'check-sso',
    silentCheckSsoRedirectUri: `${location.origin}/silent-check-sso.html`,
    pkceMethod: 'S256',
    scope: 'openid profile email myapp:read',
  });
  return started;
}

export function login(): Promise<void> {
  return keycloak.login();
}

export function logout(): Promise<void> {
  return keycloak.logout({ redirectUri: `${location.origin}/` });
}

export function roles(): string[] {
  return keycloak.tokenParsed?.realm_access?.roles ?? [];
}

// Refreshes the access token when fewer than 30 seconds remain, then calls the API.
export async function apiFetch(url: string, init: RequestInit = {}): Promise<Response> {
  await keycloak.updateToken(30);
  const headers = new Headers(init.headers);
  headers.set('Authorization', `Bearer ${keycloak.token}`);
  return fetch(url, { ...init, headers });
}
```

**File: `public/silent-check-sso.html`** (copied from the Keycloak page; your app must serve it at the address you pass as `silentCheckSsoRedirectUri`, and that address must be a **Valid redirect URI** of the client)

```html
<!doctype html>
<html>
<body>
    <script>
        parent.postMessage(location.href, location.origin);
    </script>
</body>
</html>
```

Use it from your entry file before anything else starts, for example in `src/main.ts` of a Vite app:

```typescript
import { startAuth } from './keycloak';

await startAuth();
// then create the router and mount the app
```

| Piece | Why |
|---|---|
| `url`, `realm`, `clientId` | The adapter builds every endpoint from them: `url` is the server root **without** `/realms/...`. |
| `onLoad: 'check-sso'` | Signs the user in only if they already have a Keycloak session; otherwise the app stays anonymous and shows a **Log in** button. `'login-required'` redirects to the login page at once. |
| `silentCheckSsoRedirectUri` | Does the check in a hidden iframe so the app is not loaded twice. It depends on third-party cookies and is limited in browsers that block them (docs); the adapter falls back to a normal redirect check by default. |
| `pkceMethod: 'S256'` | The default, written out so nobody switches it off (`false` disables PKCE). |
| `updateToken(30)` | Refreshes only if the access token expires within 30 seconds; the promise rejects when refreshing fails (the session ended), so catch it and call `login()`. |
| `tokenParsed` | The parsed access token; the docs say access and refresh token are kept **in memory** and "should never be persisted". |
| Session status iframe | On by default (`checkLoginIframe`): detects a sign-out done elsewhere. Set `checkLoginIframe: false` if you do not want it. |

**Common mistakes**

1. **`url` with `/realms/myrealm` appended** (or with an old `/auth` prefix): the adapter adds the realm path itself; use the server root.
2. **Router started before `init()` finished:** the adapter rewrites the URL; the docs say to initialise it "always" before the router.
3. **`silentCheckSsoRedirectUri` not served by the app or not a valid redirect URI:** the check hangs or Keycloak shows the redirect error.
4. **Using the adapter for a confidential client or putting a secret in it:** it is for public clients only.

## 4. Where a SPA keeps its tokens, and the backend-for-frontend alternative

A page that runs JavaScript can leak what JavaScript can read: a cross-site scripting (XSS) bug, or a compromised npm package, gives the attacker the token.

| Where | Survives reload | Readable by scripts on the page | Note |
|---|---|---|---|
| In memory (a variable or a `Map`) | no; the app signs in again silently through the Keycloak SSO cookie (`check-sso`, or `prompt=none`) | yes, but only while the page is alive | **Default choice**; what `keycloak-js` does and what the capstone lessons do for the tokens (only the transient PKCE proof lives in `sessionStorage` across the redirect). |
| `sessionStorage` | per tab | yes | The default of `angular-oauth2-oidc` and `oidc-client-ts`. |
| `localStorage` | yes, in all tabs | yes | Avoid. |
| A **backend for frontend (BFF)**: a small server of yours that is the OIDC client and keeps the tokens | the session cookie does | **no**: the cookie is `HttpOnly`, `Secure`, `SameSite` | The browser calls `/api/...` on your BFF; it adds the access token and forwards to the API. |

A BFF is a **confidential** client: it holds a client secret, redirects the browser to Keycloak, exchanges the code with PKCE, and keeps tokens in its session store. See the Express example in [04b](04b-apis-and-server-apps.md). The OAuth Security BCP (RFC 9700) and the IETF work "OAuth 2.0 for Browser-Based Applications" discuss these patterns; read the current text before you decide, because it is still evolving. A BFF costs a server and CSRF protection for its cookie; it removes tokens from the browser. For apps that handle money, health or administrative rights it is the safer pattern; for a public tool with short tokens and a strict content security policy, memory storage is a reasonable trade.

Short access tokens and **Revoke Refresh Token** (rotation) limit the damage of a stolen token for either choice ([04 section 8](04-connect-your-project.md)).

## 5. Mobile: Flutter with flutter_appauth

Source: the `flutter_appauth` README (a plugin around AppAuth for Android and iOS; `authorizeAndExchangeCode`, `token`, `endSession`, `issuer`, `discoveryUrl`, `appAuthRedirectScheme`) and the repository's Flutter capstone lesson, which uses `issuer:` with Keycloak. Install: `flutter pub add flutter_appauth flutter_secure_storage` (13.2.0 and 11.2.0 on 2026-12-11). The client in Keycloak: **Client authentication** Off, **Standard flow** on, **PKCE Method** `S256`, **Valid redirect URIs** `com.example.myapp:/oauth2redirect`, **Valid post logout redirect URIs** `com.example.myapp:/signed-out`, no web origins.

**File: `android/app/build.gradle.kts`** (README, Kotlin DSL form; the capstone uses `manifestPlaceholders += mapOf(...)`)

```kotlin
android {
    defaultConfig {
        manifestPlaceholders.putAll(mapOf("appAuthRedirectScheme" to "com.example.myapp"))
    }
}
```

The placeholder is the **scheme** of the redirect URI (the part before the colon).

**File: `lib/auth_client.dart`**

```dart
import 'package:flutter_appauth/flutter_appauth.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

const _issuer = 'https://sso.example.com/realms/myrealm';
const _clientId = 'myapp-mobile';
const _redirectUrl = 'com.example.myapp:/oauth2redirect';
const _postLogoutUrl = 'com.example.myapp:/signed-out';
const _scopes = ['openid', 'profile', 'email', 'myapp:read'];

const _refreshKey = 'refresh_token';
const _idKey = 'id_token';

final class AuthClient {
  final FlutterAppAuth _appAuth = const FlutterAppAuth();
  final FlutterSecureStorage _storage = const FlutterSecureStorage(aOptions: AndroidOptions());

  String? _accessToken;
  DateTime? _expires;

  // Returns false when the user closed the browser without signing in.
  Future<bool> signIn() async {
    try {
      final result = await _appAuth.authorizeAndExchangeCode(
        AuthorizationTokenRequest(
          _clientId,
          _redirectUrl,
          issuer: _issuer,
          scopes: _scopes,
        ),
      );
      await _remember(result);
      return true;
    } on FlutterAppAuthUserCancelledException {
      return false;
    }
  }

  // The token to put in "Authorization: Bearer ...", renewed when fewer than 30 seconds remain.
  Future<String?> accessToken() async {
    final expires = _expires;
    final current = _accessToken;
    if (current != null &&
        expires != null &&
        expires.isAfter(DateTime.now().add(const Duration(seconds: 30)))) {
      return current;
    }
    final refreshToken = await _storage.read(key: _refreshKey);
    if (refreshToken == null) return null;
    try {
      final result = await _appAuth.token(
        TokenRequest(
          _clientId,
          _redirectUrl,
          issuer: _issuer,
          refreshToken: refreshToken,
          scopes: _scopes,
        ),
      );
      await _remember(result);
      return _accessToken;
    } on FlutterAppAuthPlatformException {
      await _forget();
      return null;
    }
  }

  Future<void> signOut() async {
    final idToken = await _storage.read(key: _idKey);
    await _forget();
    await _appAuth.endSession(
      EndSessionRequest(
        idTokenHint: idToken,
        postLogoutRedirectUrl: _postLogoutUrl,
        issuer: _issuer,
      ),
    );
  }

  Future<void> _remember(TokenResponse result) async {
    _accessToken = result.accessToken;
    _expires = result.accessTokenExpirationDateTime;
    final refreshToken = result.refreshToken;
    final idToken = result.idToken;
    if (refreshToken != null) {
      await _storage.write(key: _refreshKey, value: refreshToken);
    }
    if (idToken != null) {
      await _storage.write(key: _idKey, value: idToken);
    }
  }

  Future<void> _forget() async {
    _accessToken = null;
    _expires = null;
    await _storage.delete(key: _refreshKey);
    await _storage.delete(key: _idKey);
  }
}
```

| Piece | Why |
|---|---|
| `issuer:` | The plugin downloads `<issuer>/.well-known/openid-configuration`; Keycloak's issuer has no trailing slash. The README also accepts `discoveryUrl:` (the full address) or a `serviceConfiguration` with the three endpoints, which avoids the download. |
| The access token in memory, the refresh and ID token in `flutter_secure_storage` | The platform's keychain or encrypted preferences protect the long-lived secret; the short-lived token needs no storage. |
| `_remember` after every refresh | With **Revoke Refresh Token** on, Keycloak returns a **new** refresh token each time and the old one stops working: store the new one, or the next refresh fails with `invalid_grant`. |
| `FlutterAppAuthUserCancelledException` | The user closed the browser tab: not an error to show. |
| `FlutterAppAuthPlatformException` | The refresh was refused (typical: the session ended, the refresh token was used twice): forget the tokens and sign in again. The repository's lesson inspects `error.platformErrorDetails.error` to tell this apart from a network failure; do that too, or a flight-mode tap will log the user out. |
| `endSession` | RP-initiated logout in the system browser, with `id_token_hint` and a registered post logout redirect. |
| No `offline_access` in `_scopes` | A normal refresh token already works for as long as the SSO session lives (**SSO Session Idle** and **Max**, [04 section 8](04-connect-your-project.md)). Add `offline_access` (and read the **Offline Session Idle** setting) only when the app must stay signed in for weeks without the user opening it; an offline token is a long-lived secret on the phone. |

**Redirect handling on each platform.**

- **Private-use scheme** (`com.example.myapp:/oauth2redirect`): easy, but any other app on the phone can register the same scheme and receive the code. PKCE makes the stolen code useless, which is why PKCE is mandatory here (RFC 8252 section 7.1 and 8.1).
- **Claimed HTTPS redirect** (`https://app.example.com/oauth2redirect`): an Android App Link (a verified `assetlinks.json` on your domain) or an iOS Universal Link (an Associated Domains entry and an `apple-app-site-association` file). Only the owner of the domain can claim it, so RFC 8252 section 7.2 prefers it where the platform supports it. In Keycloak it is a normal exact **Valid redirect URI**. The README of the plugin describes the Android intent filter and the iOS setup; read it for your version, because I did not verify the iOS steps.
- **Always the system browser** (Custom Tabs, `ASWebAuthenticationSession`), never an embedded web view (RFC 8252 section 8.12).

**Common mistakes**

1. **`appAuthRedirectScheme` missing in Gradle** (or the scheme not matching the redirect URI): the browser returns to nowhere.
2. **Not storing the rotated refresh token:** the first refresh works, the second fails with `invalid_grant`.
3. **The Android emulator and `localhost`:** inside the emulator `localhost` is the emulator itself. The capstone uses `adb reverse tcp:8180 tcp:8180` so the issuer stays `http://localhost:8180/realms/...`; do not use `10.0.2.2` unless Keycloak's hostname setting is the same, or the issuer in the token will not match.
4. **Cleartext (`http`) in a release build:** Android blocks it by default; use HTTPS, or allow the exact debug host only (the capstone shows the network security configuration).

## 6. Desktop: loopback redirect and PKCE (RFC 8252)

For C, C++, Python, .NET or Electron desktop apps there is no single library; the standard pattern is RFC 8252 section 7.3: the app starts a tiny HTTP server on the loopback interface (`127.0.0.1`) on a port the operating system picks, opens the **system browser** at the authorization endpoint with `redirect_uri=http://127.0.0.1:<port>/callback`, receives the `code` on that server, then exchanges it with the PKCE verifier. In Keycloak the client has **Client authentication** Off, **Standard flow** on, **PKCE Method** `S256`, and the **Valid redirect URI** `http://127.0.0.1/callback`, **without a port**. The capstone chapters (`desktop-c`, `desktop-cpp`) register exactly that and state that "Keycloak ignores the port when it compares a loopback redirect" as RFC 8252 section 7.3 asks. That sentence is not in the Server Administration Guide text I read, so check it once with your Keycloak version: if the port is not ignored, register `http://127.0.0.1:<fixed port>/callback` and bind that port. RFC 8252 advises the IP literal `127.0.0.1` over `localhost`, a random `state`, and the system browser.

This script uses only the Python standard library and shows every step; it follows RFC 6749, RFC 7636 and RFC 8252, not a vendor SDK.

**File: `desktop_login.py`**

```python
import base64
import hashlib
import http.server
import json
import secrets
import urllib.parse
import urllib.request
import webbrowser

ISSUER = "https://sso.example.com/realms/myrealm"
CLIENT_ID = "myapp-desktop"
SCOPE = "openid profile email myapp:read"


def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def request_json(url: str, form: dict | None = None) -> dict:
    body = urllib.parse.urlencode(form).encode("ascii") if form else None
    with urllib.request.urlopen(urllib.request.Request(url, data=body), timeout=15) as response:
        return json.load(response)


metadata = request_json(ISSUER + "/.well-known/openid-configuration")
if metadata["issuer"] != ISSUER:
    raise SystemExit(f"issuer mismatch: {metadata['issuer']!r}")

code_verifier = b64url(secrets.token_bytes(32))
code_challenge = b64url(hashlib.sha256(code_verifier.encode("ascii")).digest())
state = b64url(secrets.token_bytes(16))
received: dict[str, str] = {}


class CallbackHandler(http.server.BaseHTTPRequestHandler):
    def do_GET(self) -> None:
        url = urllib.parse.urlparse(self.path)
        if url.path != "/callback":
            self.send_error(404)
            return
        received.update({k: v[0] for k, v in urllib.parse.parse_qs(url.query).items()})
        self.send_response(200)
        self.send_header("Content-Type", "text/plain; charset=utf-8")
        self.end_headers()
        self.wfile.write(b"Signed in. You can close this window.")

    def log_message(self, *args) -> None:
        pass


with http.server.HTTPServer(("127.0.0.1", 0), CallbackHandler) as server:
    redirect_uri = f"http://127.0.0.1:{server.server_address[1]}/callback"
    query = urllib.parse.urlencode({
        "client_id": CLIENT_ID,
        "response_type": "code",
        "redirect_uri": redirect_uri,
        "scope": SCOPE,
        "state": state,
        "code_challenge": code_challenge,
        "code_challenge_method": "S256",
    })
    webbrowser.open(metadata["authorization_endpoint"] + "?" + query)
    server.handle_request()

if not secrets.compare_digest(received.get("state", ""), state) or "code" not in received:
    raise SystemExit(f"sign-in failed: {received}")

tokens = request_json(metadata["token_endpoint"], {
    "grant_type": "authorization_code",
    "client_id": CLIENT_ID,
    "code": received["code"],
    "redirect_uri": redirect_uri,
    "code_verifier": code_verifier,
})
print("received:", ", ".join(sorted(tokens)))  # never print the tokens themselves
```

Line by line, briefly: `b64url` is the unpadded URL-safe base64 of RFC 7636; the metadata is read from `ISSUER + "/.well-known/openid-configuration"` (Keycloak's issuer has no trailing slash, so one `/` is added) and its `issuer` must equal the one you configured; `code_challenge` is the SHA-256 of the verifier (`S256`); `HTTPServer(("127.0.0.1", 0), ...)` binds the loopback address and lets the OS choose the port; the handler stores the query parameters of `/callback` (they include `code` and `state`, and may include other values such as `session_state` or `iss`; they are ignored); `server.handle_request()` serves exactly one request, so the script stops waiting after the first callback (including an `error=access_denied` one, which the `"code" not in received` check turns into a message); the `state` must come back unchanged; the token request repeats the `redirect_uri` of the first request and sends the verifier and **no secret**. A failed exchange raises `urllib.error.HTTPError` (HTTP 400 with a JSON `error` such as `invalid_grant`). Expected output (typical, not run): `received: access_token, expires_in, id_token, not-before-policy, refresh_expires_in, refresh_token, scope, session_state, token_type`. The exact set depends on the server version and settings.

Refreshing and ending the session without a browser (add to the same file, and call them from your own code). A refresh token is single use when **Revoke Refresh Token** is on, so keep the new one from each answer:

```python
def refresh(refresh_token: str) -> dict:
    return request_json(metadata["token_endpoint"], {
        "grant_type": "refresh_token",
        "client_id": CLIENT_ID,
        "refresh_token": refresh_token,
    })


def revoke(refresh_token: str) -> None:
    body = urllib.parse.urlencode({
        "client_id": CLIENT_ID,
        "token": refresh_token,
        "token_type_hint": "refresh_token",
    }).encode("ascii")
    urllib.request.urlopen(
        urllib.request.Request(metadata["revocation_endpoint"], data=body), timeout=15
    ).close()
```

`revoke` posts to the `revocation_endpoint` of the discovery document (RFC 7009); the Keycloak docs say that revoking a refresh token also revokes the consent of that client. It does not end the SSO session in the browser. A native app that wants to end that too opens the `end_session_endpoint` in the system browser with `id_token_hint` and a registered `post_logout_redirect_uri` (see [04 section 8](04-connect-your-project.md)), or simply skips the redirect, as the capstone desktop apps do.

**Common mistakes**

1. **Registering a fixed port or `localhost`** while the app picks a random port on `127.0.0.1`: register `http://127.0.0.1/callback` and test that Keycloak ignores the port.
2. **A redirect path that differs:** the path (`/callback`) is compared exactly; the app and the client entry must use the same path.
3. **Using an embedded web view** to show the sign-in page: RFC 8252 forbids it for good reason (the app could read the password) and password managers and passkeys do not work there.
4. **Binding to `0.0.0.0`** instead of the loopback interface: other machines on the network could deliver a forged callback.
5. **Forgetting `state` or the verifier check:** a forged callback would then be accepted; the script compares `state` in constant time and fails without a `code`.

Next: [04b APIs and server apps](04b-apis-and-server-apps.md).
