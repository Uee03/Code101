---
title: "Guide 04a: Clients for Authentik: Angular, React, mobile and desktop"
verified: not yet run
updated: 2026-12-01
---

# Guide 04a: Clients (Angular, React, mobile, desktop)

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Read [04 Connect your project](04-connect-your-project.md) first: it explains issuer, client types, redirect URIs, scopes and the PKCE exchange. Every snippet below is adapted from the library's own documentation or source (named in each section), uses the values of the blueprint in [03](03-blueprints.md) (slug `myapp`, public client `myapp-web`, scopes `openid profile email offline_access roles`) and was **not run**. Pin library versions from the package page when you start; the versions are not fixed here.

All of these are **public clients**: no client secret, PKCE with S256, tokens kept in memory or in the platform's secure storage. For local development replace `https://sso.example.com` by `http://localhost:9000`.

## Angular with angular-oauth2-oidc

Source: the library README (code flow with PKCE, `provideOAuthClient`, `logOut`) and `auth.config.ts` of the repository. The README states that code flow plus PKCE needs `responseType: 'code'` and that you should request `offline_access` to get a refresh token. Install: `npm install angular-oauth2-oidc`. Check the README's table for the version that matches your Angular major version.

| What to set | Value |
|---|---|
| `issuer` | `https://sso.example.com/application/o/myapp/` (with the trailing slash; the library adds `.well-known/openid-configuration`, adding a slash only if it is missing: `oauth-service.ts`) |
| `clientId` | `myapp-web` |
| `redirectUri` | exactly one of the provider's strict redirect URIs, here `<origin>/auth/callback` (the route must exist in your router) |
| `scope` | `openid profile email offline_access roles` |
| `responseType` | `code` |
| `strictDiscoveryDocumentValidation` | `false` for authentik (see mistake 1) |
| Role claim | `roles` (array) |

**File: `src/app/auth.config.ts`**

```typescript
import { AuthConfig } from 'angular-oauth2-oidc';

export const authConfig: AuthConfig = {
  issuer: 'https://sso.example.com/application/o/myapp/',
  clientId: 'myapp-web',
  redirectUri: window.location.origin + '/auth/callback',
  postLogoutRedirectUri: window.location.origin + '/',
  responseType: 'code',
  scope: 'openid profile email offline_access roles',
  strictDiscoveryDocumentValidation: false,
  showDebugInformation: false,
};
```

**File: `src/app/auth.service.ts`**

```typescript
import { Injectable, inject } from '@angular/core';
import { OAuthService } from 'angular-oauth2-oidc';
import { authConfig } from './auth.config';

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

  // For hiding menu items only. The API decides; it reads the access token.
  get roles(): string[] {
    const claims = this.oauth.getIdentityClaims() as { roles?: string[] } | null;
    return claims?.roles ?? [];
  }
}
```

**File: `src/main.ts`**

```typescript
import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { provideAppInitializer, inject } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideOAuthClient } from 'angular-oauth2-oidc';
import { AppComponent } from './app/app.component';
import { AuthService } from './app/auth.service';
import { routes } from './app/app.routes';

bootstrapApplication(AppComponent, {
  providers: [
    provideRouter(routes),
    provideHttpClient(withInterceptorsFromDi()),
    provideOAuthClient({
      resourceServer: {
        allowedUrls: ['https://api.example.com'],
        sendAccessToken: true,
      },
    }),
    provideAppInitializer(() => inject(AuthService).init()),
  ],
});
```

| Piece | Why |
|---|---|
| `loadDiscoveryDocumentAndTryLogin()` | Downloads the discovery document, then, if the URL carries `code` and `state`, exchanges the code (README: "you have to execute the following code when bootstrapping"). |
| `initCodeFlow()` | Starts the redirect to authentik (with `code_challenge`). |
| `logOut()` | Clears the token store (`sessionStorage` by default) and goes to the end-session endpoint from discovery. `revokeTokenAndLogout()` revokes tokens first. |
| `setupAutomaticSilentRefresh()` | Renews before expiry. With the code flow and `offline_access` it can use the refresh token; the README links its page *Refreshing a token*. |
| `resourceServer.allowedUrls` + `sendAccessToken` | The README: the library adds the bearer header for URLs that start with these prefixes (lower case). Needs the DI-based interceptor, hence `withInterceptorsFromDi()`. |
| `provideAppInitializer` | Angular 19 and later. For older Angular call `init()` from `APP_INITIALIZER` or from your root component. |

