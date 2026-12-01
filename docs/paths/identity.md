# Learning path: Identity (sign-in with OAuth 2, OIDC, Keycloak and Authentik)

Goal: understand how sign-in works on the web, run an identity provider, and sign a user in from a web client. You start with the concepts (OAuth 2, OpenID Connect, tokens, PKCE), run Keycloak in the platform capstone, meet a second provider, Authentik, and then add sign-in and protected routes to an Angular or React app. **Choose Angular or React** for the client step; the other lessons are the same for everyone. Tick each box as you finish.

Time (first-timer estimate, summed from the front-matter times of the lessons): about 8 h 30 min with Angular or about 8 h 10 min with React (primers 2 h 55 min, platform chapters 01 to 03 3 h 45 min, then the client lesson). The Authentik lesson is not counted: its time is in its own front matter. Docker 101 and the earlier Angular or React lessons are also not counted.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). Set up your machine with [SETUP](../SETUP.md): this path needs Docker and Node.js. Keycloak runs on port 8180.

## Step 1: Primers (the concepts)

Start with the Git primer only if you have not used Git.

- [ ] [01 Git and GitHub](../../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md)
- [ ] [02 HTTP and REST](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md)
- [ ] [03 Reading an OpenAPI file](../../capstones/platform/tutorials/phase-0-primers/03-reading-an-openapi-file.md)
- [ ] [04 OAuth 2, OpenID Connect and Keycloak](../../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md)

## Step 2: Docker 101 (to run Keycloak and Postgres)

Skip it if Docker already works for you. The platform identity chapter lists Docker 101 as a prerequisite. The two lessons below install Docker and teach Compose, which is the minimum for running the stack; the whole track is in the [data and DevOps path](data-and-devops.md).

- [ ] [01 What is a container + install Docker](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)
- [ ] [06 Networks and Compose basics](../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md)

## Step 3: Platform capstone, up to Keycloak

Chapter 03 lists chapter 02 as a prerequisite. Chapter 01 gives you the contract that the tokens protect.

- [ ] [01 The OpenAPI contract](../../capstones/platform/tutorials/phase-1-contract/01-openapi-contract.md)
- [ ] [02 The database and stored procedures](../../capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md)
- [ ] [03 Identity with Keycloak](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)

## Step 4: A second provider, Authentik

Read the [Authentik guide](../../tutorials/authentik/GUIDE.md) for installing and connecting it to your own project, then do the guided lesson and, when you have a backend and a client, the capstone.

- [ ] [Authentik guide (reference)](../../tutorials/authentik/GUIDE.md)
- [ ] [Authentik zero to hero](../../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md). See also the [Authentik track README](../../tutorials/authentik/README.md).

### Authentik capstone (practice)

Switch a finished backend and client from Keycloak to Authentik. [Overview](../../capstones/platform-authentik/README.md) and [TDD](../../capstones/platform-authentik/TDD.md).

- [ ] [01 The Authentik stack](../../capstones/platform-authentik/tutorials/phase-1-stack/01-authentik-stack.md)
- [ ] [02 Blueprint as code](../../capstones/platform-authentik/tutorials/phase-2-blueprint/02-blueprint-as-code.md)
- [ ] [03 Backend switch and conformance](../../capstones/platform-authentik/tutorials/phase-3-backend-switch/03-backend-switch.md)
- [ ] [04 Web clients switch (Angular, React)](../../capstones/platform-authentik/tutorials/phase-4-web-switch/04-web-clients-switch.md)
- [ ] [05 Mobile and desktop switch](../../capstones/platform-authentik/tutorials/phase-5-mobile-desktop/05-mobile-desktop-switch.md)
- [ ] [06 Hardening and migration](../../capstones/platform-authentik/tutorials/phase-6-production/06-hardening-and-migration.md)
## Step 5: Sign in from a web client (pick Angular or React)

Both lessons use the Keycloak realm from Step 3. Each lists its earlier lessons as prerequisites; if you have not done them, start at lesson 01 of its 101 track (see the [web path](web.md)).

- [ ] Angular: [06 OIDC login with PKCE and route guards (angular-oauth2-oidc, Keycloak realm tasksteams)](../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md)
- [ ] React: [06 OIDC login with PKCE and protected routes](../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md)

## Step 6 (optional): The same flow in other places

Sign-in looks almost the same everywhere: send the user to the provider, get a code back, trade it for tokens, and send the access token to the API. These lessons repeat it in other stacks.

**In the capstone web clients**

- [ ] [Angular capstone, 02 Sign in with Keycloak](../../capstones/web-angular/tutorials/phase-2-auth/02-sign-in-keycloak.md)
- [ ] [React capstone, 02 Sign in with Keycloak](../../capstones/web-react/tutorials/phase-2-auth/02-sign-in.md)

**In mobile and desktop clients**

- [ ] [Flutter 201 lesson 06: OIDC PKCE login with flutter_appauth and secure storage](../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md)
- [ ] [Kotlin 201 lesson 06: OIDC PKCE login with AppAuth and secure token storage](../../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-appauth.md)
- [ ] [Desktop in C, 03 Auth: authorization code with PKCE in the system browser](../../capstones/desktop-c/tutorials/phase-3-auth/03-auth-pkce.md)
- [ ] [Desktop in C++, 03 Auth with PKCE](../../capstones/desktop-cpp/tutorials/phase-3-auth/03-auth-pkce.md)

**On the server side (checking the token)**

- [ ] [Python capstone, 03 Identity: validating Keycloak tokens, scopes and roles](../../capstones/backend-python/tutorials/phase-3-identity/03-identity.md)
- [ ] [ASP.NET capstone, 03 Keycloak tokens, scopes and roles](../../capstones/backend-dotnet/tutorials/phase-3-identity/03-identity.md)
- [ ] [Go capstone, 05 Identity: validating Keycloak tokens, roles and scopes](../../capstones/backend-go/tutorials/phase-3-identity/05-jwt-and-roles.md)
- [ ] [Rust capstone, 03 Keycloak token validation](../../capstones/backend-rust/tutorials/phase-3-identity/03-keycloak-token-validation.md)

**On the design side**

- [ ] [System Architecture 201 lesson 07: Authentication and authorisation architecture](../../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/07-authn-authz-architecture.md)
- [ ] [System Architecture 301 lesson 06: Security architecture: zero trust, STRIDE, secrets and tenant isolation](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/06-security-architecture.md)

## Where to go next

- [Web path](web.md), [mobile path](mobile.md), [desktop path](desktop.md) or [backend path](backend.md): build a whole client or API around the sign-in you now understand.
- Check a finished capstone against the [rubric](../../capstones/RUBRIC.md).