**Three common mistakes**

1. **Strict discovery validation.** The library option `strictDiscoveryDocumentValidation` (default `true`) means "every url provided by the discovery document has to start with the issuer's url" (source comment). In `validateDiscoveryDocument` the authorization, end-session, user info and JWKS addresses must pass that rule (token and revocation addresses are only logged). Authentik's issuer is `.../application/o/myapp/`, but its authorization and user info endpoints are `/application/o/authorize/` and `/application/o/userinfo/` (read in `views/provider.py` at the tag 2026.8.7), which do not start with it. The trailing slash of the issuer is **not** the problem (the library adds none when it is there, and the document's `issuer` must equal your `issuer` exactly: keep the slash, `skipIssuerCheck` stays `false`). With the default `issuer_mode: per_provider` the minimal correct setting is `strictDiscoveryDocumentValidation: false`; strict validation could stay on only with `issuer_mode: global` (issuer `https://sso.example.com/`) and an explicit address passed to `loadDiscoveryDocument(...)`, because with that mode the document is not under the issuer ([04](04-connect-your-project.md) section 7). Typical symptom of the failure: a rejected discovery document in the console, with no redirect. Not run.
2. **No refresh token:** `offline_access` missing from `scope`, or the `offline_access` scope mapping missing from the provider: the user is asked to sign in again when the access token expires.
3. **Redirect URI mismatch:** a different port, `127.0.0.1` against `localhost`, or a missing `/auth/callback` route. Authentik shows its redirect-URI error page.

Other notes: `dummyClientSecret` exists for servers that demand a secret; the library says that is a sign the server is not configured with SPAs in mind. Do not use it with authentik.

## React with oidc-client-ts and react-oidc-context

Source: the README of `react-oidc-context` (which wraps `oidc-client-ts`) and the `oidc-client-ts` settings source. `oidc-client-ts` implements the authorization code grant with PKCE and does not support the implicit grant. It builds the discovery address from `authority` by adding `/` (if missing) and `.well-known/openid-configuration`. `automaticSilentRenew` is on by default and starts one minute before the access token expires. Install: `npm install oidc-client-ts react-oidc-context`.

| What to set | Value |
|---|---|
| `authority` | `https://sso.example.com/application/o/myapp/` |
| `client_id` | `myapp-web` |
| `redirect_uri` | strict URI of the provider, here `<origin>/auth/callback` |
| `post_logout_redirect_uri` | a **Logout** URI of the provider, here `<origin>/` |
| `scope` | `openid profile email offline_access roles` |
| Role claim | `auth.user?.profile.roles` (ID token) and `roles` in the access token for the API |

**File: `src/main.tsx`**

```tsx
import React from "react";
import ReactDOM from "react-dom/client";
import { AuthProvider, type AuthProviderProps } from "react-oidc-context";
import App from "./App";

const oidcConfig: AuthProviderProps = {
  authority: "https://sso.example.com/application/o/myapp/",
  client_id: "myapp-web",
  redirect_uri: window.location.origin + "/auth/callback",
  post_logout_redirect_uri: window.location.origin + "/",
  scope: "openid profile email offline_access roles",
  // The README: you MUST remove the code and state from the URL after sign-in,
  // otherwise silent renewal breaks after a page refresh.
  onSigninCallback: () => {
    window.history.replaceState({}, document.title, "/");
  },
};

ReactDOM.createRoot(document.getElementById("root")!).render(
  <AuthProvider {...oidcConfig}>
    <App />
  </AuthProvider>
);
```

**File: `src/App.tsx`**

```tsx
import { useAuth } from "react-oidc-context";

export default function App() {
  const auth = useAuth();

  if (auth.isLoading) return <p>Loading...</p>;
  if (auth.error) return <p>Sign-in error: {auth.error.message}</p>;

  if (!auth.isAuthenticated) {
    return <button onClick={() => void auth.signinRedirect()}>Log in</button>;
  }

  const roles = (auth.user?.profile as { roles?: string[] }).roles ?? [];
  const call = async () => {
    const response = await fetch("https://api.example.com/me", {
      headers: { Authorization: `Bearer ${auth.user?.access_token}` },
    });
    console.log(response.status);
  };

  return (
    <div>
      <p>Hello {auth.user?.profile.preferred_username as string} ({roles.join(", ")})</p>
      <button onClick={call}>Call the API</button>
      <button onClick={() => void auth.signoutRedirect()}>Log out</button>
    </div>
  );
}
```

| Piece | Why |
|---|---|
| `AuthProvider` | Holds the `UserManager` and `User` in a React context and handles the callback by reading `code` and `state` from the URL; you do not need a route for the callback. |
| `useAuth()` | `isLoading`, `isAuthenticated`, `user`, `signinRedirect`, `signoutRedirect`, `removeUser`. |
| `user.access_token` | The JWT for your API. The library's default store is `window.sessionStorage` (its `userStore` setting), which any script on the page can read: keep your dependencies and CSP tight, or put tokens on a server (backend for frontend). |
| `signoutRedirect()` | Uses `end_session_endpoint` from discovery and `post_logout_redirect_uri`. |

**Three common mistakes**

1. **`onSigninCallback` missing:** after sign-in the URL keeps `?code=...&state=...`, and a refresh breaks silent renewal (the README says so).
2. **Trailing slash or slug wrong in `authority`:** discovery returns 404 or an issuer that differs from the ID token's `iss`; copy the address from the provider page in the Admin interface.
3. **Reading roles from the wrong place:** `roles` is only in the ID token and access token if the client requested the `roles` scope and "Include claims in id_token" is on; otherwise `profile.roles` is `undefined`.

If the browser console reports a **CORS** error on the discovery or token request, see [07](07-troubleshooting.md). How authentik answers (source at the tag 2026.8.7): the discovery, token and userinfo views send CORS headers only for requests whose `Origin` (scheme, host name, port) equals the origin of one of the provider's redirect URIs; the JWKS address answers `*`. So the SPA's own origin must be among the registered redirect URIs, and a token request with an unknown client ID shows up as a CORS error. `oidc-client-ts` lets you pass `metadata` yourself ("when the authority server does not allow CORS on the metadata endpoint").

## Mobile: Android with AppAuth

Source: the AppAuth-Android README. AppAuth follows RFC 8252 (system browser through Custom Tabs; `WebView` is not supported) and supports PKCE (the README: for public clients using custom URI scheme redirects). The README recommends discovery over hard-coded endpoints and shows `fetchFromUrl` for non-standard locations; authentik's discovery lives under the slug, so use the full address.

| What to set | Value |
|---|---|
| Discovery URL | `https://sso.example.com/application/o/myapp/.well-known/openid-configuration` |
| Client ID | `myapp-web` (or a dedicated `myapp-mobile` provider) |
| Redirect URI | `com.example.myapp:/oauth2redirect`, a strict entry on the provider |
| Manifest placeholder | `appAuthRedirectScheme = com.example.myapp` |
| Scopes | `openid profile email offline_access roles` |

**File: `app/build.gradle.kts`** (the README shows the Groovy form `android.defaultConfig.manifestPlaceholders = ['appAuthRedirectScheme': 'com.example.app']`)

```kotlin
android {
    defaultConfig {
        manifestPlaceholders["appAuthRedirectScheme"] = "com.example.myapp"
    }
}
dependencies {
    implementation("net.openid:appauth:<version from the README or Maven Central>")
}
```

**File: `LoginActivity.kt`** (a Kotlin adaptation of the README's Java code; the README uses `startActivityForResult`, this uses the Activity Result API around the same `getAuthorizationRequestIntent` call)

```kotlin
class LoginActivity : AppCompatActivity() {
    private lateinit var authService: AuthorizationService

    private val authLauncher =
        registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { result ->
            val data = result.data ?: return@registerForActivityResult
            val response = AuthorizationResponse.fromIntent(data)
            val error = AuthorizationException.fromIntent(data)
            if (response == null) {
                // error holds the reason (user cancelled, redirect URI problem, ...)
                return@registerForActivityResult
            }
            authService.performTokenRequest(response.createTokenExchangeRequest()) { tokens, ex ->
                if (tokens == null) {
                    // ex holds the reason (invalid_grant, invalid_client, ...)
                    return@performTokenRequest
                }
                // Keep tokens in an AuthState and persist it encrypted;
                // use authState.performActionWithFreshTokens(...) for API calls.
            }
        }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        authService = AuthorizationService(this)
    }

    fun signIn() {
        val discovery = Uri.parse(
            "https://sso.example.com/application/o/myapp/.well-known/openid-configuration"
        )
        AuthorizationServiceConfiguration.fetchFromUrl(discovery) { config, ex ->
            if (config == null) return@fetchFromUrl // ex: discovery failed
            val request = AuthorizationRequest.Builder(
                config,
                "myapp-web",
                ResponseTypeValues.CODE,
                Uri.parse("com.example.myapp:/oauth2redirect")
            ).setScope("openid profile email offline_access roles").build()
            authLauncher.launch(authService.getAuthorizationRequestIntent(request))
        }
    }

    override fun onDestroy() {
        authService.dispose()
        super.onDestroy()
    }
}
```

| Piece | Why |
|---|---|
| `fetchFromUrl(discovery)` | Reads authorization, token and end-session endpoints from authentik's document. |
| `AuthorizationRequest.Builder(..., ResponseTypeValues.CODE, redirect)` | The authorization-code request; mandatory parameters go into the builder (README). |
| `createTokenExchangeRequest()` | The token request for the returned code; AppAuth sends the code verifier it created. |
| `AuthState` | The README's object for tokens and the configuration; use `performActionWithFreshTokens` so refresh is automatic; persist it encrypted. |

**Three common mistakes**

1. **Scheme mismatch:** the manifest placeholder, the redirect URI in code and the entry on the provider must all be the same (`com.example.myapp` and `/oauth2redirect`).
2. **Emulator cannot reach `localhost`:** the emulator's `localhost` is the emulator itself. Use `adb reverse tcp:9000 tcp:9000` (the repository's cheat sheet shows this trick for Keycloak) so `localhost:9000` reaches authentik on your computer, and keep the issuer spelled exactly as the token says it.
3. **Logging or storing tokens in plain text:** treat the `AuthState` JSON as a credential.

## Mobile: Flutter with flutter_appauth

Source: the `flutter_appauth` README (a plugin around AppAuth for Android and iOS; `authorizeAndExchangeCode`, `discoveryUrl`, `appAuthRedirectScheme`, `endSession`). Install: `flutter pub add flutter_appauth`.

**File: `android/app/build.gradle.kts`** (README, Kotlin DSL form)

```kotlin
android {
    defaultConfig {
        manifestPlaceholders.putAll(mapOf("appAuthRedirectScheme" to "com.example.myapp"))
    }
}
```

**File: `lib/auth.dart`**

```dart
import 'package:flutter_appauth/flutter_appauth.dart';

const _discoveryUrl =
    'https://sso.example.com/application/o/myapp/.well-known/openid-configuration';
const _clientId = 'myapp-web';
const _redirectUrl = 'com.example.myapp:/oauth2redirect';
const _scopes = ['openid', 'profile', 'email', 'offline_access', 'roles'];

final FlutterAppAuth _appAuth = FlutterAppAuth();

Future<AuthorizationTokenResponse> signIn() async {
  final result = await _appAuth.authorizeAndExchangeCode(
    AuthorizationTokenRequest(
      _clientId,
      _redirectUrl,
      discoveryUrl: _discoveryUrl,
      scopes: _scopes,
    ),
  );
  return result; // accessToken, refreshToken, idToken: keep them in secure storage
}

Future<void> signOut(String idToken) async {
  await _appAuth.endSession(
    EndSessionRequest(
      idTokenHint: idToken,
      postLogoutRedirectUrl: 'com.example.myapp:/signed-out',
      discoveryUrl: _discoveryUrl,
    ),
  );
}
```

| What to set | Value |
|---|---|
| `discoveryUrl` | the full discovery address (the README: you can instead pass the `issuer` and skip downloading the document; the full address is safer with authentik's slug) |
| `clientId`, `redirectUrl` | `myapp-web`, `com.example.myapp:/oauth2redirect` |
| `postLogoutRedirectUrl` | a **Logout** redirect URI on the provider (here `com.example.myapp:/signed-out`: add it) |
| Role claim | decode `idToken`/`accessToken` payload for UI only; the API enforces |

**Three common mistakes**

1. **Redirect scheme not set** in Gradle (`appAuthRedirectScheme`) or in the iOS URL types: the browser returns to nowhere.
2. **Using `issuer:` instead of `discoveryUrl:`.** The README allows an issuer, but I did not verify how the plugins build the discovery address from authentik's trailing-slash issuer; the full `discoveryUrl` avoids the question.
3. **Forgetting `offline_access`:** no refresh token, so a session lasts only as long as the access token.

## Desktop: loopback redirect and PKCE (RFC 8252)

For C, C++, Python, .NET or Electron desktop apps there is no single library; the standard pattern is RFC 8252 section 7.3: the app starts a tiny HTTP server on the loopback interface (`127.0.0.1`) on a port the operating system picks, opens the **system browser** at the authorization endpoint with `redirect_uri=http://127.0.0.1:<port>/callback`, receives the `code` on that server, then exchanges it with the PKCE verifier. On the provider, register the redirect as a **regex** (`http://127\.0\.0\.1:\d+/callback`, as in [03](03-blueprints.md)) because the port changes at every start. RFC 8252 advises the IP literal `127.0.0.1` over `localhost`, a random state, and the system browser (not an embedded web view).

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

ISSUER = "https://sso.example.com/application/o/myapp/"
CLIENT_ID = "myapp-web"
SCOPE = "openid profile email offline_access roles"


def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def request_json(url: str, form: dict | None = None) -> dict:
    body = urllib.parse.urlencode(form).encode("ascii") if form else None
    with urllib.request.urlopen(urllib.request.Request(url, data=body), timeout=15) as response:
        return json.load(response)


metadata = request_json(ISSUER + ".well-known/openid-configuration")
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

Line by line, briefly: `b64url` is the unpadded URL-safe base64 of RFC 7636; `code_challenge` is the SHA-256 of the verifier (`S256`); `HTTPServer(("127.0.0.1", 0), ...)` binds the loopback address and lets the OS choose the port; the handler stores the query parameters of `/callback`; the `state` must come back unchanged; the token request repeats the `redirect_uri` of the first request and sends the verifier and **no secret**. Expected output (typical): `received: access_token, expires_in, id_token, refresh_token, scope, token_type` (the exact set depends on the scopes granted).

**Three common mistakes**

1. **Registering one fixed port** (or `localhost`) while the app picks a random port on `127.0.0.1`: use the regex entry from [03](03-blueprints.md).
2. **Using an embedded web view** to show the sign-in page: RFC 8252 forbids it for good reason (the app could read the password) and password managers and passkeys do not work there.
3. **Binding to `0.0.0.0`** instead of the loopback interface: other machines on the network could deliver a forged callback.

Next: [04b APIs and server apps](04b-apis-and-server-apps.md).
