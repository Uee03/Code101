# Practice capstone: Multi-tenant SaaS with subscriptions and metered billing

| Field | Value |
|-------|-------|
| Id | P05-multi-tenant-saas-billing |
| Level | 301 |
| Sprint length | 8 weeks, 88 hours in total (the weekly hours in section 11 add up to 88) |
| Prerequisites | Databases 101 lessons [06](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [10](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [11](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md); Databases 201 lesson [11 roles, RLS, backup and pooling](../../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md); Docker 101 lessons [06](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md) and [08](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md); the 201 backend track of the stack you pick (section 5.2); Web 101 lesson [12](../../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/12-personal-page-and-todos.md); the capstone chapter [Keycloak identity](../../platform/tutorials/phase-3-identity/03-keycloak-identity.md) |
| Suggested stacks | (A) Python + FastAPI + SQLAlchemy + React; (B) ASP.NET Core + FastEndpoints + EF Core + Angular; (C) Go + net/http + pgx + React. Exact versions in section 5.2 |
| Last updated | 2026-12-08 |

## Decisions already made (so you do not have to guess)

| # | Decision | Choice | Why |
|---|----------|--------|-----|
| D1 | Tenant isolation | One database, shared tables with a `tenant_id` column, PostgreSQL row-level security (RLS) with `FORCE ROW LEVEL SECURITY` | Cheapest to operate and migrate; operators can list tenants; the risk (a missed policy) is covered by the attack suite |
| D2 | How the database learns the tenant | Transaction-local settings `app.tenant_id`, `app.user_id`, `app.email`, `app.actor_kind`, written with `set_config(name, value, true)` as the first statements of every request transaction | A transaction-local setting is reset at commit or rollback, so a pooled connection cannot carry a tenant to the next request |
| D3 | Database roles | `p05_owner` (migrations), `p05_app` (API requests), `p05_system` (worker and webhook processing); none can bypass RLS | The runtime role must not be the table owner or a superuser (section 7.3) |
| D4 | Money | `bigint` minor units (euro cents), one currency (`EUR`), rounding half up, integer arithmetic only | No floats, no per-tenant currency maths in the sprint |
| D5 | Billing timing | Calendar month in UTC; invoices are issued after the period ends (in arrears) | One rule for every plan; proration lines make a mid-month upgrade fair |
| D6 | Plan change | Upgrade is immediate with proration lines; downgrade takes effect at the next period start with no proration | Avoids refunds and negative invoices |
| D7 | Who has which tenant role | The role lives in the database (`membership.role`), not in the token; one user belongs to exactly one tenant | The token proves who you are; the database says what you may do; no "active tenant" switch is needed |
| D8 | Identity provider | One Keycloak realm `p05`, self-registration on, e-mail verification off (no mail server), platform operators have the realm role `platform_operator` | One issuer and one key set; the API trusts exactly one issuer |
| D9 | Billing trigger | The Billing worker process runs a tick every 5 seconds; `worker tick --once` runs one tick and exits | Restartable by design: every step is idempotent |
| D10 | Webhook handling | Verify the signature, store the raw event in transaction 1, process it in transaction 2 | A processing bug never loses the event; the worker re-processes stored events |
| D11 | Idempotency | `Idempotency-Key` header stored in `idempotency_record` in the same transaction as the work; only 2xx responses are stored; records live 24 hours | One mechanism for usage and plan change; a crash stores nothing |
| D12 | Time source | Every business timestamp comes from the database function `app_now()`, which returns `dev_control.now_override` when set, else the wall clock | Tests can move time without waiting; the webhook timestamp check uses the wall clock |
| D13 | Rate limits | In-memory token bucket inside the Billing API process, per client address (sign-up) and per tenant (usage) | One API process in this sprint; no extra infrastructure |
| D14 | Test tooling | One black-box test harness written in Python (pytest, httpx, psycopg) for every stack | The same tests prove every stack against the same contract |
| D15 | Web client | One client (React for stacks A and C, Angular for stack B), tokens kept in memory only | Tokens in storage can be read by injected scripts |
| D16 | Ids | Random UUID v4 for every id; user ids are the Keycloak `sub` | Ids in URLs cannot be guessed; ownership is still enforced |
| D17 | Tax | One flat rate per tenant country from the `tax_rate` table, one tax line per invoice on the subtotal | One rounding step per invoice |

## Glossary

| Term | Meaning in this document |
|------|--------------------------|
| Tenant | One customer company; the unit of isolation |
| Plan, plan version | A price list row. A price change creates a new version; a version used by a subscription is never edited |
| Subscription | The one plan a tenant is on, with its current billing period |
| Billing period | One UTC calendar month, from the 1st at 00:00:00Z (inclusive) to the next 1st at 00:00:00Z (exclusive) |
| Metered usage, overage | Counted events (`ticket_created`); overage is the count above the plan's included units |
| Minor unit | One euro cent; 4900 means EUR 49.00 |
| Proration | Charging a part of a period: price x remaining days / days in the period |
| Invoice, ledger entry | The bill for one period; a signed money movement that never changes after it is written |
| Dunning | Retrying a failed payment on a schedule and then restricting the account |
| Past due, suspended | Tenant statuses after a failed payment, and after the last failed retry or an operator action |
| RLS, GUC | Row-level security; a PostgreSQL configuration setting such as `app.tenant_id` (a "grand unified configuration" variable) |
| Idempotency key | A client-chosen string that makes a repeated request return the first result instead of repeating the work |
| Webhook, HMAC | A call from PayFake to the Billing API; a keyed hash (HMAC-SHA-256) that proves the sender knows the shared secret |
| OIDC, PKCE, JWKS | OpenID Connect login; the proof key for the authorization-code flow; the JSON list of a server's public signing keys |
| ADR | Architecture decision record: one page with context, options, decision, consequences, sources |
| p95 | The latency under which 95 percent of requests finish (nearest-rank method, section 12.3) |
| Problem details | The JSON error format of RFC 9457 |
| MoSCoW | Priority labels; this document uses Must and Should only |

## 1. The brief

**Client:** *LumenDesk Ltd*, a six-person company that sells a shared inbox and ticketing tool to small shops and clinics. Today every
customer is a separate hand-built install, billing is a spreadsheet, and last month a support agent at one customer saw another customer's
tickets after a copy-paste mistake. LumenDesk wants one platform where many customer companies (tenants) share the same running system, are
strictly isolated from each other, subscribe to a plan, are billed monthly for a flat fee plus metered usage, and receive a correct invoice.

**Who uses it**

- Tenant staff (owner, billing admin, agent) sign in and manage their own company's subscription, members and invoices.
- LumenDesk operators (platform admins) list every tenant, suspend and resume a tenant and read the audit log. They never read a tenant's usage or tickets.
- A payment provider takes the money. You build a small simulator, **PayFake** (section 8.9), that behaves like one, including slow answers, duplicate webhooks, out-of-order webhooks and bad signatures.

**What you have at the end (demoable):** a running system where two tenants cannot see each other's data (proved by 20 automated attacks), a plan change with proration, a month-end billing run that produces invoices from recorded usage, payment webhooks that are verified and idempotent, retries that end in suspension, and an audit trail you can query. You also have six ADRs.

## 2. Goals and non-goals

**Learning goals**

- Enforce tenant isolation in the database with RLS and prove it with an attack suite.
- Model subscriptions, plans, usage and invoices so that money is always correct (integer minor units, one rounding rule).
- Make every write that touches money idempotent (client retries, webhook redelivery, double clicks, parallel workers).
- Verify webhook signatures over the raw body and reject replays.
- Design a multi-tenant identity model on Keycloak and validate tokens correctly.
- Keep an append-only audit log and use it to explain who did what, when and for which tenant.

**Non-goals**

- No real payment provider, card data or PCI scope. Never store card numbers, not even fake ones that look real; the "payment method" is a PayFake token such as `tok_succeed`.
- No tax engine: one flat rate per country from a table (the rates are teaching values, not tax advice).
- No ticketing features. The product is a stub: one endpoint records a usage event ("ticket created").
- No e-mail sending, no Kubernetes, no multi-region, no autoscaling, no tenant deletion (see stretch goal 9).
- No operator multi-factor authentication locally (a scripted password grant cannot pass it); section 10.5 lists it as an accepted risk.

## 3. Users and scenarios

| Persona | Description | Seeded login (password) |
|---------|-------------|-------------------------|
| Olivia, tenant owner | Runs a dental clinic, signs the company up, picks a plan, invites colleagues | `olivia` (`olivia-local-fake`) |
| Ben, billing admin | Tenant staff who reads invoices and sets the payment method | `ben` (`ben-local-fake`) |
| Aisha, agent | Tenant staff who only creates tickets (usage); must not see billing | `aisha` (`aisha-local-fake`) |
| Tom, owner of a second tenant | Owner of "Beta Clinic"; the victim in the attack suite | `tom` (`tom-local-fake`) |
| Tina, agent of Beta Clinic | Second-tenant agent | `tina` (`tina-local-fake`) |
| Marta, platform operator | LumenDesk employee: suspends non-paying tenants, reads audit, never sees usage | `marta` (`marta-local-fake`) |
| Nina, new visitor | Has a Keycloak account and no tenant yet; used for sign-up tests | `nina` (`nina-local-fake`) |
| PayFake | The simulated payment provider, a machine client | none (signature) |

| Id | Story |
|----|-------|
| S1 | As Olivia, I want to sign my company up on the Free plan, so that I can try the product with no card. |
| S2 | As Olivia, I want to upgrade to Business in the middle of the month and be charged only for the rest of the month, so that I pay fairly. |
| S3 | As Aisha, I want ticket creation to keep working at the plan limit with a clear warning, so that my customers are not blocked. |
| S4 | As Ben, I want a monthly invoice with the flat fee, the usage, tax and a total I can reconcile, so that my accountant is happy. |
| S5 | As Ben, I want a failed payment to retry and then move the account to "past due", so that nothing is lost silently. |
| S6 | As Marta, I want to suspend a tenant and see every action taken on that tenant, so that I can answer disputes. |
| S7 | As Olivia, I want to be sure another clinic can never see my data, so that I can trust the product. |
| S8 | As a developer, I want webhooks delivered twice or out of order to leave the system in the same final state, so that billing is correct. |
| S9 | As Olivia, I want to invite Ben and Aisha with a role each, so that colleagues get only the access they need. |
| S10 | As Ben, I want to set the payment method for my company, so that invoices are paid automatically. |
| S11 | As an integrator, I want every error in one predictable format and fair limits on the busy endpoints, so that my client handles failures correctly. |

## 4. Requirements

Priorities: **Must** (needed for a pass), **Should** (needed for a grade of 85 percent or more). No "Could" item remains: the former tenant deletion requirement is stretch goal 9.
Every acceptance test id (`AT-...`) is defined in section 12.1 with real data.

| Id | Requirement | Priority | Stories | Acceptance tests |
|----|-------------|----------|---------|------------------|
| R-01 | `POST /v1/signup` by a signed-in user without a tenant creates, in ONE database transaction, one tenant (status `active`, currency `EUR`), one membership (role `owner`), one subscription (plan `free`, current version, period = the current UTC calendar month) and one audit entry `tenant.signup`. Any failure leaves zero rows (the caller's `app_user` row is written in the same transaction, so it is rolled back too) | Must | S1 | AT-R01-1, AT-R01-2, AT-R01-3 |
| R-02 | The 15 RLS-protected tables (section 7.4) are isolated by the database: with the runtime role `p05_app` and no tenant setting, every one returns zero rows; with tenant A set, rows of tenant B are invisible and cannot be written. The runtime roles are not superuser, not table owner and do not have `BYPASSRLS`, `TRUNCATE` or `REFERENCES` | Must | S7 | AT-R02-1, AT-R02-2, AT-R02-3 |
| R-03 | The tenant of a request is derived only from the validated token (`sub` looked up in `membership`). A client-supplied `X-Tenant-Id` that differs from it gives 403 `tenant-mismatch` and an audit entry; a `tenant_id` or `id` field in a request body gives 422. Tokens are validated for signature, issuer, audience, expiry and type | Must | S7 | AT-R03-1, AT-R03-2, AT-R03-3, AT-R03-4 |
| R-04 | Plans are data (section 7.2 `plan`) and versioned. A price change inserts a new version; a new subscription uses the current version; an existing subscription keeps its version until its next period starts; a plan row's price columns can never be edited | Must | S1, S2 | AT-R04-1, AT-R04-2, AT-R04-3 |
| R-05 | `POST /v1/usage` and `POST /v1/subscription/change` require `Idempotency-Key`. Same key and same request: the stored response, nothing repeated. Same key and a different request: 422. 50 parallel identical requests create one record. A usage event dated before the current period start gives 422 | Must | S3, S8 | AT-R05-1, AT-R05-2, AT-R05-3, AT-R05-4, AT-R05-5 |
| R-06 | Plan upgrade is immediate and writes a proration record (credit for the unused days of the old plan, charge for the remaining days of the new plan); a downgrade is stored as `pending_plan_id` and applied at the next period start. Formulas and worked numbers: section 8.2 | Must | S2 | AT-R06-1, AT-R06-2, AT-R06-3, AT-R06-4, AT-R06-5 |
| R-07 | The billing run creates exactly one invoice per subscription per period, even when run twice, run by two workers at once, or restarted after a crash | Must | S4 | AT-R07-1, AT-R07-2, AT-R07-3 |
| R-08 | All amounts are `bigint` minor units; one rounding rule (section 8.1); every invoice satisfies the invariants of section 8.3 | Must | S4 | AT-R08-1, AT-R08-2, AT-R08-3 |
| R-09 | `POST /v1/webhooks/payfake` verifies an HMAC-SHA-256 signature over the raw body and a timestamp within 300 seconds; any signature or timestamp failure gives 401 and no state change (a body over 64 KiB gives 413, a body that is not a valid event gives 400, also with no state change) | Must | S8 | AT-R09-1 to AT-R09-8 |
| R-10 | Webhook processing is idempotent by event id and tolerant of reordering and duplicates, using the rules of section 8.7; a payment writes exactly one ledger entry of kind `payment_received`; a payment whose webhooks were lost is settled by the `reconcile` step (section 8.6) | Must | S8 | AT-R10-1 to AT-R10-7 |
| R-11 | A failed payment is retried 24 hours after the first failure and 72 hours after the second; the first failure sets the tenant to `past_due`; the third failure sets the invoice to `uncollectible` and the tenant to `suspended`; a success restores `active` | Should | S5 | AT-R11-1, AT-R11-2, AT-R11-3 |
| R-12 | Every action in the audit catalogue (section 8.8) writes one `audit_entry` in the same transaction as the change. The runtime roles cannot update or delete audit rows | Must | S6 | AT-R12-1, AT-R12-2, AT-R12-3, AT-R12-4 |
| R-13 | A platform operator can list tenants, suspend and resume a tenant, and read the audit log, and gets 403 on every tenant-data endpoint. Users of a suspended tenant get 403 `tenant-suspended` on everything except `GET /v1/me` | Must | S6 | AT-R13-1, AT-R13-2 |
| R-14 | Tenant roles `owner`, `billing_admin`, `agent` are enforced per endpoint by the matrix in section 10.2 (deny by default) | Must | S9 | AT-R14-1, AT-R14-2, AT-R14-3 |
| R-15 | Every 4xx and 5xx response is RFC 9457 `application/problem+json` with the fields of section 9.2; lists use cursor pagination (default 20, maximum 100); every response carries `X-Request-Id` | Should | S11 | AT-R15-1, AT-R15-2 |
| R-16 | Token-bucket rate limits: sign-up 20 requests per minute per client address (the value of `RATE_SIGNUP_PER_MINUTE`, default 20; section 5.4); usage 100 requests per second per tenant (burst 100). Over the limit: 429 with an integer `Retry-After` header. A noisy tenant does not slow another tenant | Should | S11 | AT-R16-1, AT-R16-2 |
| R-17 | `GET /v1/dashboard` shows the current plan, usage so far, a forecast computed by the same function as the billing run, and the latest three invoices; usage appears immediately after the event | Should | S3, S4 | AT-R17-1 |
| R-18 | The owner invites people by e-mail address and role (`billing_admin` or `agent`); the invited person accepts after signing in with a verified e-mail; the owner lists and removes members | Must | S9 | AT-R18-1, AT-R18-2, AT-R18-3, AT-R18-4 |
| R-19 | The billing run creates a payment attempt per invoice with a total above zero; the worker sends it to PayFake with the payment id as `Idempotency-Key`; billing admins set the payment method (`PUT /v1/payment-method`) | Must | S4, S5, S10 | AT-R19-1, AT-R19-2, AT-R19-3, AT-R19-4, AT-R19-5 |

**Non-functional requirements** (how each is measured: section 12.3)

| Id | Requirement | Target | Stories | Acceptance test |
|----|-------------|--------|---------|-----------------|
| N-01 | Usage ingest latency | p95 below 100 ms at a constant 50 requests per second for 60 seconds | S3 | AT-N01-1 |
| N-02 | Billing run | 5,000 subscriptions invoiced in under 60 seconds | S4 | AT-N02-1 |
| N-03 | Isolation attack suite | The 20 attacks finish in under 30 seconds; any cross-tenant read that succeeds fails the run (non-zero exit code) | S7 | AT-N03-1 |
| N-04 | Secrets | No secret in git; all secrets come from environment variables; no secret or token in logs | S7 | AT-N04-1 |
| N-05 | Time | Every timestamp column is `timestamptz`; billing boundaries are UTC and unchanged by the database or server time zone | S4 | AT-N05-1, AT-N05-2 |

### 4.1 Traceability matrix

| Requirement | Story | Operation or screen | Data entities | Acceptance tests | Week |
|-------------|-------|---------------------|---------------|------------------|------|
| R-01 | S1 | `POST /v1/signup`; screen Sign-up | tenant, membership, subscription, plan, app_user, audit_entry | AT-R01-1..3 | 1 |
| R-02 | S7 | every operation; attacks ISO-17 to ISO-20 | all 15 RLS tables | AT-R02-1..3 | 2 |
| R-03 | S7 | `X-Tenant-Id` handling, token validation; attacks ISO-01, ISO-05 to ISO-07, ISO-12 to ISO-16 | membership, audit_entry | AT-R03-1..3 (week 2), AT-R03-4 (week 3) | 2, 3 |
| R-04 | S1, S2 | `GET /v1/plans`; billing rollover | plan, subscription | AT-R04-1, AT-R04-2 (week 4), AT-R04-3 (week 5) | 4, 5 |
| R-05 | S3, S8 | `POST /v1/usage`; `POST /v1/subscription/change` | idempotency_record, usage_event, usage_rollup, proration_item | AT-R05-1..3 and AT-R05-5 (week 4), AT-R05-4 (week 5) | 4, 5 |
| R-06 | S2 | `GET /v1/subscription`; `POST /v1/subscription/change`; screen Dashboard | subscription, proration_item, plan | AT-R06-1..5 | 5 |
| R-07 | S4 | worker step `billing` | invoice, invoice_line, subscription, ledger_entry | AT-R07-1..3 | 5 |
| R-08 | S4 | worker step `billing`; `GET /v1/invoices` | invoice, invoice_line | AT-R08-1..3 | 5 |
| R-09 | S8 | `POST /v1/webhooks/payfake` | webhook_event | AT-R09-1..8 | 6 |
| R-10 | S8 | webhook processor; worker steps `webhooks` and `reconcile` | webhook_event, payment, invoice, ledger_entry | AT-R10-1..7 | 6 |
| R-11 | S5 | worker step `retries`; payment failure handler | payment, invoice, tenant, audit_entry | AT-R11-1..3 | 7 |
| R-12 | S6 | `GET /v1/operator/audit`; every writing operation | audit_entry | AT-R12-1..3 (week 3), AT-R12-4 (week 7) | 3, 7 |
| R-13 | S6 | `POST /v1/operator/tenants/{id}/suspend` and `/resume`; screen Operator tenants | tenant, audit_entry | AT-R13-1 (week 3), AT-R13-2 (week 5) | 3, 5 |
| R-14 | S9 | role matrix, every tenant operation | membership | AT-R14-1..3 | 2 |
| R-15 | S11 | every operation | none | AT-R15-1 (week 1), AT-R15-2 (week 5) | 1, 5 |
| R-16 | S11 | `POST /v1/signup`, `POST /v1/usage` | none (in memory) | AT-R16-1, AT-R16-2 | 4 |
| R-17 | S3, S4 | `GET /v1/dashboard`; screen Dashboard | usage_rollup, subscription, invoice | AT-R17-1 | 7 |
| R-18 | S9 | `POST /v1/tenant/invitations`, `POST /v1/invitations/{id}/accept`, member endpoints; screen Members | invitation, membership, app_user | AT-R18-1..4 | 2 |
| R-19 | S4, S5, S10 | `PUT /v1/payment-method`; worker step `dispatch`; screen Payment method | payment, payment_method | AT-R19-5 (week 4), AT-R19-1..4 (week 6) | 4, 6 |
| N-01 | S3 | `POST /v1/usage` | usage_event, usage_rollup | AT-N01-1 | 4, 8 |
| N-02 | S4 | worker step `billing` | invoice, invoice_line | AT-N02-1 | 5, 8 |
| N-03 | S7 | attack suite | all RLS tables | AT-N03-1 | 2 |
| N-04 | S7 | repository, logs | none | AT-N04-1 | 1, 8 |
| N-05 | S4 | every timestamp | all tables | AT-N05-1 (week 1), AT-N05-2 (week 5) | 1, 5 |

## 5. Setup (follow it top to bottom)

Everything is free and local. **No accounts, no API keys, no cloud services.** Docker is temporary: you start it for your work and remove it with the cleanup command in section 5.8.

### 5.1 What to install

Install the common tools (the first five rows), then only the row of your stack: Go for stack C, .NET SDK for stack B. Open a **new** terminal after each install so the PATH refreshes. Python is needed by every stack (the tests and scripts); Node.js is needed by every stack (the web client).

| Tool | Version | Why | Install: Windows (PowerShell) | Install: macOS | Install: Linux (Debian, Ubuntu) | Check and expected output | Download |
|------|---------|-----|-------------------------------|----------------|---------------------------------|---------------------------|----------|
| Docker Desktop with Compose v2 | Docker 29.9.3, Compose 5.7.0 or newer | Runs Postgres and Keycloak | `winget install --id Docker.DockerDesktop -e`, then start Docker Desktop and wait for "Engine running" (WSL 2, Linux containers) | `brew install --cask docker-desktop`, then open Docker | Docker Engine and the Compose plugin: follow the page in the last column | `docker --version` prints `Docker version 29.9.3, build ...`; `docker compose version` prints `Docker Compose version v5.7.0` | https://docs.docker.com/get-started/get-docker/ |
| Git | 2.28 or newer | Version control | `winget install --id Git.Git -e` | `brew install git` | `sudo apt install git` | `git --version` prints `git version 2.` followed by the release | https://git-scm.com/downloads |
| Python | 3.12 or newer (author run 3.15.2) | The test harness, `scripts\*.py`, and stack A | `winget install --id Python.Python.3.12 -e` | `brew install python@3.12` | `sudo apt install python3 python3-venv` | `python --version` (`python3 --version` on macOS and Linux) prints `Python 3.12.` or newer | https://www.python.org/downloads/ |
| curl | 8.x | Calls used in the checks | Built into Windows 10 and 11: use `curl.exe` (not the PowerShell alias `curl`) | Built in | `sudo apt install curl` | `curl --version` first line starts with `curl 8.` | https://curl.se/download.html |
| Node.js and npm (web client, all stacks) | Node 26.13.1, npm 11.20.0 | Builds and runs the web client | `winget install --id OpenJS.NodeJS -e --version 26.13.1` | Installer of 26.13.1 from the download page | Installer or binary archive of 26.13.1 from the download page | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | https://nodejs.org/en/download/archive/v26.13.1 |
| Go (stack C only) | 1.27.4 | Compiler and tools | `winget install --id GoLang.Go -e --version 1.27.4` | `brew install go` (must print 1.27.4 or newer 1.27.x) | Archive from the download page | `go version` prints `go version go1.27.4` followed by your OS and CPU | https://go.dev/doc/install |
| .NET SDK (stack B only) | 11.0.100 | Compiler and tools | `winget install --id Microsoft.DotNet.SDK.11 -e --version 11.0.100` (if winget does not find the id, use the download page) | Installer from the download page | Installer or script from the download page | `dotnet --version` prints `11.0.100` | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |
| VS Code with the Draw.io Integration extension (optional) | any current | Opens the `.drawio` diagrams in `diagrams\` | `winget install --id Microsoft.VisualStudioCode -e`, then `code --install-extension hediet.vscode-drawio` | `brew install --cask visual-studio-code`, then the same `code` command | https://code.visualstudio.com/download, then the same `code` command | `code --list-extensions` lists `hediet.vscode-drawio` | https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio |

Disk and memory: at least 3 GB of free disk for the images and 8 GB of free RAM for Docker, Keycloak and your stack.

### 5.2 The three stacks (pick one)

Versions are the ones the Code101 capstones use (the generated lists `capstones\backend-*\REQUIREMENTS.md` and `capstones\web-*\REQUIREMENTS.md`). The API, the worker and PayFake of one stack share one code base and one language. The Billing API, Billing worker and PayFake run on your machine, not in Docker; Docker runs only Postgres and Keycloak (Diagram 4 in section 6.1).

| | A: Python | B: ASP.NET Core | C: Go |
|---|-----------|-----------------|-------|
| Language and runtime | Python 3.12 or newer | .NET SDK 11.0.100, `net11.0` | Go 1.27.4 |
| Web framework | `fastapi==0.165.0`, `uvicorn==0.54.0`, `pydantic==2.14.4` | FastEndpoints 9.0.0 | standard library `net/http` (Go 1.22 pattern routing) |
| Database access | `SQLAlchemy==2.1.9` (Core, sync, `QueuePool`) with `psycopg[binary]==3.3.9` | EF Core 11.0.0 with `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0 | `github.com/jackc/pgx/v5` v5.13.0 with `pgxpool` |
| Token validation | `PyJWT[crypto]==2.15.1` (`PyJWKClient`) | `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 | `github.com/golang-jwt/jwt/v5` v5.3.1 plus your own JWKS fetch (as in `capstones\backend-go`) |
| HTTP client (PayFake calls) | `httpx==0.28.1` | `HttpClient` | `net/http` |
| Web client | React 19.3.1 (section 5.7) | Angular 22.3.0 (section 5.7) | React 19.3.1 |
| Scaffold (repository root, after `git init`) | `python -m venv api/.venv`, activate it (Windows `api\.venv\Scripts\Activate.ps1`, macOS and Linux `source api/.venv/bin/activate`), create `api/requirements.txt` (below), `pip install -r api/requirements.txt` | `dotnet new web -n P05.Api -o api/P05.Api -f net11.0`, `dotnet new web -n P05.PayFake -o payfake/P05.PayFake -f net11.0`, then the four `dotnet add` commands below | `go mod init p05`, `go get github.com/jackc/pgx/v5@v5.13.0`, `go get github.com/golang-jwt/jwt/v5@v5.3.1` |
| Start API (listens on `API_PORT`, default 8105) | from `api`: `python -m uvicorn app.main:app --host 127.0.0.1 --port <API_PORT>` | `dotnet run --project api/P05.Api` (the program builds its URL `http://127.0.0.1:<API_PORT>` from the variable) | `go run ./cmd/api` |
| Start worker loop | from `api`: `python -m app.worker` | `dotnet run --project api/P05.Api -- worker` | `go run ./cmd/api worker` |
| Run one tick | from `api`: `python -m app.worker tick --once [--only STEP]` | `dotnet run --project api/P05.Api -- worker tick --once [--only STEP]` | `go run ./cmd/api worker tick --once [--only STEP]` |
| Start PayFake (listens on `PAYFAKE_PORT`, default 8106) | from `payfake`: `python -m uvicorn main:app --host 127.0.0.1 --port <PAYFAKE_PORT>` | `dotnet run --project payfake/P05.PayFake` (reads `PAYFAKE_PORT`) | `go run ./cmd/payfake` |

`<API_PORT>` and `<PAYFAKE_PORT>` stand for the values of the variables of the same name; `scripts/dev.py` substitutes them (section 5.9).

`api/requirements.txt` for stack A (PayFake shares this environment):

```
fastapi==0.165.0
uvicorn==0.54.0
pydantic==2.14.4
SQLAlchemy==2.1.9
psycopg[binary]==3.3.9
PyJWT[crypto]==2.15.1
httpx==0.28.1
```

The four `dotnet add` commands of stack B (run once, from the repository root): `dotnet add api/P05.Api package FastEndpoints --version 9.0.0`, `dotnet add api/P05.Api package Microsoft.AspNetCore.Authentication.JwtBearer --version 11.0.0`, `dotnet add api/P05.Api package Microsoft.EntityFrameworkCore --version 11.0.0`, `dotnet add api/P05.Api package Npgsql.EntityFrameworkCore.PostgreSQL --version 11.0.0`. In stack B set the JWT bearer options `Authority` to `KEYCLOAK_ISSUER` and `RequireHttpsMetadata` to `false` (the issuer is plain HTTP on loopback). `dotnet`, `go`, `python` and `node` accept `/` in paths on Windows; the folder trees below use `/`.

`WORKER STEP` names for `--only`: `webhooks`, `billing`, `dispatch`, `retries`, `reconcile`, `purge` (section 8.6). `worker tick --once` prints one line per step, `step=<name> processed=<n> elapsed_ms=<ms>`, then `tick done`, and exits 0 (non-zero on an unhandled error). `--only STEP` runs only that step.

**Folder layout** (all stacks share the top level; the stack-specific `api/` and `payfake/` trees follow):

```
p05/
  .env.example            .gitignore            .gitattributes        compose.yaml        README.md
  docs/adr/0001-isolation.md   0002-tenant-context-and-pooling.md   0003-money-and-proration.md
           0004-identity-model.md   0005-webhook-handling.md   0006-billing-trigger.md
  docs/measurements.md
  db/init/00-roles.sh
  db/migrations/0001_functions.sql   0002_schema.sql   0003_grants_and_rls.sql   0004_seed.sql
  keycloak/realm-p05.json
  openapi/billing-api.yaml        openapi/payfake.yaml
  scripts/dev.py   scripts/migrate.py   scripts/smoke.py   scripts/seed_load.py   scripts/demo_world.py
  tests/pytest.ini  tests/requirements.txt  tests/conftest.py  tests/jwks_server.py  tests/loadtest.py  tests/test_*.py
  api/   payfake/   web/   backups/
```

Stack A `api/` and `payfake/`:

```
api/requirements.txt
api/app/main.py        application, middleware order (section 9.1), routes
api/app/settings.py    environment variables (section 5.4)
api/app/auth.py        token validation
api/app/db.py          engines for p05_app and p05_system, request transaction, set_config calls
api/app/problems.py    error catalogue (section 9.2)
api/app/ratelimit.py   token buckets
api/app/money.py       round_half_up, proration, invoice computation (section 8)
api/app/routes_*.py    one module per resource group of section 9
api/app/webhooks.py    signature check and processor (section 8.7)
api/app/worker.py      worker steps and the command line (section 5.2)
payfake/main.py        PayFake (section 8.9)
```

Stack B: `api/P05.Api/{P05.Api.csproj, Program.cs, Settings.cs, Auth/, Data/ (DbContext and the transaction interceptor that calls set_config), Endpoints/ (one class per operation), Billing/ (Money.cs, InvoiceCalculator.cs, BillingRun.cs), Webhooks/, Worker/}` and `payfake/P05.PayFake/{P05.PayFake.csproj, Program.cs}`.
Stack C: `go.mod`, `cmd/api/main.go`, `cmd/payfake/main.go`, `internal/{settings,auth,db,problems,ratelimit,money,billing,webhooks,worker,routes}/`.

### 5.3 Repository files (create each exactly as shown)

`.gitignore`:

```
.env
.venv/
.run/
backups/
node_modules/
bin/
obj/
dist/
__pycache__/
```

`.gitattributes` (stops Windows from converting the init script to CRLF line endings, which breaks it inside Linux containers):

```
*.sh text eol=lf
*.sql text eol=lf
*.json text eol=lf
```

`.env.example` (copy it to `.env` with `Copy-Item .env.example .env` on Windows PowerShell or `cp .env.example .env` on macOS and Linux; never commit `.env`):

```
# Disposable local practice only. Never reuse these values anywhere else.
STACK=python
P05_PROCESSES=api
P05_ENV=dev
LOG_LEVEL=info
POSTGRES_DB=p05
POSTGRES_ADMIN_USER=p05_admin
POSTGRES_ADMIN_PASSWORD=p05_admin_local_only
P05_OWNER_PASSWORD=p05_owner_local_only
P05_APP_PASSWORD=p05_app_local_only
P05_SYSTEM_PASSWORD=p05_system_local_only
DB_HOST=127.0.0.1
POSTGRES_PORT=55432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8185
KEYCLOAK_ISSUER=http://localhost:8185/realms/p05
KEYCLOAK_JWKS_URL=http://127.0.0.1:8185/realms/p05/protocol/openid-connect/certs
API_AUDIENCE=p05-api
API_PORT=8105
PAYFAKE_PORT=8106
PAYFAKE_URL=http://127.0.0.1:8106
PAYFAKE_API_KEY=pf_key_local_only
PAYFAKE_WEBHOOK_SECRET=whsec_local_only_p05
PAYFAKE_WEBHOOK_URL=http://127.0.0.1:8105/v1/webhooks/payfake
WEB_PORT=5105
WEB_ORIGIN=http://localhost:5105
WORKER_TICK_SECONDS=5
RATE_SIGNUP_PER_MINUTE=600
```

### 5.4 Environment variables

All values are fake and local. You change none of them to get a working system; change the ports only when a port is taken (section 5.5). `RATE_SIGNUP_PER_MINUTE=600` is deliberately above the requirement: every test signs up from the same address (`127.0.0.1`), and with 20 per minute the test fixtures would be refused; the code default when the variable is unset is 20, and AT-R16-1 starts its own API process with the value 20. The stack's processes read them from the environment: `scripts/dev.py` loads `.env` and passes every variable to the processes it starts (section 5.9); Docker Compose reads `.env` by itself; the tests read `.env` directly.

| Variable | Read by | Meaning |
|----------|---------|---------|
| `STACK` | `scripts/dev.py` | `python`, `dotnet` or `go`: which start commands of section 5.2 to run |
| `P05_PROCESSES` | `scripts/dev.py` | Comma-separated processes `dev.py start` runs: `api`, `payfake`. It starts as `api`; week 6 changes it to `api,payfake`. Never list `worker` while you run the tests: the tests run worker ticks themselves with `dev.py tick`, and a looping worker would race them (start the loop by hand with `dev.py start worker`) |
| `P05_ENV` | Billing API, Billing worker | `dev` enables the fault hook of `dev_control.fault`; any other value ignores it. The clock override `dev_control.now_override` is a database value that only `p05_owner` can write |
| `LOG_LEVEL` | all processes | `debug`, `info`, `warn` or `error`; default `info` |
| `POSTGRES_DB` | Compose, all processes, tests | Database name `p05` |
| `POSTGRES_ADMIN_USER`, `POSTGRES_ADMIN_PASSWORD` | Compose, backup and restore only | Bootstrap superuser; never used by the API, worker or tests |
| `P05_OWNER_PASSWORD` | init script, `scripts/migrate.py`, `scripts/dev.py`, tests, `scripts/seed_load.py` | Password of role `p05_owner` |
| `P05_APP_PASSWORD` | Billing API, tests | Password of role `p05_app` |
| `P05_SYSTEM_PASSWORD` | Billing API (webhook route only), Billing worker | Password of role `p05_system` |
| `DB_HOST`, `POSTGRES_PORT` | all processes, tests | `127.0.0.1` and `55432` |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | Compose | Keycloak bootstrap admin for the console at `http://localhost:8185` |
| `KEYCLOAK_PORT` | Compose, tests | `8185` |
| `KEYCLOAK_ISSUER` | Billing API, tests | The exact `iss` value of valid tokens |
| `KEYCLOAK_JWKS_URL` | Billing API | Where to fetch the signing keys |
| `API_AUDIENCE` | Billing API | The required `aud` value, `p05-api` |
| `API_PORT`, `PAYFAKE_PORT` | start commands, tests | `8105`, `8106` |
| `PAYFAKE_URL` | Billing worker, tests | Base URL of PayFake |
| `PAYFAKE_API_KEY` | Billing worker, PayFake | Sent as header `X-PayFake-Key` |
| `PAYFAKE_WEBHOOK_SECRET` | Billing API, PayFake, tests | HMAC key of webhook signatures |
| `PAYFAKE_WEBHOOK_URL` | PayFake | Where PayFake delivers webhooks |
| `WEB_PORT`, `WEB_ORIGIN` | web client, Billing API | The only CORS origin the API allows |
| `WORKER_TICK_SECONDS` | Billing worker | Seconds between ticks, default 5 |
| `RATE_SIGNUP_PER_MINUTE` | Billing API | Capacity and refill per minute of the sign-up token bucket; default 20 when unset |

### 5.5 Local ports

| Port | Process | Notes |
|------|---------|-------|
| 55432 | Postgres (Docker), published on `127.0.0.1` only | Chosen to avoid 5432 used by other Code101 labs |
| 8185 | Keycloak (Docker), published on `127.0.0.1` only | Chosen to avoid 8180 used by other Code101 labs |
| 8105 | Billing API | |
| 8106 | PayFake | |
| 5105 | Web client | |
| 8195 | Extra Billing API started by AT-R03-4 (week 3) | Only while that test runs |
| 8196 | Extra Billing API started by AT-R16-1 (week 4) | Only while that test runs |
| 8199 | `tests/jwks_server.py` (week 3) | Only while AT-R03-4 runs |

A port is taken when a command fails with "address already in use" or "port is already allocated". Find the owner: Windows `netstat -ano | findstr :55432` (the last column is the process id; `tasklist /FI "PID eq <id>"` names it); macOS and Linux `lsof -i :55432`. Stop that program, or change the port in `.env` (and in the stack commands of section 5.2 for 8105 and 8106) and restart. Stop one Code101 project before starting another: the smoke script of this project (section 5.8) uses the same ports as the development stack.

### 5.6 Docker, Keycloak and the database

`compose.yaml` (starts only Postgres and Keycloak; Compose reads the variables from `.env`):

```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_ADMIN_USER}
      POSTGRES_PASSWORD: ${POSTGRES_ADMIN_PASSWORD}
      P05_OWNER_PASSWORD: ${P05_OWNER_PASSWORD}
      P05_APP_PASSWORD: ${P05_APP_PASSWORD}
      P05_SYSTEM_PASSWORD: ${P05_SYSTEM_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-55432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db/migrations:/migrations:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8185}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8185}:8080"
    volumes:
      - ./keycloak/realm-p05.json:/opt/keycloak/data/import/realm-p05.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
volumes:
  pg_data:
```

Block by block: `db` is Postgres 17 (Alpine). `POSTGRES_USER` is the bootstrap superuser `p05_admin`. The three `P05_*_PASSWORD` variables are only read by the init script below. `ports` publishes the database on the host loopback only. `./db/init` is run once, when the data volume is empty. `./db/migrations` is mounted so `scripts/migrate.py` can run `psql` inside the container (the image already contains `psql`, so you install nothing on the host). `keycloak` runs the development mode of Keycloak 26.8.2 and imports the realm file at start; `start-dev` is for local work only. The healthchecks make `docker compose up --wait` return only when both services are ready.

`db/init/00-roles.sh` (runs once as the bootstrap superuser; creates the three login roles and locks the database down):

```sh
#!/bin/sh
set -eu
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<SQL
CREATE ROLE p05_owner  LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE PASSWORD '${P05_OWNER_PASSWORD}';
CREATE ROLE p05_app    LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE PASSWORD '${P05_APP_PASSWORD}';
CREATE ROLE p05_system LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE PASSWORD '${P05_SYSTEM_PASSWORD}';
ALTER DATABASE ${POSTGRES_DB} OWNER TO p05_owner;
REVOKE ALL ON DATABASE ${POSTGRES_DB} FROM PUBLIC;
GRANT CONNECT ON DATABASE ${POSTGRES_DB} TO p05_owner, p05_app, p05_system;
ALTER SCHEMA public OWNER TO p05_owner;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO p05_app, p05_system;
SQL
```

`keycloak/realm-p05.json` (realm `p05`; the four clients and seven users of section 3; every password is fake and local):

```json
{
  "realm": "p05",
  "displayName": "LumenDesk P05",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": true,
  "verifyEmail": false,
  "resetPasswordAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "bruteForceProtected": true,
  "failureFactor": 5,
  "accessTokenLifespan": 300,
  "accessCodeLifespan": 60,
  "ssoSessionIdleTimeout": 1800,
  "ssoSessionMaxLifespan": 36000,
  "defaultSignatureAlgorithm": "RS256",
  "roles": { "realm": [ { "name": "platform_operator", "description": "LumenDesk staff: suspend, resume, read audit" } ] },
  "clientScopes": [
    { "name": "basic", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "sub", "protocol": "openid-connect", "protocolMapper": "oidc-sub-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" } } ] },
    { "name": "profile", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        { "name": "full name", "protocol": "openid-connect", "protocolMapper": "oidc-full-name-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } },
        { "name": "username", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-attribute-mapper", "consentRequired": false,
          "config": { "user.attribute": "username", "claim.name": "preferred_username", "jsonType.label": "String", "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } } ] },
    { "name": "email", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        { "name": "email", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-attribute-mapper", "consentRequired": false,
          "config": { "user.attribute": "email", "claim.name": "email", "jsonType.label": "String", "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } },
        { "name": "email verified", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-property-mapper", "consentRequired": false,
          "config": { "user.attribute": "emailVerified", "claim.name": "email_verified", "jsonType.label": "boolean", "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } } ] },
    { "name": "roles", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "realm roles", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-realm-role-mapper", "consentRequired": false,
          "config": { "claim.name": "realm_access.roles", "jsonType.label": "String", "multivalued": "true", "access.token.claim": "true", "introspection.token.claim": "true" } } ] },
    { "name": "web-origins", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "allowed web origins", "protocol": "openid-connect", "protocolMapper": "oidc-allowed-origins-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" } } ] },
    { "name": "p05-api-audience", "protocol": "openid-connect", "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "p05-api-audience", "protocol": "openid-connect", "protocolMapper": "oidc-audience-mapper", "consentRequired": false,
          "config": { "included.client.audience": "p05-api", "id.token.claim": "false", "access.token.claim": "true", "introspection.token.claim": "true" } } ] }
  ],
  "clients": [
    { "clientId": "p05-web", "name": "Web client", "enabled": true, "protocol": "openid-connect", "publicClient": true,
      "standardFlowEnabled": true, "implicitFlowEnabled": false, "directAccessGrantsEnabled": false, "serviceAccountsEnabled": false, "fullScopeAllowed": true,
      "redirectUris": ["http://localhost:5105/*"], "webOrigins": ["http://localhost:5105"],
      "attributes": { "pkce.code.challenge.method": "S256", "post.logout.redirect.uris": "http://localhost:5105/*" },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "web-origins", "p05-api-audience"], "optionalClientScopes": [] },
    { "clientId": "p05-api", "name": "Billing API (resource server)", "enabled": true, "protocol": "openid-connect", "publicClient": false,
      "standardFlowEnabled": false, "implicitFlowEnabled": false, "directAccessGrantsEnabled": false, "serviceAccountsEnabled": false, "fullScopeAllowed": false,
      "defaultClientScopes": [], "optionalClientScopes": [] },
    { "clientId": "p05-smoke", "name": "Scripts and tests only (password grant)", "enabled": true, "protocol": "openid-connect", "publicClient": true,
      "standardFlowEnabled": false, "implicitFlowEnabled": false, "directAccessGrantsEnabled": true, "serviceAccountsEnabled": false, "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "email", "roles", "p05-api-audience"], "optionalClientScopes": [] },
    { "clientId": "p05-noaud", "name": "Tests only: tokens without the API audience", "enabled": true, "protocol": "openid-connect", "publicClient": true,
      "standardFlowEnabled": false, "implicitFlowEnabled": false, "directAccessGrantsEnabled": true, "serviceAccountsEnabled": false, "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "email", "roles"], "optionalClientScopes": [] }
  ],
  "users": [
    { "id": "00000000-0000-4000-8000-000000000001", "username": "olivia", "email": "olivia@alpha.test", "emailVerified": true, "firstName": "Olivia", "lastName": "Owner", "enabled": true,
      "credentials": [ { "type": "password", "value": "olivia-local-fake", "temporary": false } ] },
    { "id": "00000000-0000-4000-8000-000000000002", "username": "ben", "email": "ben@alpha.test", "emailVerified": true, "firstName": "Ben", "lastName": "Billing", "enabled": true,
      "credentials": [ { "type": "password", "value": "ben-local-fake", "temporary": false } ] },
    { "id": "00000000-0000-4000-8000-000000000003", "username": "aisha", "email": "aisha@alpha.test", "emailVerified": true, "firstName": "Aisha", "lastName": "Agent", "enabled": true,
      "credentials": [ { "type": "password", "value": "aisha-local-fake", "temporary": false } ] },
    { "id": "00000000-0000-4000-8000-000000000004", "username": "tom", "email": "tom@beta.test", "emailVerified": true, "firstName": "Tom", "lastName": "Owner", "enabled": true,
      "credentials": [ { "type": "password", "value": "tom-local-fake", "temporary": false } ] },
    { "id": "00000000-0000-4000-8000-000000000005", "username": "tina", "email": "tina@beta.test", "emailVerified": true, "firstName": "Tina", "lastName": "Agent", "enabled": true,
      "credentials": [ { "type": "password", "value": "tina-local-fake", "temporary": false } ] },
    { "id": "00000000-0000-4000-8000-000000000006", "username": "marta", "email": "marta@lumendesk.test", "emailVerified": true, "firstName": "Marta", "lastName": "Operator", "enabled": true,
      "credentials": [ { "type": "password", "value": "marta-local-fake", "temporary": false } ], "realmRoles": ["platform_operator"] },
    { "id": "00000000-0000-4000-8000-000000000007", "username": "nina", "email": "nina@gamma.test", "emailVerified": true, "firstName": "Nina", "lastName": "Newcomer", "enabled": true,
      "credentials": [ { "type": "password", "value": "nina-local-fake", "temporary": false } ] }
  ]
}
```

Keys that matter: `registrationAllowed: true` lets a visitor create a Keycloak account (the sign-up screen starts there); `verifyEmail: false` because there is no mail server, which is why only tokens with `email_verified: true` can accept an invitation (section 10.1); `duplicateEmailsAllowed: false` keeps one account per e-mail; `accessTokenLifespan: 300` gives 5-minute access tokens; `pkce.code.challenge.method: S256` makes the web client use PKCE; `p05-smoke` is the only client with the password grant and exists for tests and scripts; `p05-noaud` produces valid tokens without the API audience for attack ISO-15; the `p05-api-audience` scope adds `p05-api` to `aud`; the `roles` scope puts realm roles in `realm_access.roles`. You change none of these keys.

### 5.7 Web client

| Item | Stacks A and C (React) | Stack B (Angular) |
|------|-------------------------|-------------------|
| Scaffold (repository root) | `npm create vite@9.3.4 web -- --template react-ts --no-interactive` (9.3.4 is the version of the generator `create-vite`, not of Vite), then in `web`: `npm install --save-exact react@19.3.1 react-dom@19.3.1 react-router@8.5.2 @tanstack/react-query@5.108.3 oidc-client-ts@3.5.0 react-oidc-context@3.3.1` and `npm install --save-exact --save-dev vite@8.3.8 @vitejs/plugin-react@6.3.0 typescript@5.9.3` | `npx --yes @angular/cli@22.3.0 new web --routing --style=css --ssr=false --ai-config=none --skip-git --defaults`, then in `web`: `npm install --save-exact angular-oauth2-oidc@22.0.2` |
| Start | in `web`: `npm run dev -- --host 127.0.0.1 --port 5105` | in `web`: `npx ng serve --host 127.0.0.1 --port 5105` |
| Check | open `http://localhost:5105`; the page loads | same |

Screens (routes) and the calls they make; after login the client calls `GET /v1/me` and routes by `actor`: `no_tenant` to `/signup`, `tenant_member` to `/dashboard`, `operator` to `/operator/tenants`.

| Route | Roles | What it shows and does | Calls |
|-------|-------|------------------------|-------|
| `/signup` | signed-in user without tenant | Company name and country form; list of pending invitations with an Accept button | `POST /v1/signup`, `GET /v1/me`, `POST /v1/invitations/{id}/accept` |
| `/dashboard` | owner, billing_admin (agent sees only the ticket button) | Plan, usage bar (used of included), forecast, last 3 invoices, a "Record ticket" button that sends a usage event with a new UUID as `Idempotency-Key`, a plan selector (sends `If-Match` with the ETag of the last `GET /v1/subscription`); in week 3 this route is a placeholder that shows the tenant name from `GET /v1/tenant` and a link to `/members` | `GET /v1/dashboard`, `GET /v1/subscription` (its `ETag` header is the value sent as `If-Match`), `GET /v1/plans`, `POST /v1/usage`, `POST /v1/subscription/change` |
| `/invoices`, `/invoices/:id` | owner, billing_admin | Paged list; detail with lines, payments and a download link to the text export | `GET /v1/invoices`, `GET /v1/invoices/{id}`, `GET /v1/invoices/{id}/export.txt` |
| `/payment` | owner, billing_admin | Current token and a form to set a new one (a drop-down of the PayFake tokens of section 8.9) | `GET /v1/payment-method`, `PUT /v1/payment-method` |
| `/members` | owner | Members table with a Remove button; invitation form (e-mail, role); pending invitations | `GET /v1/tenant/members`, `DELETE /v1/tenant/members/{user_id}`, `POST /v1/tenant/invitations`, `GET /v1/tenant/invitations` |
| `/operator/tenants` | platform_operator | Tenant table with status filter, Suspend (asks for a reason) and Resume buttons | `GET /v1/operator/tenants`, `POST .../suspend`, `POST .../resume` |
| `/operator/audit` | platform_operator | Filter form (tenant id, action, from, to) and a paged table | `GET /v1/operator/audit` |

Client rules: tokens stay in memory only (React: `oidc-client-ts` with `userStore: new WebStorageStateStore({ store: new InMemoryWebStorage() })`; Angular: `OAuthService.setStorage` with an in-memory object implementing `OAuthStorage`); the client shows the `detail` of a problem response; it never sends `X-Tenant-Id`; the Keycloak settings are issuer `http://localhost:8185/realms/p05`, client id `p05-web`, redirect `http://localhost:5105/`, scope `openid profile email`.

### 5.8 Prove the environment works (smoke command) and clean up

Run from the repository root after you wrote the files above (Windows PowerShell; macOS and Linux use the same commands with `cp` and `python3`).

1. `Copy-Item .env.example .env` (macOS, Linux: `cp .env.example .env`). You see nothing.
2. `docker compose -p p05 up -d --wait`. The first run downloads the images (several minutes). You see `Container p05-db-1 Healthy` and `Container p05-keycloak-1 Healthy` (typical wording) and the command returns. Typical failure: `port is already allocated` means section 5.5.
3. `docker compose -p p05 exec db psql -U p05_admin -d p05 -c "select rolname, rolsuper, rolbypassrls from pg_roles where rolname like 'p05_%' order by 1"` prints four rows: `p05_admin | t | t`, `p05_app | f | f`, `p05_owner | f | f`, `p05_system | f | f`.
4. `curl.exe -s http://localhost:8185/realms/p05/.well-known/openid-configuration` (macOS, Linux `curl`) prints JSON that contains `"issuer":"http://localhost:8185/realms/p05"`.
5. `curl.exe -s -X POST http://localhost:8185/realms/p05/protocol/openid-connect/token -d "grant_type=password&client_id=p05-smoke&username=olivia&password=olivia-local-fake"` prints JSON that contains `"access_token":"eyJ`.
6. Clean up: `docker compose -p p05 down -v --remove-orphans`, then `docker ps -a --filter "name=p05"` and `docker volume ls --filter "name=p05"` print only their header lines.

`scripts/smoke.py` (you write it in week 8, run it as `python scripts/smoke.py`) implements the checklist of section 12.4 under the project name `p05-smoke`, prints one line `PASS <n> <name>` per step and `SMOKE PASS` at the end (exit code 0), or `FAIL <n> <name>: <reason>` and exit code 1; it always runs the cleanup of step 6, even after a failure.

### 5.9 Helper scripts and the test harness (you write them in week 1)

**`scripts/dev.py`** (Python 3.12 standard library only). `python scripts/dev.py start` (1) loads `.env`; (2) starts the processes named in `P05_PROCESSES` (default `api`; week 6 adds `payfake`) with the commands of section 5.2 for the `STACK` in `.env` (stack A uses the interpreter `api/.venv/Scripts/python.exe` on Windows and `api/.venv/bin/python` on macOS and Linux, for PayFake too), passing every `.env` variable in the environment, writing output to `.run/api.log`, `.run/worker.log`, `.run/payfake.log` and process ids to `.run/<name>.pid`; (3) waits up to 60 seconds until `GET http://127.0.0.1:8105/healthz` returns 200 (and `GET http://127.0.0.1:8106/healthz` when `payfake` is listed); (4) prints `started <names>`. `start <name> [<name> ...]` (names `api`, `worker`, `payfake`) starts only those processes and ignores `P05_PROCESSES`; the tests use it to restart PayFake and you use it to run the worker loop by hand (`start worker`). `stop [name]` stops one or all of them and prints `stopped <name>`. `status` prints one line per started process, `api up` or `api down`. `start-api --port <n> [--env KEY=VALUE ...]` starts one extra API process (name `api-<n>`) with `API_PORT=<n>` and the changed variables, waits for its `/healthz` and prints `started api-<n>`; the tests use it in weeks 3 and 4. `token <username>` prints an access token (password grant of client `p05-smoke`, password `<username>-local-fake`). `clock <ISO 8601 instant | reset>` sets or clears `dev_control.now_override` (it runs `docker compose -p <project> exec -T db psql -U p05_owner -d p05 -c ...`; the project is the environment variable `COMPOSE_PROJECT_NAME` when set, else `p05`; the local socket is trusted, as in `scripts/migrate.py`). `tick [--only STEP]` runs the stack's `worker tick --once` command (section 5.2) and prints its output. Stack A's start command contains `<API_PORT>` and `<PAYFAKE_PORT>`, which `dev.py` replaces; stacks B and C read `API_PORT` and `PAYFAKE_PORT` themselves.

**Test environment** (repository root):

1. `python -m venv tests/.venv`
2. Activate it: Windows `tests\.venv\Scripts\Activate.ps1` (if PowerShell says running scripts is disabled, run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` once and retry); macOS and Linux `source tests/.venv/bin/activate`. The prompt starts with `(.venv)`.
3. Create `tests/requirements.txt`:

```
pytest==8.3.5
httpx==0.28.1
psycopg[binary]==3.3.9
PyJWT[crypto]==2.15.1
openapi-spec-validator==0.9.0
```

4. `pip install -r tests/requirements.txt` (ends with `Successfully installed ...`).
5. Create `tests/pytest.ini`:

```
[pytest]
testpaths = .
markers =
    w1: week 1 acceptance tests
    w2: week 2 acceptance tests
    w3: week 3 acceptance tests
    w4: week 4 acceptance tests
    w5: week 5 acceptance tests
    w6: week 6 acceptance tests
    w7: week 7 acceptance tests
    isolation: the 20 attacks ISO-01 to ISO-20
    slow: tests that take more than 30 seconds
```

6. `tests/conftest.py` provides these fixtures (names are yours to keep; the behaviour is fixed): `env` (the parsed `.env`); `token(username)` (password grant at `http://localhost:8185/realms/p05/protocol/openid-connect/token` with client `p05-smoke`, cached until 30 seconds before expiry); `api(username)` (an `httpx` client with base URL `http://127.0.0.1:8105`, the bearer header and a 15-second timeout); `owner_db()` and `app_db()` and `system_db()` (psycopg connections as the three roles on `127.0.0.1:55432`); `set_clock(iso or None)` (updates `dev_control.now_override` as `p05_owner`); `reset_data()` (as `p05_owner`: `TRUNCATE tenant, app_user, webhook_event, audit_entry CASCADE`, then sets `dev_control` to `(1, null, null)`); `run_worker(only=None)` (runs `python scripts/dev.py tick [--only STEP]`, asserts exit code 0, returns the output); `world_tenants` (calls `reset_data()`, sets the clock to `2026-06-11T09:30:00Z`, then olivia signs up "Alpha Dental" in `DE` and tom signs up "Beta Clinic" in `FR`; returns the two tenant ids); and `world` (`world_tenants`, then olivia invites `ben@alpha.test` as `billing_admin` and `aisha@alpha.test` as `agent`, both accept; tom invites `tina@beta.test` as `agent`, she accepts). Every test that needs data uses `world` or `world_tenants` and so starts from a clean database. A session fixture fails the whole run with a clear message when `python scripts/dev.py status` reports a running `worker`. Tests that start an extra API (`start-api`) or stop PayFake restore the previous state in a `finally` block.

**`scripts/seed_load.py`:** section 12.5.

## 6. Architecture

### 6.1 Context and containers

**Diagram 1: system context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Dashed rounded boxes are people and external systems: Tenant staff, Platform operator, PayFake.
- The solid blue box is the system, "LumenDesk Billing platform"; the yellow box is the identity provider Keycloak.
- Arrows are labelled with the interaction: staff and operators use the platform (plain HTTP on loopback in this sprint); staff sign in through Keycloak (operators sign in the same way; that arrow is not drawn twice); the platform validates tokens against Keycloak and asks PayFake to charge, and PayFake calls back with signed webhooks (dashed arrow).

**Diagram 2: containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (same tools as above).

How to read it:
- Blue boxes are processes you write (Web client, Billing API, Billing worker, PayFake); green is Postgres (cylinder); yellow is Keycloak; arrows are labelled with the protocol; a dashed arrow is a callback; port numbers are in the box titles and match section 5.5.
- The Billing API connects to Postgres as `p05_app` (tenant requests) and as `p05_system` (the webhook route only, the second arrow); the Billing worker connects as `p05_system`.

**Diagram 4: local deployment.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio) (same tools).

How to read it:
- The big outer box is your machine; the inner "Docker project p05" box holds the two containers `db` and `keycloak` with their published ports; the other boxes are host processes started by `scripts/dev.py` (the worker only while you run `dev.py start worker`; tests normally call `dev.py tick`); the labels on arrows are the ports.

### 6.2 Components

| Component | Responsibility | Language |
|-----------|----------------|----------|
| Web client | Tenant screens and operator screens (section 5.7) | TypeScript |
| Billing API | Every `/v1` operation, token validation, rate limits, tenant context, the webhook receiver (section 9) | Your stack |
| Billing worker | The six steps of section 8.6 | Your stack, same code base as the API |
| PayFake | The payment provider simulator (section 8.9) | Your stack, own folder |
| Keycloak | Sign-in, tokens, realm `p05` | Docker image |
| Postgres | All data; RLS (section 7) | Docker image |
| Test harness | Black-box tests, load test, seed generator | Python |

### 6.3 Conventions that hold everywhere

- **Ids:** random UUID v4, lower-case, with hyphens. Postgres generates them with `gen_random_uuid()` unless the table says "no default".
- **JSON:** UTF-8, `snake_case` names, `Content-Type: application/json` for bodies (otherwise 415 `unsupported-media-type`), unknown request fields are rejected with 422, maximum request body 16 KiB (64 KiB for the webhook), bigger gives 413 `payload-too-large`.
- **Timestamps:** stored as `timestamptz`; written in responses as UTC with milliseconds and `Z`, for example `2026-06-11T09:30:00.000Z`; accepted as any ISO 8601 instant with an offset or `Z`.
- **Dates and periods:** `date` values as `YYYY-MM-DD`; a period in query strings as `YYYY-MM`.
- **Money:** integer minor units in fields named `*_minor`, next to a `currency` string (always `EUR`).
- **Time source:** every business time uses `app_now()` (decision D12); never the process clock. The one exception is the webhook timestamp check, which uses the wall clock.
- **Logging:** one JSON object per line on standard output with the fields `ts` (UTC ISO 8601), `level`, `msg`, `request_id`, `tenant_id` (or null), `user_id` (the `sub` or null), `method`, `path`, `status`, `duration_ms`. Never log a token, the `Authorization` header, a secret, or a webhook body.
- **Request id:** accept an inbound `X-Request-Id` only if it matches `^[A-Za-z0-9-]{8,64}$`, otherwise generate a UUID v4; return it in the `X-Request-Id` response header, in logs, in audit rows and in problem bodies.

**Sequence 1: one authenticated tenant request** (what "tenant context" means in code):

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Billing API
    participant K as Keycloak (JWKS)
    participant D as Postgres
    C->>A: GET /v1/invoices with Bearer token
    A->>A: request id, body limit, CORS
    A->>K: signing keys (cached 10 minutes)
    A->>A: validate signature, iss, aud, exp, typ
    A->>D: BEGIN (pool: p05_app)
    A->>D: set_config app.user_id, app.email, app.actor_kind (local)
    A->>D: select membership where user_id = sub
    A->>D: set_config app.tenant_id (local)
    A->>D: select invoices (RLS filters to the tenant)
    A->>D: COMMIT (settings reset)
    A-->>C: 200 JSON
```

## 7. Data model

Twenty tables in one Postgres 17 database `p05`, schema `public`. Conventions: every `id` is `uuid`, `PK`, default `gen_random_uuid()` unless stated; `created_at`, `updated_at` are `timestamptz NOT NULL DEFAULT app_now()`; money columns are `bigint`; **every foreign key is `ON DELETE RESTRICT`** (no operation deletes a parent row; the test reset script uses `TRUNCATE ... CASCADE` as `p05_owner`); text columns have a length `CHECK` as shown. "Scope" says whether the table is tenant data (RLS by `tenant_id`), identity data, global reference data or system-only.

**Diagram 3: data model, tenancy, plans and usage.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it: each box is a table (key columns only; the full list is in 7.2); lines are foreign keys labelled with the cardinality (`1..*` means one parent, many children; `0..1` means a parent that may have no child); blue boxes are RLS tables, grey boxes are global reference tables. `dev_control` and `schema_migration` are not drawn (no foreign keys). The `from_plan_id` and `to_plan_id` columns of `proration_item` and the three plan columns of `subscription` are all foreign keys to `plan`; `invitation.invited_by`, `invitation.accepted_by` and `usage_event.created_by` are foreign keys to `app_user`, and `proration_item.invoice_id` points to `invoice` (diagram 5); these edges are not drawn.

**Diagram 5: data model, billing and audit.** Open [diagrams/05-data-model-billing.drawio](diagrams/05-data-model-billing.drawio) (same tools).

How to read it: same notation; `tenant` and `subscription` are repeated as the anchors; yellow boxes are append-only or system-only tables (`ledger_entry`, `audit_entry`, `webhook_event`). Every RLS table here also has a `tenant_id` foreign key to `tenant` (and `webhook_event.tenant_id`, nullable, does too); those edges are not drawn, to keep the picture readable. `audit_entry` has no foreign keys on purpose (dashed "no FK" line).

### 7.1 Which tables are tenant data (and why)

| Scope | Tables | Why |
|-------|--------|-----|
| RLS by tenant (12) | `membership`, `invitation`, `subscription`, `usage_event`, `usage_rollup`, `idempotency_record`, `proration_item`, `invoice`, `invoice_line`, `payment`, `payment_method`, `ledger_entry` | They carry `tenant_id`; one tenant must never see another's rows |
| RLS, special rules (3) | `tenant` (by `id`), `app_user` (own row and same-tenant members), `audit_entry` (operators read; anyone inserts) | Identity and audit need their own rules (7.4) |
| Global reference | `plan`, `tax_rate`, `dev_control` | Same for every tenant; read-only for runtime roles |
| System only | `webhook_event` (global until matched to a payment), `schema_migration` | `p05_app` has no privilege on them; webhook events arrive before the tenant is known |

The 15 RLS tables of requirement R-02 are the first two rows.

### 7.2 Tables

**`tenant`** (scope: RLS by `id`)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| name | text | no | | length 1 to 100 |
| country | char(2) | no | | FK `tax_rate(country)` |
| currency | char(3) | no | `'EUR'` | `CHECK (currency = 'EUR')` |
| billing_email | text | no | | length 3 to 254 |
| status | text | no | `'active'` | `CHECK (status IN ('active','past_due','suspended'))` |
| suspension_reason | text | yes | | length 1 to 200; `CHECK ((status = 'suspended') = (suspension_reason IS NOT NULL))` |
| created_at, updated_at | timestamptz | no | `app_now()` | |

Indexes: `tenant_created_idx (created_at DESC, id DESC)` serves the unfiltered operator list; `tenant_status_created_idx (status, created_at DESC, id DESC)` serves the list filtered by status.

**`tax_rate`** (global): `country char(2)` PK; `rate_bps integer NOT NULL CHECK (rate_bps BETWEEN 0 AND 10000)` (basis points: 1900 = 19.00 percent).

**`plan`** (global)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| code | text | no | | `CHECK (code IN ('free','team','business'))` |
| version | integer | no | | `CHECK (version >= 1)`; `UNIQUE (code, version)` |
| name | text | no | | length 1 to 50 |
| flat_price_minor | bigint | no | | `CHECK (>= 0)` |
| included_units | bigint | no | | `CHECK (>= 0)`: included `ticket_created` per period |
| overage_unit_minor | bigint | no | | `CHECK (>= 0)`: price of one unit above the included units |
| currency | char(3) | no | `'EUR'` | `CHECK (currency = 'EUR')` |
| is_current | boolean | no | | exactly one current row per code: partial unique index `plan_current_key (code) WHERE is_current` |
| created_at | timestamptz | no | `app_now()` | |

Trigger `plan_immutable` (BEFORE UPDATE): raises `plan versions are immutable` if `code`, `version`, `name`, `flat_price_minor`, `included_units`, `overage_unit_minor` or `currency` changes; only `is_current` may change. A price change is a new row with `version + 1` and a switch of `is_current` in one transaction: first set the old row's `is_current` to false, then insert the new row with `is_current` true (the partial unique index is checked per statement, so the opposite order fails).

**`app_user`** (identity; RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | none | PK; equals the token `sub` |
| email | text | no | | lower case (`CHECK (email = lower(email))`), length 3 to 254 |
| display_name | text | no | | length 1 to 200; from the token claim `name`, else `preferred_username` |
| created_at, last_seen_at | timestamptz | no | `app_now()` | |

**`membership`** (RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| tenant_id | uuid | no | | FK `tenant(id)` |
| user_id | uuid | no | | FK `app_user(id)`; `UNIQUE (user_id)` (one tenant per user, D7) |
| role | text | no | | `CHECK (role IN ('owner','billing_admin','agent'))` |
| created_at | timestamptz | no | `app_now()` | |

Indexes: partial unique `membership_one_owner (tenant_id) WHERE role = 'owner'`; `membership_tenant_idx (tenant_id)` serves the member list.

**`invitation`** (RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| tenant_id | uuid | no | | FK `tenant(id)` |
| tenant_name | text | no | | copy of `tenant.name` at invitation time (length 1 to 100); lets `GET /v1/me` show the company without reading the `tenant` row, which the invitee may not see |
| email | text | no | | lower case, length 3 to 254 |
| role | text | no | | `CHECK (role IN ('billing_admin','agent'))` |
| invited_by | uuid | no | | FK `app_user(id)` |
| created_at | timestamptz | no | `app_now()` | |
| expires_at | timestamptz | no | | set by the API to `created_at + 7 days`; renewing an expired invitation (operation 7) sets `created_at` and `expires_at` again |
| accepted_at | timestamptz | yes | | |
| accepted_by | uuid | yes | | FK `app_user(id)` |

Indexes: partial unique `invitation_open_key (tenant_id, email) WHERE accepted_at IS NULL`; `invitation_email_open_idx (email) WHERE accepted_at IS NULL` serves the invitee's lookup in `GET /v1/me`.

**`subscription`** (RLS; one per tenant)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| tenant_id | uuid | no | | FK `tenant(id)`; `UNIQUE (tenant_id)` |
| plan_id | uuid | no | | FK `plan(id)`: the plan in force now |
| period_start_plan_id | uuid | no | | FK `plan(id)`: the plan in force at the start of the current period (used for the flat line) |
| pending_plan_id | uuid | yes | | FK `plan(id)`: the downgrade target applied at the next period start |
| current_period_start | timestamptz | no | | the 1st of a month 00:00:00Z |
| current_period_end | timestamptz | no | | `CHECK (current_period_end > current_period_start)`; the 1st of the next month |
| version | integer | no | 1 | `CHECK (version >= 1)`; incremented on every change; the ETag |
| created_at, updated_at | timestamptz | no | `app_now()` | |

Index: `subscription_period_end_idx (current_period_end)` serves the billing run query "subscriptions whose period ended".

**`usage_event`** (RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| tenant_id | uuid | no | | FK `tenant(id)` |
| metric | text | no | | `CHECK (metric = 'ticket_created')` |
| quantity | integer | no | | `CHECK (quantity BETWEEN 1 AND 1000)` |
| occurred_at | timestamptz | no | | |
| created_by | uuid | no | | FK `app_user(id)` |
| created_at | timestamptz | no | `app_now()` | |

Index: `usage_event_tenant_time_idx (tenant_id, occurred_at) INCLUDE (quantity)` serves the period sum used by the billing run, the summary and the dashboard as an index-only scan.

**`usage_rollup`** (RLS): `tenant_id` FK, `metric text` (as above), `day date` (UTC date of `occurred_at`), `quantity bigint NOT NULL CHECK (>= 0)`, `updated_at`; `PRIMARY KEY (tenant_id, metric, day)`. Written in the same transaction as the event (section 8.4); serves the daily series.

**`idempotency_record`** (RLS)

| Column | Type | Null | Rules |
|--------|------|------|-------|
| tenant_id | uuid | no | FK `tenant(id)`; part of the PK |
| key | text | no | part of the PK; `CHECK (key ~ '^[A-Za-z0-9_-]{8,64}$')` |
| endpoint | text | no | `'POST /v1/usage'` or `'POST /v1/subscription/change'` |
| request_hash | text | no | lower-case hex SHA-256 of `METHOD + " " + path + LF + raw body bytes` |
| response_status | smallint | yes | set in the same transaction; never null after commit |
| response_body | jsonb | yes | same |
| created_at | timestamptz | no | default `app_now()` |

Index: `idempotency_created_idx (created_at)` serves the purge of rows older than 24 hours.

**`proration_item`** (RLS)

| Column | Type | Null | Rules |
|--------|------|------|-------|
| id | uuid | no | PK |
| tenant_id | uuid | no | FK `tenant(id)` |
| subscription_id | uuid | no | FK `subscription(id)` |
| changed_at | timestamptz | no | the `app_now()` of the upgrade |
| from_plan_id, to_plan_id | uuid | no | FK `plan(id)` |
| days_remaining | integer | no | `CHECK (BETWEEN 1 AND 31)` |
| days_in_period | integer | no | `CHECK (BETWEEN 28 AND 31)` |
| credit_minor | bigint | no | `CHECK (<= 0)` |
| charge_minor | bigint | no | `CHECK (>= 0)` |
| invoice_id | uuid | yes | FK `invoice(id)`; set when billed |
| created_at | timestamptz | no | default `app_now()` |

Index: partial `proration_open_idx (subscription_id, changed_at) WHERE invoice_id IS NULL` serves the billing run.

**`invoice`** (RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| tenant_id | uuid | no | | FK `tenant(id)` |
| subscription_id | uuid | no | | FK `subscription(id)`; `UNIQUE (subscription_id, period_start)` is the billing run's duplicate guard |
| period_start, period_end | timestamptz | no | | the billed period |
| number | text | no | | `UNIQUE`; `INV-` + `YYYYMM` of `period_start` + `-` + first 8 hex characters of `id` in upper case |
| status | text | no | `'open'` | `CHECK (status IN ('open','paid','uncollectible'))` |
| subtotal_minor | bigint | no | | `CHECK (>= 0)` |
| tax_rate_bps | integer | no | | rate frozen at issue |
| tax_minor | bigint | no | | `CHECK (>= 0)` |
| total_minor | bigint | no | | `CHECK (total_minor = subtotal_minor + tax_minor)` |
| currency | char(3) | no | `'EUR'` | |
| issued_at | timestamptz | no | `app_now()` | |
| paid_at | timestamptz | yes | | `CHECK ((status = 'paid') = (paid_at IS NOT NULL))` |
| next_attempt_at | timestamptz | yes | | when the next payment attempt is due |
| attempt_count | integer | no | 0 | payment attempts created so far, 0 to 3 |
| created_at | timestamptz | no | `app_now()` | |

Indexes: `invoice_tenant_period_idx (tenant_id, period_start DESC, id DESC)` serves the list and the dashboard; partial `invoice_retry_idx (next_attempt_at) WHERE status = 'open' AND next_attempt_at IS NOT NULL` serves the `retries` step.

**`invoice_line`** (RLS)

| Column | Type | Null | Rules |
|--------|------|------|-------|
| id | uuid | no | PK |
| tenant_id | uuid | no | FK `tenant(id)` |
| invoice_id | uuid | no | FK `invoice(id)` |
| position | integer | no | `CHECK (>= 1)`; `UNIQUE (invoice_id, position)` (this index serves "lines of an invoice in order") |
| kind | text | no | `CHECK (kind IN ('flat','proration','usage','tax'))` |
| description | text | no | length 1 to 200 |
| quantity | bigint | no | |
| unit_amount_minor | bigint | no | |
| amount_minor | bigint | no | `CHECK (amount_minor = quantity * unit_amount_minor)`; negative only for proration credits |

**`payment`** (RLS)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK; sent to PayFake as the `Idempotency-Key` and as `metadata.payment_id` |
| tenant_id | uuid | no | | FK `tenant(id)` |
| invoice_id | uuid | no | | FK `invoice(id)` |
| attempt_no | integer | no | | `CHECK (BETWEEN 1 AND 3)`; `UNIQUE (invoice_id, attempt_no)` |
| status | text | no | `'created'` | `CHECK (status IN ('created','pending','succeeded','failed'))` |
| amount_minor | bigint | no | | `CHECK (> 0)` |
| provider_ref | text | yes | | PayFake payment id (`pay_` + 24 hex); partial unique index where not null |
| failure_code | text | yes | | one of `card_declined`, `invalid_token`, `no_payment_method`, `provider_unreachable`, `provider_rejected`, `provider_lost` |
| create_attempts | integer | no | 0 | calls made to PayFake to create this payment |
| created_at, updated_at | timestamptz | no | `app_now()` | |
| settled_at | timestamptz | yes | | when it became `succeeded` or `failed` |

Index: partial `payment_open_idx (status, updated_at) WHERE status IN ('created','pending')` serves the `dispatch` and `reconcile` steps.

**`payment_method`** (RLS): `tenant_id uuid` PK and FK `tenant(id)`; `token text NOT NULL CHECK (token ~ '^tok_[a-z_]{3,40}$')`; `updated_by uuid NOT NULL` FK `app_user(id)`; `updated_at timestamptz NOT NULL DEFAULT app_now()`. Never store a card number.

**`ledger_entry`** (RLS, append-only)

| Column | Type | Null | Rules |
|--------|------|------|-------|
| id | uuid | no | PK |
| tenant_id | uuid | no | FK `tenant(id)` |
| invoice_id | uuid | no | FK `invoice(id)`; index `ledger_invoice_idx (invoice_id)` serves the balance |
| payment_id | uuid | yes | FK `payment(id)`; required when `kind = 'payment_received'` |
| kind | text | no | `CHECK (kind IN ('invoice_issued','payment_received'))` |
| amount_minor | bigint | no | `invoice_issued` = `+total_minor` of the invoice; `payment_received` = minus the `amount_minor` of the payment |
| occurred_at | timestamptz | no | default `app_now()` |

Partial unique indexes: `ledger_payment_key (payment_id) WHERE kind = 'payment_received'` (exactly one entry per payment) and `ledger_issue_key (invoice_id) WHERE kind = 'invoice_issued'`. Invariant: the sum of an invoice's entries is its open balance; a paid invoice has balance 0.

**`webhook_event`** (system only)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| provider_event_id | text | no | | `UNIQUE`: `evt_` + 24 hex from PayFake (or `reconcile_<payment uuid>_<status>`) |
| event_type | text | no | | `CHECK (event_type IN ('payment.processing','payment.succeeded','payment.failed'))` |
| raw_body | bytea | no | | exactly the bytes received |
| signature_header | text | no | | stored for evidence (it contains no secret) |
| status | text | no | `'received'` | `CHECK (status IN ('received','processed','ignored','unmatched','conflict'))` |
| outcome | text | yes | | a short reason such as `payment_marked_succeeded`, `duplicate_terminal`, `stale_processing`, `unknown_payment`, `succeeded_after_failed` |
| tenant_id | uuid | yes | | FK `tenant(id)`; set when matched |
| payment_id | uuid | yes | | FK `payment(id)`; set when matched |
| received_at | timestamptz | no | `app_now()` | |
| processed_at | timestamptz | yes | | |

Index: partial `webhook_pending_idx (status, received_at) WHERE status IN ('received','unmatched')` serves the `webhooks` step.

**`audit_entry`** (RLS special, append-only)

| Column | Type | Null | Default | Rules |
|--------|------|------|---------|-------|
| id | uuid | no | `gen_random_uuid()` | PK |
| occurred_at | timestamptz | no | `app_now()` | |
| request_id | text | yes | | the request id of section 6.3 |
| actor_kind | text | no | | `CHECK (actor_kind IN ('user','operator','system','payfake','anonymous'))` |
| actor_user_id | uuid | yes | | no FK on purpose: audit rows outlive users |
| tenant_id | uuid | yes | | no FK on purpose; null for events without a tenant |
| action | text | no | | one of the catalogue of section 8.8 (`CHECK ... IN (...)` with those strings) |
| target_type | text | yes | | `tenant`, `user`, `invitation`, `subscription`, `invoice`, `payment`, `payment_method`, `webhook_event` |
| target_id | text | yes | | the id of the target as text |
| outcome | text | no | `'success'` | `CHECK (outcome IN ('success','denied'))` |
| details | jsonb | no | `'{}'` | context such as `{"reason":"non-payment"}`; never a secret or token |

Indexes (each serves one operator filter): `audit_tenant_idx (tenant_id, occurred_at DESC, id DESC)`, `audit_actor_idx (actor_user_id, occurred_at DESC, id DESC) WHERE actor_user_id IS NOT NULL`, `audit_action_idx (action, occurred_at DESC, id DESC)`, `audit_time_idx (occurred_at DESC, id DESC)`.
Trigger `audit_entry_immutable` (BEFORE UPDATE OR DELETE, row level): raises `audit_entry is append-only` for every role including the owner.

**`dev_control`** (global): `id smallint` PK with `CHECK (id = 1)`; `now_override timestamptz` null; `fault text` null with `CHECK (fault IS NULL OR fault IN ('signup_after_tenant'))`. One row `(1, NULL, NULL)`. Only `p05_owner` writes it (tests do).

**`schema_migration`** (system): `filename text` PK; `applied_at timestamptz NOT NULL DEFAULT now()`; created by `scripts/migrate.py`.

### 7.3 Database roles and privileges

**Diagram 6: database roles, privileges and RLS.** Open [diagrams/06-db-roles-rls.drawio](diagrams/06-db-roles-rls.drawio) (same tools as above).

How to read it: boxes on the left are the roles; boxes on the right are groups of tables; each arrow is labelled with what the role may do on that group; red marks the superuser that bypasses RLS, yellow the groups with special rules (append-only `audit_entry`, system-only tables), grey read-only reference data. `p05_owner` owns every table and is granted every privilege on it; its arrows are drawn to the groups where it matters.

| Role | Used by | Attributes | Can bypass RLS | Notes |
|------|---------|------------|----------------|-------|
| `p05_admin` | Compose bootstrap, backup and restore | superuser | yes | Never used by the API, worker or tests |
| `p05_owner` | `scripts/migrate.py`, `scripts/seed_load.py`, test setup and reset | `LOGIN NOSUPERUSER NOBYPASSRLS`; owns the database, the schema and every object | no (it has explicit allow-all policies, below) | Never used by the API or the worker |
| `p05_app` | Billing API request transactions | `LOGIN NOSUPERUSER NOBYPASSRLS` | no | The role of the 20 attacks |
| `p05_system` | Billing worker; the webhook route of the Billing API | `LOGIN NOSUPERUSER NOBYPASSRLS` | no, but its policies allow every row | Cross-tenant jobs and webhook matching |

Privileges (deny by default: `0003_grants_and_rls.sql` grants exactly these, nothing else; neither runtime role ever gets `TRUNCATE`, `REFERENCES`, `TRIGGER` or any privilege on `schema_migration`):

| Table | `p05_app` | `p05_system` |
|-------|-----------|--------------|
| tenant | SELECT, INSERT, UPDATE (name, billing_email, status, suspension_reason, updated_at) | SELECT, UPDATE (status, suspension_reason, updated_at) |
| tax_rate, plan, dev_control | SELECT | SELECT |
| app_user | SELECT, INSERT, UPDATE (email, display_name, last_seen_at) | SELECT |
| membership | SELECT, INSERT, DELETE | SELECT |
| invitation | SELECT, INSERT, UPDATE (accepted_at, accepted_by, role, invited_by, created_at, expires_at) | SELECT |
| subscription | SELECT, INSERT, UPDATE (plan_id, pending_plan_id, version, updated_at) | SELECT, UPDATE (plan_id, period_start_plan_id, pending_plan_id, current_period_start, current_period_end, version, updated_at) |
| usage_event | SELECT, INSERT | SELECT |
| usage_rollup | SELECT, INSERT, UPDATE (quantity, updated_at) | SELECT |
| idempotency_record | SELECT, INSERT, UPDATE (response_status, response_body) | SELECT, DELETE |
| proration_item | SELECT, INSERT | SELECT, UPDATE (invoice_id) |
| invoice | SELECT, UPDATE (next_attempt_at) | SELECT, INSERT, UPDATE (status, paid_at, next_attempt_at, attempt_count) |
| invoice_line | SELECT | SELECT, INSERT |
| payment | SELECT | SELECT, INSERT, UPDATE (status, provider_ref, failure_code, create_attempts, settled_at, updated_at) |
| payment_method | SELECT, INSERT, UPDATE (token, updated_by, updated_at) | SELECT |
| ledger_entry | SELECT | SELECT, INSERT |
| webhook_event | none | SELECT, INSERT, UPDATE (status, outcome, tenant_id, payment_id, processed_at) |
| audit_entry | SELECT, INSERT | INSERT |

The five helper functions of 7.4 are created with `REVOKE EXECUTE ... FROM PUBLIC` and `GRANT EXECUTE` to `p05_app` and `p05_system` only.

### 7.4 Row-level security

Every one of the 15 RLS tables gets `ALTER TABLE ... ENABLE ROW LEVEL SECURITY` and `ALTER TABLE ... FORCE ROW LEVEL SECURITY` (so even the owner is subject to policies). Helper functions (created in `0001_functions.sql`, `LANGUAGE sql`):

| Function | Returns | Definition |
|----------|---------|------------|
| `app_now()` | `timestamptz`, VOLATILE | `dev_control.now_override` when it is not null, else `clock_timestamp()` |
| `app_current_tenant()` | `uuid`, STABLE | the setting `app.tenant_id` as uuid; null when unset or empty |
| `app_current_user()` | `uuid`, STABLE | the setting `app.user_id` as uuid; null when unset or empty |
| `app_current_email()` | `text`, STABLE | the setting `app.email`; null when unset or empty |
| `app_actor_kind()` | `text`, STABLE | the setting `app.actor_kind` (`tenant`, `operator`); `'anonymous'` when unset or empty |

The settings are read with `current_setting(name, true)` (the second argument makes a missing setting return null instead of an error). A value that is not a uuid makes the cast fail with an error, which is the safe outcome (the request fails closed).

Abbreviations in the policy list: **T** = `tenant_id = app_current_tenant()`; **OP** = `app_actor_kind() = 'operator'`.

| Table | Policy | Command | Role | USING | WITH CHECK |
|-------|--------|---------|------|-------|------------|
| tenant | `tenant_read` | SELECT | `p05_app` | `id = app_current_tenant() OR OP` | |
| tenant | `tenant_insert` | INSERT | `p05_app` | | `id = app_current_tenant()` |
| tenant | `tenant_update` | UPDATE | `p05_app` | `id = app_current_tenant() OR OP` | `id = app_current_tenant() OR OP` |
| app_user | `user_read` | SELECT | `p05_app` | `id = app_current_user() OR id IN (SELECT user_id FROM membership WHERE tenant_id = app_current_tenant())` | |
| app_user | `user_insert` | INSERT | `p05_app` | | `id = app_current_user()` |
| app_user | `user_update` | UPDATE | `p05_app` | `id = app_current_user()` | `id = app_current_user()` |
| membership | `membership_read` | SELECT | `p05_app` | `T OR user_id = app_current_user()` | |
| membership | `membership_insert` | INSERT | `p05_app` | | `T` |
| membership | `membership_delete` | DELETE | `p05_app` | `T` | |
| invitation | `invitation_read` | SELECT | `p05_app` | `T OR (accepted_at IS NULL AND expires_at > app_now() AND email = app_current_email())` | |
| invitation | `invitation_insert` | INSERT | `p05_app` | | `T` |
| invitation | `invitation_update` | UPDATE | `p05_app` | `T OR (accepted_at IS NULL AND expires_at > app_now() AND email = app_current_email())` | `T` |
| subscription | `subscription_read` | SELECT | `p05_app` | `T OR OP` | |
| subscription | `subscription_insert` | INSERT | `p05_app` | | `T` |
| subscription | `subscription_update` | UPDATE | `p05_app` | `T` | `T` |
| audit_entry | `audit_read` | SELECT | `p05_app` | `OP` | |
| audit_entry | `audit_insert` | INSERT | `p05_app` | | `tenant_id IS NULL OR T OR OP` |
| usage_event, usage_rollup, idempotency_record, proration_item, invoice, invoice_line, payment, payment_method, ledger_entry | `<table>_tenant` | ALL | `p05_app` | `T` | `T` |
| all 15 tables | `<table>_system` | ALL | `p05_system` | `true` | `true` |
| all 15 tables | `<table>_owner` | ALL | `p05_owner` | `true` | `true` |

How the API uses it: the first statements of each request transaction set the settings with `set_config(name, value, true)` (the `true` means "local to this transaction"); at COMMIT or ROLLBACK they revert, so a pooled connection never carries a tenant to the next request. Sign-up sets `app.tenant_id` to the new tenant's id before inserting (the `tenant_insert` check then passes); invitation acceptance sets `app.tenant_id` from the visible invitation row; everything else sets it from the caller's membership row.

Result: `p05_app` with no setting sees zero rows in all 15 RLS tables; `plan`, `tax_rate` and `dev_control` are readable by everyone because they hold no tenant data.

### 7.5 Seed data (migration `0004_seed.sql`)

| Table | Rows |
|-------|------|
| tax_rate | (`DE`, 1900), (`FR`, 2000), (`NL`, 2100), (`IE`, 2300) |
| plan | `free` v1 "Free": flat 0, included 100, overage 0, current; `team` v1 "Team": flat 4900, included 1000, overage 8, current; `business` v1 "Business": flat 14900, included 5000, overage 5, current |
| dev_control | (1, null, null) |

No tenant, user or invoice rows are seeded: demo and test data are created through the API (section 12.5).

### 7.6 Migrations and the runner

| File (in `db/migrations`) | Content |
|---------------------------|---------|
| `0001_functions.sql` | table `dev_control` and the five functions of 7.4 |
| `0002_schema.sql` | the 18 other tables, constraints, indexes and the two triggers of 7.2 (create tables in this order: tax_rate, plan, tenant, app_user, membership, invitation, subscription, usage_event, usage_rollup, idempotency_record, invoice, proration_item, invoice_line, payment, payment_method, ledger_entry, webhook_event, audit_entry; `proration_item` references `invoice`, which is why `invoice` comes before it) |
| `0003_grants_and_rls.sql` | the grants of 7.3, `ENABLE` and `FORCE` row level security, every policy of 7.4 |
| `0004_seed.sql` | 7.5 |

`scripts/migrate.py` (run from the repository root as `python scripts/migrate.py`): (1) read `.env`; (2) run `docker compose -p p05 exec -T db psql -U p05_owner -d p05 -v ON_ERROR_STOP=1 -c "CREATE TABLE IF NOT EXISTS schema_migration (filename text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now())"` (inside the container the local socket is trusted, so no password is needed); (3) for every file of `db/migrations` in name order that is not in `schema_migration`, run `psql ... -v ON_ERROR_STOP=1 -1 -f /migrations/<file>` (`-1` wraps the file in one transaction) and then insert the file name; (4) print `applied <file>` for each, or `up to date` when there was nothing to do. A failing file stops the script with exit code 1 and leaves no partial change. Set the environment variable `COMPOSE_PROJECT_NAME` to use another project name (the smoke script sets `p05-smoke`).

## 8. Business rules

### 8.1 Money and rounding

All money is an integer number of euro cents (`bigint`). The only rounding function is **round half up on non-negative integers**: `round_half_up(n, d) = floor((2n + d) / (2d))`, integer division, with `n >= 0` and `d > 0`. A credit is computed on its magnitude and then negated. No floating point anywhere in money code or tests.

| Call | Exact value | Result |
|------|-------------|--------|
| `round_half_up(98000, 30)` | 3266.67 | 3267 |
| `round_half_up(298000, 30)` | 9933.33 | 9933 |
| `round_half_up(475000, 10000)` | 47.50 | 48 |
| `round_half_up(15000, 10000)` | 1.50 | 2 |
| `round_half_up(52500, 10000)` | 5.25 | 5 |
| `round_half_up(0, 30)` | 0 | 0 |

Tax: `tax_minor = round_half_up(subtotal_minor * tax_rate_bps, 10000)`. Example: subtotal 250 at 1900 bps is `475000 / 10000 = 47.5`, so tax 48 and total 298.

### 8.2 Proration (upgrade in the middle of a period)

Let `D` be the number of days of the UTC month of `current_period_start` (28 to 31), `m` the UTC day of the month of `changed_at` (1 to 31), and `remaining = D - m + 1` (the change day counts as a day on the new plan; whole days only).

- `credit_minor = -round_half_up(old_plan.flat_price_minor * remaining, D)`
- `charge_minor = round_half_up(new_plan.flat_price_minor * remaining, D)`
- The old plan is the plan in force now (`subscription.plan_id`), the new plan is the current version of the target code.

| Example | Change time (UTC) | D | m | remaining | Old to new | Credit | Charge |
|---------|-------------------|---|---|-----------|------------|--------|--------|
| P-1 | 2026-06-11 09:30 | 30 | 11 | 20 | Team (4900) to Business (14900) | -3267 | 9933 |
| P-2 | 2026-07-31 18:00 | 31 | 31 | 1 | Team (4900) to Business (14900) | -158 | 481 |
| P-3 | 2026-06-11 09:30 | 30 | 11 | 20 | Free (0) to Team (4900) | 0 | 3267 |

A downgrade writes no proration: `pending_plan_id` is set and the change happens when the next period starts (8.6 step `billing`).

### 8.3 Invoice computation (one function, used by the billing run and by the dashboard forecast)

Input: the subscription, the period `[start, end)`, `usage_sum` (sum of `usage_event.quantity` with `occurred_at` in the period), the unbilled `proration_item` rows of that subscription (ordered by `changed_at`), the tax rate in basis points. Steps, in this order, with `position` counting from 1:

1. **Flat line** (always written): kind `flat`, quantity 1, unit and amount = `flat_price_minor` of `subscription.period_start_plan_id`; description `<name> plan v<version> (<start date> to <end date minus one day>)`, for example `Team plan v1 (2026-06-01 to 2026-06-30)`.
2. **Proration lines**: for each item, a credit line (kind `proration`, quantity 1, unit = amount = `credit_minor`, description `Unused time on <from name> v<version> (<days_remaining> of <days_in_period> days)`) when `credit_minor` is not 0, then a charge line (description `Remaining time on <to name> v<version> (<days_remaining> of <days_in_period> days)`) when `charge_minor` is not 0.
3. **Usage line**: `overage = max(0, usage_sum - included_units)` of `subscription.plan_id`; kind `usage`, quantity `overage`, unit `overage_unit_minor`, amount `overage * overage_unit_minor`; written only when the amount is not 0; description `Overage ticket_created (<usage_sum> used, <included_units> included)`.
4. `subtotal_minor` = sum of the lines so far.
5. **Tax line**: written only when `subtotal_minor > 0` and the rate is above 0: kind `tax`, quantity 1, unit = amount = `tax_minor`; description `VAT <rate as percent with two decimals>%`, for example `VAT 19.00%`. Otherwise `tax_minor = 0` and no tax line.
6. `total_minor = subtotal_minor + tax_minor`.

**Invariants** (checked by AT-R08-2 and AT-R08-3): I1 the amounts of the non-tax lines add up to `subtotal_minor`; I2 the tax line amount equals `tax_minor` (or there is no tax line and `tax_minor = 0`); I3 `total_minor = subtotal_minor + tax_minor`; I4 every line has `amount = quantity * unit_amount`; I5 the ledger entries of an invoice add up to `total_minor` right after issue and to 0 after payment.

Worked examples (all periods are June 2026, 30 days):

| Ex | Tenant and plan history | Usage in period | Lines (kind, amount) | Subtotal | Tax | Total |
|----|-------------------------|-----------------|----------------------|----------|-----|-------|
| B-1 | Tenant A, DE (1900 bps), Team all period until the upgrade P-1 to Business | 1,200 | flat 4900; proration -3267; proration +9933 (no usage line: 1,200 is below Business included 5000) | 11,566 | 2198 | 13,764 |
| B-2 | Tenant B, FR (2000 bps), Team all period | 1,250 | flat 4900; usage 250 x 8 = 2000 | 6,900 | 1380 | 8,280 |
| B-3 | Tenant A, DE, Free all period | 130 | flat 0 (overage price 0 gives no usage line) | 0 | 0 (no tax line) | 0 |

B-1 tax: `11566 * 1900 = 21,975,400`; `round_half_up(21975400, 10000) = floor((43950800 + 10000) / 20000) = 2198`.

### 8.4 Usage ingestion and idempotency (the algorithm of `POST /v1/usage`)

Run inside the request transaction, in this order:

1. Validate the headers (`Idempotency-Key` present and valid, else 400) and the body (section 9.4).
2. `request_hash` = SHA-256 hex of `POST /v1/usage`, a line feed, then the raw body bytes.
3. Insert into `idempotency_record (tenant_id, key, endpoint, request_hash)` with `ON CONFLICT DO NOTHING`. If a row was inserted, continue. If not, read the stored row: a different `request_hash` gives 422 `idempotency-key-conflict`; the same hash returns the stored status and body with the extra header `Idempotent-Replayed: true` and stops. (Two parallel requests with one key: the second insert waits for the first transaction to finish, then takes the replay path; this is why no "in progress" state exists.)
4. `occurred_at` defaults to `app_now()`. Reject with 422 `usage-period-closed` when it is before `subscription.current_period_start`; reject with 422 `validation-error` when it is later than `app_now()` plus 5 minutes.
5. Insert the `usage_event`.
6. Add the quantity to `usage_rollup (tenant_id, metric, day)` with an upsert (`ON CONFLICT (tenant_id, metric, day) DO UPDATE SET quantity = usage_rollup.quantity + EXCLUDED.quantity`).
7. `period_total` = sum of quantities with `occurred_at` in `[current_period_start, current_period_end)`.
8. Build the 201 body, store `response_status` and `response_body` in the idempotency row, commit.

Any non-2xx response rolls the whole transaction back, including the idempotency row: failed attempts can be retried with the same key. Idempotency rows older than 24 hours are purged, so a key reused after 24 hours creates a new event.

### 8.5 Subscription change (the algorithm of `POST /v1/subscription/change`)

In this order: (1) `Idempotency-Key` present, else 400; (2) idempotency insert or replay exactly as in 8.4 (endpoint `POST /v1/subscription/change`); (3) `If-Match` present, else 428 `precondition-required`; its value must equal `"<subscription.version>"` (with the quotes), else 412 `precondition-failed`; (4) validate the body; the target is the `is_current` plan row of `plan_code`, unknown code gives 422; (5) if `app_now() >= current_period_end` give 409 `period-rollover-pending` (the worker has not rolled the period yet; retry after 5 seconds); (6) compare with the plan in force:

| Case | Rule | Effect | Audit action |
|------|------|--------|--------------|
| Target code equals the current plan code and `pending_plan_id` is null | 409 `plan-unchanged` | none | none |
| Target code equals the current plan code and a downgrade is pending | cancel it | `pending_plan_id = null`, `version + 1` | `subscription.downgrade_cancelled` |
| Target price above the plan in force (upgrade) | needs a row in `payment_method`, else 422 `payment-method-required` | insert `proration_item` (8.2); `plan_id` = target; `pending_plan_id = null`; `version + 1` | `subscription.upgraded` |
| Target price below the plan in force (downgrade) | no proration | `pending_plan_id` = target; `version + 1` | `subscription.downgrade_scheduled` |

Response 200 with the subscription (section 9.3), the new `ETag`, and `proration`: the item created (one element) for an upgrade, an empty list otherwise.

### 8.6 State machines and the worker

**Diagram 7: lifecycles of tenant, invoice and payment.** Open [diagrams/07-state-machines.drawio](diagrams/07-state-machines.drawio) (same tools as above).

How to read it: three groups (Tenant, Invoice, Payment); rounded boxes are states; solid arrows are allowed transitions labelled with the trigger (the two "suspend" arrows carry both triggers: an operator suspend from either state, or the third failed payment attempt); dashed arrows are rare paths (`created` to `succeeded` when the webhook arrives before the dispatch bookkeeping, `created` to `failed` for a dispatch failure); a state with no outgoing arrow is final. Every transition not drawn is forbidden.

| Machine | From | To | Trigger | Who | Side effects |
|---------|------|----|---------|-----|--------------|
| Tenant | (none) | `active` | sign-up | API | audit `tenant.signup` |
| Tenant | `active` | `past_due` | first payment failure of an invoice with attempts left | system | audit `tenant.past_due` |
| Tenant | `past_due` | `active` | a payment succeeds and the tenant has no other `open` invoice with `next_attempt_at` set | system | none |
| Tenant | `active`, `past_due` | `suspended` | operator suspend (with reason), or the third payment failure (reason `non_payment`) | operator or system | audit `tenant.suspended`; users get 403 `tenant-suspended` |
| Tenant | `suspended` | `active` | operator resume | operator | audit `tenant.resumed`; reason cleared; unpaid `uncollectible` invoices stay as they are |
| Invoice | (none) | `open` | billing run, total above 0 | system | ledger `invoice_issued`; payment attempt 1 created |
| Invoice | (none) | `paid` | billing run, total 0 | system | `paid_at = issued_at`; no payment, no ledger entry |
| Invoice | `open` | `paid` | payment succeeded | system | ledger `payment_received`; `next_attempt_at = null` |
| Invoice | `open` | `uncollectible` | third payment failure | system | `next_attempt_at = null` |
| Payment | (none) | `created` | billing run (attempt 1) or the `retries` step | system | `invoice.attempt_count + 1` |
| Payment | `created` | `pending` | PayFake answers 202, or a `payment.processing` event | worker, webhook | `provider_ref` stored |
| Payment | `created`, `pending` | `succeeded` | `payment.succeeded` event | webhook, reconcile | `settled_at` |
| Payment | `created`, `pending` | `failed` | `payment.failed` event, or a dispatch failure (`no_payment_method`, `provider_unreachable`, `provider_rejected`), or `provider_lost` | webhook, worker | `settled_at`, `failure_code`, the failure handler below |
| Tenant, Invoice, Payment | any other pair | | | | forbidden; a late event for a finished payment is recorded as `ignored` or `conflict` (8.7) |

A tenant that is `suspended` keeps its subscriptions unbilled: the billing run skips them and bills the missed periods one by one after the operator resumes the tenant.

**Failure handler** (one function, used by dispatch, webhooks and reconcile; runs in the caller's transaction). Input: the payment, a failure code. (1) Set the payment `failed` with the code and `settled_at = app_now()`; audit `payment.failed`. (2) If the invoice is not `open`, stop. (3) If `payment.attempt_no < 3`: `invoice.next_attempt_at = app_now() + 24 hours` when `attempt_no = 1`, else `+ 72 hours`; if the tenant is `active`, set it `past_due` (audit `tenant.past_due`). (4) Otherwise: invoice `uncollectible`, `next_attempt_at = null`, audit `invoice.uncollectible`; if the tenant is not already `suspended`, set it `suspended` with reason `non_payment` (audit `tenant.suspended`).

**Worker steps** (`worker tick --once` runs them in this order; every step is idempotent; each unit of work has its own transaction as `p05_system`):

| # | Step | What it does | `processed` counts |
|---|------|--------------|--------------------|
| 1 | `webhooks` | Processes stored events with status `received` and `received_at <= app_now() - 30 seconds`, and events with status `unmatched` and `received_at > app_now() - 1 hour`, oldest first, at most 100, with the processor of 8.7 | events handled |
| 2 | `billing` | Repeats until nothing is left: select up to 100 subscriptions with `current_period_end <= app_now()` whose tenant is `active` or `past_due`, ordered by `current_period_end, id`, with `FOR UPDATE SKIP LOCKED`; for each, one transaction: (a) compute the invoice (8.3) for `[current_period_start, current_period_end)`; (b) insert the invoice (status `paid` with `paid_at = issued_at` when the total is 0, else `open`), its lines, and set `proration_item.invoice_id`; (c) when the total is above 0: ledger entry `invoice_issued`, payment attempt 1 with status `created`, `attempt_count = 1`; (d) roll the period: `current_period_start = old end`, `current_period_end` = the 1st of the following month 00:00:00Z, `plan_id` = the pending plan if there is one else the `is_current` version of the current plan's code, `period_start_plan_id = plan_id`, `pending_plan_id = null`, `version + 1`; (e) audit `invoice.issued` and, when `plan_id` changed, `subscription.renewed`. A unique-violation on `(subscription_id, period_start)` rolls back that subscription only | invoices created |
| 3 | `dispatch` | For payments `created`, oldest first, at most 50: no payment method gives failure `no_payment_method`; otherwise `POST /payments` to PayFake (8.9) with a 5-second timeout: 202 sets `pending`, stores `provider_ref`, `create_attempts + 1`, audit `payment.attempted`; timeout, connection error or 5xx adds 1 to `create_attempts` and leaves it `created` (retried next tick), and the 5th such failure gives failure `provider_unreachable`; a 4xx gives failure `provider_rejected` | payments sent or failed |
| 4 | `retries` | For invoices `open` with `next_attempt_at <= app_now()` and `attempt_count < 3`, with `FOR UPDATE SKIP LOCKED`: insert payment attempt `attempt_count + 1` (status `created`, amount = `total_minor`), `attempt_count + 1`, `next_attempt_at = null` | attempts created |
| 5 | `reconcile` | For payments `pending` with `updated_at <= app_now() - 15 minutes`: `GET /payments/{provider_ref}` at PayFake; `succeeded` or `failed` builds a synthetic event with id `reconcile_<payment id>_<status>` (type `payment.succeeded` or `payment.failed`, signature header `reconcile`) and runs the processor; 404 runs the failure handler with `provider_lost`; still `pending` sets `updated_at = app_now()` | payments reconciled |
| 6 | `purge` | Deletes `idempotency_record` rows with `created_at <= app_now() - 24 hours` | rows deleted |

### 8.7 Webhook receiver and processor

**Receiver** (`POST /v1/webhooks/payfake`, anonymous, uses the `p05_system` pool). Steps:

1. Read the raw body bytes before any parsing; more than 64 KiB gives 413.
2. The header `PayFake-Signature` must look like `t=<unix seconds>,v1=<64 lower-case hex>`; missing or malformed gives 401 `invalid-signature`.
3. If the wall-clock Unix time differs from `t` by more than 300 seconds (older or newer), 401.
4. `expected = HMAC-SHA-256(PAYFAKE_WEBHOOK_SECRET, "<t>." + raw body)` as hex; compare with a constant-time function; a mismatch gives 401. On every 401 write audit `webhook.rejected` (actor kind `anonymous`, outcome `denied`, details `{"reason": "missing_header" | "bad_format" | "stale_timestamp" | "bad_signature"}`) and change nothing else; store no `webhook_event`.
5. Parse the JSON and validate it against the event schema of 8.9; invalid gives 400 `bad-request` with audit `webhook.rejected` reason `invalid_body`.
6. Transaction 1: insert the `webhook_event` with `ON CONFLICT (provider_event_id) DO NOTHING`. If nothing was inserted, answer 200 `{"status":"duplicate"}` and stop. Commit.
7. Transaction 2: run the processor below and update the event (`status`, `outcome`, `processed_at`). If it throws, roll back transaction 2, leave the event `received`, log the error and answer 200 `{"status":"stored"}`.
8. Answer 200 `{"status": "<processed|ignored|unmatched|conflict>"}`.

**Sequence 2: from invoice to paid** (the happy path of cases 1 and 2):

```mermaid
sequenceDiagram
    participant W as Billing worker
    participant D as Postgres
    participant P as PayFake
    participant A as Billing API
    W->>D: billing: invoice, lines, ledger invoice_issued, payment attempt 1 created
    W->>P: dispatch: POST /payments (Idempotency-Key = payment id)
    P-->>W: 202 pending
    W->>D: payment pending, provider_ref stored
    P->>A: webhook payment.processing (signed)
    P->>A: webhook payment.succeeded (signed)
    A->>A: verify signature and timestamp on the raw body
    A->>D: transaction 1: store event (unique event id)
    A->>D: transaction 2: payment succeeded, invoice paid, ledger payment_received
    A-->>P: 200 processed
```

**Processor.** Find the payment whose `id` equals `data.metadata.payment_id` and whose `invoice_id` and `tenant_id` equal the metadata values; none gives event status `unmatched`, outcome `unknown_payment`. Otherwise set the event's `tenant_id` and `payment_id`, lock the payment row `FOR UPDATE`, and check the amount: for `payment.succeeded` and `payment.failed`, when `data.amount` differs from the payment's `amount_minor` (or `data.currency` is not `EUR`) the event is `conflict` with outcome `amount_mismatch`, audit `webhook.conflict`, and nothing else changes. When the payment is `created` or `pending` and its `provider_ref` is null, every event type that changes the payment first stores `data.payment_id` in `provider_ref`. Then apply:

| Event type | Payment is `created` or `pending` | Payment is already final in the same way | Payment is final the other way |
|------------|-----------------------------------|-------------------------------------------|--------------------------------|
| `payment.processing` | `created` becomes `pending` (store `provider_ref`); `pending` stays; event `processed`, outcome `payment_marked_pending` | event `ignored`, outcome `stale_processing` | event `ignored`, outcome `stale_processing` |
| `payment.succeeded` | payment `succeeded`, `settled_at` set; invoice `open` becomes `paid` (`paid_at = app_now()`, `next_attempt_at = null`); ledger entry `payment_received` of `-amount_minor`; tenant `past_due` becomes `active` when it has no other `open` invoice with `next_attempt_at` set; audit `payment.succeeded` and `invoice.paid` (actor kind `payfake`); event `processed`, outcome `payment_marked_succeeded` | event `ignored`, outcome `duplicate_terminal` | payment was `failed`: event `conflict`, outcome `succeeded_after_failed`, audit `webhook.conflict`, nothing else changes |
| `payment.failed` | the failure handler of 8.6 with `data.failure_code`; event `processed`, outcome `payment_marked_failed` | event `ignored`, outcome `duplicate_terminal` | payment was `succeeded`: event `conflict`, outcome `failed_after_succeeded`, audit `webhook.conflict`, nothing else changes |

**The ten webhook cases** (AT-R09 and AT-R10 implement exactly these; copy the table into your README with the results):

| # | Case | HTTP and body | Event row | Money state | Audit |
|---|------|---------------|-----------|-------------|-------|
| 1 | Valid `payment.succeeded` for a pending payment | 200 `processed` | `processed` | payment succeeded, invoice paid, 1 ledger `payment_received` | `payment.succeeded`, `invoice.paid` |
| 2 | The same event id delivered again | 200 `duplicate` | no new row | unchanged | none |
| 3 | A second `payment.succeeded` with a new event id | 200 `ignored` | `ignored` `duplicate_terminal` | unchanged, still 1 ledger entry | none |
| 4 | `payment.processing` after `payment.succeeded` | 200 `ignored` | `ignored` `stale_processing` | unchanged | none |
| 5 | Reordered: `payment.succeeded` first, then `payment.processing` | 200 `processed`, then 200 `ignored` | `processed`, `ignored` | invoice paid once | as case 1 |
| 6 | `payment.failed` then `payment.succeeded` for one payment | 200 `processed`, then 200 `conflict` | `processed`, `conflict` | payment stays failed | `payment.failed`, `webhook.conflict` |
| 7 | Valid signature, unknown `payment_id` | 200 `unmatched` | `unmatched` `unknown_payment` | none | none |
| 8 | Wrong signature | 401 `invalid-signature` | none | none | `webhook.rejected` `bad_signature` |
| 9 | Timestamp 301 seconds old (valid HMAC) | 401 | none | none | `webhook.rejected` `stale_timestamp` |
| 10 | `payment.failed` for attempt 1 | 200 `processed` | `processed` `payment_marked_failed` | payment failed, invoice `open` with `next_attempt_at` = now + 24 h, tenant `past_due` | `payment.failed`, `tenant.past_due` |

### 8.8 Audit catalogue

One `audit_entry` per row below, written in the same transaction as the change by the process that makes the change. API actions carry the request id; worker actions carry `worker-` plus 8 random hex characters per tick.

| Action | Actor kind | Target type | When | `details` keys |
|--------|-----------|-------------|------|----------------|
| `tenant.signup` | user | tenant | sign-up | `country` |
| `tenant.updated` | user | tenant | `PATCH /v1/tenant` | `fields` (list of changed names) |
| `member.invited` | user | invitation | invitation created | `role` |
| `member.joined` | user | user | invitation accepted | `role`, `invitation_id` |
| `member.removed` | user | user | member removed | `role` |
| `subscription.upgraded` | user | subscription | upgrade | `from_plan`, `to_plan`, `credit_minor`, `charge_minor` |
| `subscription.downgrade_scheduled` | user | subscription | downgrade requested | `from_plan`, `to_plan` |
| `subscription.downgrade_cancelled` | user | subscription | pending downgrade cleared | `plan` |
| `subscription.renewed` | system | subscription | billing run changed the plan | `from_plan_id`, `to_plan_id` |
| `payment_method.updated` | user | payment_method | `PUT /v1/payment-method` | none |
| `invoice.issued` | system | invoice | billing run | `number`, `total_minor`, `status` |
| `payment.attempted` | system | payment | PayFake accepted the payment | `attempt_no`, `amount_minor` |
| `payment.succeeded` | payfake (system when reconciled) | payment | success processed | `attempt_no` |
| `payment.failed` | payfake (system for dispatch failures and reconcile) | payment | failure handled | `attempt_no`, `failure_code` |
| `invoice.paid` | payfake (system when reconciled) | invoice | invoice paid by a payment | `number` |
| `invoice.uncollectible` | system | invoice | third failure | `number` |
| `tenant.past_due` | system | tenant | first failure | `invoice_id` |
| `tenant.suspended` | operator or system | tenant | suspend, or third failure | `reason` |
| `tenant.resumed` | operator | tenant | resume | none |
| `access.denied` | user | tenant | `X-Tenant-Id` differs from the token's tenant; outcome `denied` | `reason` (`tenant_mismatch`), `header_tenant_id` |
| `webhook.rejected` | anonymous | webhook_event | receiver steps 2 to 5; outcome `denied` | `reason` |
| `webhook.conflict` | payfake | webhook_event | processor conflict | `outcome` |

### 8.9 PayFake contract

PayFake is a small HTTP service on `127.0.0.1:8106` that you write. It keeps everything in memory (a restart forgets all payments and pending webhooks; the `reconcile` step then reports `provider_lost`). Its errors are plain JSON `{"error": "<code>"}` (it imitates a third party, so it does not use problem details).

| Operation | Request | Success | Errors |
|-----------|---------|---------|--------|
| `GET /healthz` | none | 200 `{"status":"ok"}` | |
| `POST /payments` | Headers `X-PayFake-Key` (must equal `PAYFAKE_API_KEY`), `Idempotency-Key` (8 to 64 characters). Body: `amount` integer 1 to 100000000, `currency` `"EUR"`, `token` string matching `^tok_[a-z_]{3,40}$`, `metadata` object with `payment_id` (uuid), `invoice_id` (uuid), `tenant_id` (uuid), `attempt` (integer 1 to 3) | 202 `{"id":"pay_<24 hex>","status":"pending","amount":<n>,"currency":"EUR","created_at":"<ISO 8601 UTC>"}`; the same key with the same body returns the same 202 and id and schedules nothing new | 401 `unauthorized`; 400 `idempotency_key_required`; 422 `invalid_request` with `"fields": [...]`; 422 `idempotency_key_reused` (same key, different body) |
| `GET /payments/{id}` | header `X-PayFake-Key` | 200 `{"id", "status": "pending"\|"succeeded"\|"failed", "amount", "currency", "failure_code", "metadata", "created_at", "settled_at"}` | 401 `unauthorized`; 404 `not_found` |

**Outcome by token** (`t0` = the moment PayFake accepted the payment; the webhook types are `payment.processing` with `sequence` 1 and `payment.succeeded` or `payment.failed` with `sequence` 2):

| Token | Webhooks (type, delay after `t0`) | Final status |
|-------|-----------------------------------|--------------|
| `tok_succeed` | processing +0.5 s; succeeded +1 s | succeeded |
| `tok_decline` | processing +0.5 s; failed with `card_declined` +1 s | failed |
| `tok_fail_twice` | `metadata.attempt` 1 or 2: as `tok_decline`; attempt 3: as `tok_succeed` | by attempt |
| `tok_duplicate` | as `tok_succeed`; every webhook is delivered twice (same event id, the copy 1 s after the first) | succeeded |
| `tok_reorder` | succeeded +0.5 s; processing +2 s | succeeded |
| `tok_forged` | processing +0.5 s; a succeeded event signed with the key `wrong-secret` at +1 s; a correctly signed succeeded event with a new event id at +3 s | succeeded |
| `tok_slow` | processing +0.5 s; succeeded +20 s | succeeded |
| any other valid token | processing +0.5 s; failed with `invalid_token` +1 s | failed |

**Webhook delivery:** `POST` to `PAYFAKE_WEBHOOK_URL`, header `Content-Type: application/json`, header `PayFake-Signature: t=<unix seconds at send time>,v1=<lower-case hex of HMAC-SHA-256(PAYFAKE_WEBHOOK_SECRET, "<t>." + body)>`, 5-second timeout. Any 2xx counts as delivered. Anything else is retried after 1 s, 5 s and 25 s (three retries; each retry signs again with a new `t` and the same key as the first send (so the forged event of `tok_forged` stays forged), but sends the same body and event id), then dropped.

**Event body** (the receiver validates exactly this schema; `created` is wall-clock time; `failure_code` is null for processing and succeeded):

```json
{
  "id": "evt_3f9a1c7b0d2e4a65b8c19f03",
  "type": "payment.succeeded",
  "created": "2026-07-01T00:00:01.000Z",
  "sequence": 2,
  "data": {
    "payment_id": "pay_a1b2c3d4e5f60718293a4b5c",
    "status": "succeeded",
    "amount": 13764,
    "currency": "EUR",
    "failure_code": null,
    "metadata": { "payment_id": "6c0e7c52-1f0b-4a3e-9d57-2b1f6a7c4e10", "invoice_id": "0a9d3f61-77c2-4e58-8d0b-5e3a9c1b2f44", "tenant_id": "b7d4e2a8-3c51-4f90-a6e1-9d2c0f8b3a17", "attempt": 1 }
  }
}
```

Schema rules: `id` matches `^evt_[0-9a-f]{24}$` or `^reconcile_[0-9a-f-]{36}_(succeeded|failed)$`; `type` is one of the three types; `sequence` is 1 or 2; `data.status` is `pending`, `succeeded` or `failed`; `data.amount` is an integer; `data.currency` is `EUR`; the three metadata ids are UUIDs and `attempt` is 1 to 3.

## 9. API

Base path `/v1`. The contract is also a deliverable: `openapi/billing-api.yaml` (OpenAPI 3.1.1, 27 operations) and `openapi/payfake.yaml` (3 operations), both written from this section and checked with `openapi-spec-validator` (section 12.3).

### 9.1 Request pipeline (the order is part of the contract)

| Step | What happens | Failure |
|------|--------------|---------|
| 1 | Request id (section 6.3) | none |
| 2 | Body limits (16 KiB, webhook 64 KiB) and `Content-Type: application/json` on bodies | 413 `payload-too-large`, 415 `unsupported-media-type` |
| 3 | CORS (below) | preflight answered with 204 |
| 4 | Sign-up only: client-address rate limit | 429 `rate-limited` |
| 5 | Authentication: one `Authorization: Bearer <token>` header, token validation of section 10.1 | 401 `unauthenticated` with header `WWW-Authenticate: Bearer error="invalid_token"` |
| 6 | Open the transaction as `p05_app`; set `app.user_id`, `app.email` (only when `email_verified` is true, else empty), `app.actor_kind` (`operator` when the token has the realm role `platform_operator`, else `tenant`); for a tenant actor look up the caller's membership and set `app.tenant_id`, then read the tenant | none |
| 7 | If the header `X-Tenant-Id` is present and is not the caller's tenant id (including when the caller has no tenant, or the value is not a UUID): audit `access.denied` (committed in its own short transaction) | 403 `tenant-mismatch` |
| 8 | Tenant status `suspended` (every operation except `GET /v1/me` and `GET /healthz`) | 403 `tenant-suspended` |
| 9 | Actor and role check (matrix of section 10.2) | 403 `no-tenant`, `operator-not-allowed` or `forbidden-role` |
| 10 | Usage only: tenant rate limit | 429 `rate-limited` |
| 11 | Required headers, then body validation (unknown fields are errors), then the handler | 400, 412, 422, 428 and the codes of the operation |

`GET /healthz` and `POST /v1/webhooks/payfake` skip steps 5 to 10 (the webhook has its own signature steps, section 8.7). Routing (404 `not-found` for an unknown path, 405 `method-not-allowed` for a known path with another method) happens after step 5, so an anonymous caller learns nothing about the routes. Every response carries `X-Request-Id`, `X-Content-Type-Options: nosniff` and `Cache-Control: no-store`.

**CORS:** the only allowed origin is `WEB_ORIGIN`; methods `GET, POST, PUT, PATCH, DELETE, OPTIONS`; allowed request headers `Authorization, Content-Type, Idempotency-Key, If-Match, X-Request-Id`; exposed response headers `ETag, Retry-After, X-Request-Id, Idempotent-Replayed`; `Access-Control-Max-Age: 600`; no credentials (cookies are never used).

**Rate limits** (R-16): a token bucket per key held in memory. Sign-up: key = the TCP peer address (never `X-Forwarded-For`), capacity 20, refill 20 per minute. Usage: key = tenant id, capacity 100, refill 100 per second. An empty bucket gives 429 with `Retry-After` = the whole seconds until one token is available, rounded up (at least 1).

**Pagination:** query `limit` (integer 1 to 100, default 20; anything else gives 422) and `cursor`. The response is `{"items": [...], "next_cursor": "<string>" | null}`. The cursor is the base64url (no padding) text `<sort timestamp>|<uuid of the last item>`, where the timestamp is ISO 8601 UTC with six fractional digits (microseconds, for example `2026-06-11T09:30:00.123456Z`, so rows that differ by less than a millisecond keep their order); a cursor that does not decode to that shape gives 400 `invalid-cursor`. The next page starts strictly after the cursor in the list's sort order (keyset pagination). Sort orders: invoices `period_start DESC, id DESC`; members `created_at ASC, id ASC`; invitations `created_at DESC, id DESC`; operator tenants `created_at DESC, id DESC`; audit `occurred_at DESC, id DESC`.

### 9.2 Errors (RFC 9457)

Content type `application/problem+json`. Fields: `type` (`urn:p05:problem:<code>`), `title`, `status`, `detail` (one sentence for a human, never a stack trace, SQL or secret), `instance` (the request path), `request_id`, and for validation errors `errors`: a list of `{"field": "<name>", "message": "<text>"}`.

```json
{ "type": "urn:p05:problem:validation-error", "title": "Validation failed", "status": 422,
  "detail": "quantity must be between 1 and 1000", "instance": "/v1/usage",
  "request_id": "3f2c1d9e-7a41-4b52-9c0d-1e8f6a2b4c70",
  "errors": [ { "field": "quantity", "message": "must be between 1 and 1000" } ] }
```

| Code (`<code>`) | Status | Title | When |
|-----------------|--------|-------|------|
| `bad-request` | 400 | Bad request | Malformed JSON, or an invalid webhook body |
| `invalid-cursor` | 400 | Invalid cursor | The `cursor` query value is not valid |
| `idempotency-key-required` | 400 | Idempotency-Key required | Missing or malformed `Idempotency-Key` header |
| `unauthenticated` | 401 | Authentication required | Missing, malformed or invalid token |
| `invalid-signature` | 401 | Invalid signature | Webhook signature or timestamp check failed |
| `forbidden-role` | 403 | Forbidden | Role not allowed for the operation |
| `no-tenant` | 403 | No tenant | A signed-in user without membership called a tenant operation |
| `operator-not-allowed` | 403 | Operators cannot use tenant data | An operator called a tenant operation |
| `tenant-mismatch` | 403 | Tenant mismatch | `X-Tenant-Id` differs from the token's tenant |
| `tenant-suspended` | 403 | Tenant suspended | The tenant is suspended |
| `not-found` | 404 | Not found | Unknown route or an object the caller cannot see (another tenant's id gives this too) |
| `method-not-allowed` | 405 | Method not allowed | Known path, wrong method |
| `already-member` | 409 | Already a member | The caller already belongs to a tenant (sign-up, accept; also a concurrent second sign-up that hits `UNIQUE (user_id)` on `membership`), or the invited e-mail belongs to a member of the caller's tenant |
| `invitation-exists` | 409 | Invitation exists | An open invitation for this e-mail exists |
| `cannot-remove-owner` | 409 | Cannot remove the owner | Delete of the owner membership |
| `plan-unchanged` | 409 | Plan unchanged | Target equals the current plan |
| `period-rollover-pending` | 409 | Billing period rollover pending | The period ended and the worker has not rolled it yet |
| `invalid-transition` | 409 | Invalid transition | Suspend of a suspended tenant, resume of a tenant that is not suspended |
| `payload-too-large` | 413 | Payload too large | Body over the limit |
| `unsupported-media-type` | 415 | Unsupported media type | Body without `application/json` |
| `precondition-failed` | 412 | Precondition failed | `If-Match` does not equal the current ETag |
| `precondition-required` | 428 | Precondition required | `If-Match` missing |
| `validation-error` | 422 | Validation failed | Field rules, unknown fields, `tenant_id` or `id` in a body, bad query values |
| `idempotency-key-conflict` | 422 | Idempotency key reused | Same key, different request |
| `usage-period-closed` | 422 | Usage period closed | `occurred_at` before the current period start |
| `payment-method-required` | 422 | Payment method required | Upgrade without a payment method |
| `rate-limited` | 429 | Too many requests | Token bucket empty |
| `internal-error` | 500 | Internal error | Any unhandled exception (detail is the fixed text `Unexpected error`) |
| `service-unavailable` | 503 | Service unavailable | The database is unreachable |

### 9.3 Schemas

All timestamps follow section 6.3; "or null" marks a nullable field.

| Schema | Fields |
|--------|--------|
| Problem | `type`, `title`, `status` (integer), `detail`, `instance`, `request_id`, `errors` (list, validation only) |
| Tenant | `id` (uuid), `name`, `country`, `currency`, `billing_email`, `status`, `suspension_reason` (string or null), `created_at` |
| Plan | `code`, `version` (integer), `name`, `flat_price_minor`, `included_units`, `overage_unit_minor`, `currency` |
| Subscription | `id`, `plan` (Plan), `pending_plan` (Plan or null), `current_period_start`, `current_period_end`, `version` (integer, equal to the ETag value), `created_at` |
| Me | `user` (`id`, `email`, `display_name`), `actor` (`tenant_member`, `no_tenant` or `operator`), `role` (string or null), `tenant` (Tenant or null), `pending_invitations` (list of `id`, `tenant_name`, `role`, `expires_at`; empty unless the token has `email_verified: true`) |
| SignupResult | `tenant` (Tenant), `role` (`owner`), `subscription` (Subscription) |
| Member | `user_id`, `email`, `display_name`, `role`, `joined_at` |
| Invitation | `id`, `email`, `role`, `created_at`, `expires_at` |
| MembershipResult | `tenant` (Tenant), `role` |
| SubscriptionChange | `subscription` (Subscription), `proration` (list of `changed_at`, `days_remaining`, `days_in_period`, `credit_minor`, `charge_minor`) |
| PaymentMethod | `token`, `updated_at` |
| Usage | `id`, `metric`, `quantity`, `occurred_at`, `period_total`, `included_units`, `status` (`within_included` or `over_included`), `warning` (string or null) |
| UsageSummary | `period` (`YYYY-MM`), `metric`, `total`, `included_units`, `overage_units`, `daily` (list of `date`, `quantity`; only days with usage, ascending) |
| Dashboard | `tenant_status`, `plan` (Plan), `pending_plan` (Plan or null), `period_start`, `period_end`, `usage_total`, `included_units`, `overage_units`, `forecast` (`subtotal_minor`, `tax_rate_bps`, `tax_minor`, `total_minor`, `currency`), `latest_invoices` (up to 3 Invoice, newest first, without lines) |
| Invoice | `id`, `number`, `period_start`, `period_end`, `status`, `subtotal_minor`, `tax_rate_bps`, `tax_minor`, `total_minor`, `currency`, `issued_at`, `paid_at` (or null), `next_attempt_at` (or null); the detail form adds `lines` (list of InvoiceLine) and `payments` (list of InvoicePayment) |
| InvoiceLine | `position`, `kind`, `description`, `quantity`, `unit_amount_minor`, `amount_minor` |
| InvoicePayment | `attempt_no`, `status`, `failure_code` (or null), `amount_minor`, `created_at`, `settled_at` (or null) |
| OperatorTenant | `id`, `name`, `country`, `status`, `suspension_reason` (or null), `plan_code` (code of the plan in force), `created_at` |
| AuditEntry | `id`, `occurred_at`, `request_id` (or null), `actor_kind`, `actor_user_id` (or null), `tenant_id` (or null), `action`, `target_type` (or null), `target_id` (or null), `outcome`, `details` (object) |
| Page | `items` (list), `next_cursor` (string or null) |

The `warning` text of a usage response is `Included usage exceeded: <period_total> of <included_units> used this period.` when `status` is `over_included`, else null. Usage `status` is `over_included` when `period_total > included_units`.

### 9.4 Operations

"Global errors" apply to every operation after step 5: 401, 403 `tenant-mismatch`, 403 `tenant-suspended` (except where stated), 500, 503. Roles are checked by the matrix of section 10.2.

| # | Operation | Who | Request | Success | Errors besides the global ones |
|---|-----------|-----|---------|---------|--------------------------------|
| 1 | `GET /healthz` | anonymous | none | 200 `{"status":"ok","db":"ok"}` | 503 `service-unavailable` |
| 2 | `GET /v1/me` | any valid token | none; creates or updates the caller's `app_user` row (`email` lower-cased from the claim, `display_name` = claim `name`, else `preferred_username`, else the part of the e-mail before `@`, cut to 200 characters; `last_seen_at`); allowed for suspended tenants | 200 Me | |
| 3 | `POST /v1/signup` | signed-in user without tenant | body: `company_name` (string, trimmed, 1 to 100, required), `country` (`DE`, `FR`, `NL` or `IE`, required); creates or updates the caller's `app_user` row exactly as operation 2, in the same transaction; `tenant.billing_email` is the token's `email`, lower-cased | 201 SignupResult (R-01) | 403 `operator-not-allowed`; 409 `already-member`; 422; 429 |
| 4 | `GET /v1/tenant` | any member | none | 200 Tenant | 403 |
| 5 | `PATCH /v1/tenant` | owner, billing_admin | body with at least one of `name` (1 to 100), `billing_email` (valid address, at most 254) | 200 Tenant; audit `tenant.updated` | 403; 422 |
| 6 | `GET /v1/tenant/members` | owner | `limit`, `cursor` | 200 Page of Member | 400; 403; 422 |
| 7 | `POST /v1/tenant/invitations` | owner | body: `email` (valid, at most 254, stored lower case), `role` (`billing_admin` or `agent`); stores `tenant_name` from the tenant row; expiry = `app_now()` plus 7 days; when an open invitation for the e-mail exists and is already expired, it is renewed in place (new `role`, `invited_by`, `created_at`, `expires_at`) and returned with 201 | 201 Invitation; audit `member.invited` | 403; 409 `invitation-exists` (an open unexpired invitation exists), `already-member` (the e-mail belongs to a current member of this tenant); 422 (role `owner` is a validation error) |
| 8 | `GET /v1/tenant/invitations` | owner | `limit`, `cursor`; lists invitations not accepted and not expired | 200 Page of Invitation | 400; 403; 422 |
| 9 | `DELETE /v1/tenant/members/{user_id}` | owner | none | 204; audit `member.removed` | 403; 404; 409 `cannot-remove-owner` |
| 10 | `POST /v1/invitations/{id}/accept` | signed-in user without tenant | none; creates or updates the caller's `app_user` row exactly as operation 2; works only when the token has `email_verified: true` and the invitation is open, unexpired and addressed to the token's e-mail (in every other case the answer is 404, so a caller learns nothing about invitations that are not theirs) | 200 MembershipResult; audit `member.joined` | 403 `operator-not-allowed`; 404; 409 `already-member` |
| 11 | `GET /v1/plans` | any valid token | none | 200 `{"items": [Plan]}`: the `is_current` versions ordered by `flat_price_minor` ascending (not paged) | |
| 12 | `GET /v1/subscription` | owner, billing_admin | none | 200 Subscription with header `ETag: "<version>"` | 403 |
| 13 | `POST /v1/subscription/change` | owner, billing_admin | headers `Idempotency-Key`, `If-Match`; body `plan_code` (`free`, `team` or `business`) | 200 SubscriptionChange with the new `ETag` (rules 8.5) | 400 `idempotency-key-required`; 403; 409 `plan-unchanged`, `period-rollover-pending`; 412; 422 `validation-error`, `idempotency-key-conflict`, `payment-method-required`; 428 |
| 14 | `GET /v1/payment-method` | owner, billing_admin | none | 200 PaymentMethod | 403; 404 when none is set |
| 15 | `PUT /v1/payment-method` | owner, billing_admin | body `token` (`^tok_[a-z_]{3,40}$`); creates or replaces; when the tenant has `open` invoices with `next_attempt_at` set, set it to `app_now()` | 200 PaymentMethod; audit `payment_method.updated` | 403; 422 |
| 16 | `POST /v1/usage` | owner, billing_admin, agent | header `Idempotency-Key`; body `metric` (`ticket_created`, required), `quantity` (integer 1 to 1000, required), `occurred_at` (optional, default `app_now()`) | 201 Usage (rules 8.4) | 400; 403; 422 `validation-error`, `idempotency-key-conflict`, `usage-period-closed`; 429 |
| 17 | `GET /v1/usage/summary` | owner, billing_admin | query `period` (`YYYY-MM`, default the current period's month; must not be after the current period; earliest `2020-01`) | 200 UsageSummary (`included_units` from the plan in force now) | 403; 422 |
| 18 | `GET /v1/dashboard` | owner, billing_admin | none | 200 Dashboard (forecast = the function of 8.3 with the usage so far) | 403 |
| 19 | `GET /v1/invoices` | owner, billing_admin | `limit`, `cursor`, optional `status` (`open`, `paid`, `uncollectible`) | 200 Page of Invoice | 400; 403; 422 |
| 20 | `GET /v1/invoices/{id}` | owner, billing_admin | none | 200 Invoice with lines and payments | 403; 404 |
| 21 | `GET /v1/invoices/{id}/export.txt` | owner, billing_admin | none | 200 `text/plain; charset=utf-8`, format below | 403; 404 |
| 22 | `POST /v1/webhooks/payfake` | PayFake (signature, no token) | raw JSON body, header `PayFake-Signature` | 200 `{"status": "processed"\|"duplicate"\|"ignored"\|"unmatched"\|"conflict"\|"stored"}` (rules 8.7) | 400; 401 `invalid-signature`; 413 |
| 23 | `GET /v1/operator/tenants` | operator | `limit`, `cursor`, optional `status` | 200 Page of OperatorTenant | 400; 403; 422 |
| 24 | `GET /v1/operator/tenants/{id}` | operator | none | 200 OperatorTenant | 403; 404 |
| 25 | `POST /v1/operator/tenants/{id}/suspend` | operator | body `reason` (string 1 to 200, required) | 200 OperatorTenant; audit `tenant.suspended` | 403; 404; 409 `invalid-transition`; 422 |
| 26 | `POST /v1/operator/tenants/{id}/resume` | operator | no body | 200 OperatorTenant; audit `tenant.resumed` | 403; 404; 409 `invalid-transition` |
| 27 | `GET /v1/operator/audit` | operator | query `tenant_id` (uuid), `actor_user_id` (uuid), `action` (one catalogue string), `from` (inclusive instant), `to` (exclusive instant), `limit`, `cursor`; all optional and combined with AND | 200 Page of AuditEntry | 400; 403; 422 |

Operator operations 23 to 27 read and write `tenant`, `subscription` and `audit_entry` only (the OP policies of 7.4); they have no access to usage, invoices or payments.

**Invoice text export** (operation 21), UTF-8, line feed endings, one final line feed. Money is written `EUR <sign><whole>.<two digits>` from the minor units (`-3267` is `EUR -32.67`). Example for B-1 (invoice id starting `3f9a1c7b`):

```
Invoice INV-202606-3F9A1C7B
Tenant: Alpha Dental (DE)
Period: 2026-06-01 to 2026-06-30
Status: paid
1. Team plan v1 (2026-06-01 to 2026-06-30) | EUR 49.00
2. Unused time on Team v1 (20 of 30 days) | EUR -32.67
3. Remaining time on Business v1 (20 of 30 days) | EUR 99.33
Subtotal | EUR 115.66
VAT 19.00% | EUR 21.98
Total | EUR 137.64
```

Line rows use `<position>. <description> | <amount>` for kinds `flat`, `proration` and `usage`; the tax row is `<tax line description> | <amount>` and is omitted when there is no tax line; `Subtotal` and `Total` rows always appear.

## 10. Security and identity

**What is protected:** other tenants' data (the top risk), invoices and amounts, the webhook receiver (a forged webhook must not mark an invoice paid), operator powers, the audit log, secrets.

### 10.1 Identity model and token validation

Decision D8 and D7: one realm `p05`, one issuer, the tenant role in the database. The login flow is OIDC authorization code with PKCE (S256) for the web client (RFC 6749, RFC 7636); scripts and tests use the password grant of the client `p05-smoke` only.

| Claim | Required | Rule |
|-------|----------|------|
| `iss` | yes | equals `KEYCLOAK_ISSUER` exactly |
| `aud` | yes | contains `API_AUDIENCE` (`p05-api`) |
| `exp` | yes | not expired, checked against the wall clock (never `app_now()`), clock skew allowed 60 seconds; `nbf` is checked when present |
| `typ` | yes | `Bearer` (rejects ID and refresh tokens) |
| `azp` | yes | `p05-web` or `p05-smoke` |
| `sub` | yes | a UUID; becomes `app_user.id` |
| `email`, `email_verified`, `name`, `preferred_username` | `email`: yes, non-empty (a token without it gives 401, because `app_user.email` is mandatory) | `email_verified` must be `true` for an invitation to be visible or acceptable; `name` falls back to `preferred_username` for `display_name` (operation 2) |
| `realm_access.roles` | no | contains `platform_operator` for operators |

Signature: algorithm `RS256` only (reject `none`, HS256 and every other algorithm before looking at keys); the header `kid` must exist in the JWKS fetched from `KEYCLOAK_JWKS_URL`; cache the key set for 10 minutes; on an unknown `kid` fetch again, at most once per 60 seconds; reject tokens longer than 8 KiB. The validator is unit-tested with a locally generated key pair for the nine rejection cases of AT-R03-4.

Flows:

1. **Sign-up:** the visitor registers or signs in at Keycloak (registration is enabled), the client calls `GET /v1/me` (creates `app_user`; `actor` is `no_tenant`), then `POST /v1/signup`.
2. **Join:** the owner invites an e-mail (`POST /v1/tenant/invitations`); the invitee signs in with an account whose e-mail is verified, sees the invitation in `GET /v1/me`, and accepts it. Self-registered accounts have `email_verified: false` (no mail server), so they cannot accept invitations in this sprint; seeded accounts are verified.
3. **Operators:** `marta` has the realm role `platform_operator`; the API treats a token with that role as an operator only (never also as a tenant member).
4. **Several tenants:** not supported by design (decision D7); there is no tenant switcher.

Keycloak options compared (write them into ADR-4):

| Option | For | Against |
|--------|-----|---------|
| Realm per tenant | Strongest identity isolation, per-tenant policies | Many issuers and key sets to trust, provisioning and upgrades grow with the tenant count |
| One realm with Organizations | One issuer; organisations group members | Realm-wide settings are shared; the database still needs the tenant link |
| One realm, tenant in the database (chosen) | One issuer, one key set, nothing to provision per tenant, the claim cannot be forged because there is none | Role changes need a database write, not a Keycloak write |

### 10.2 Roles by operations

Cell values: **Y** allowed; otherwise the problem code returned. The columns are the caller's situation: "no tenant" is a signed-in user without membership.

| Operation | no tenant | agent | billing_admin | owner | operator |
|-----------|-----------|-------|---------------|-------|----------|
| `GET /healthz` | Y | Y | Y | Y | Y |
| `GET /v1/me`, `GET /v1/plans` | Y | Y | Y | Y | Y |
| `POST /v1/signup` | Y | `already-member` | `already-member` | `already-member` | `operator-not-allowed` |
| `POST /v1/invitations/{id}/accept` | Y | `already-member` | `already-member` | `already-member` | `operator-not-allowed` |
| `GET /v1/tenant` | `no-tenant` | Y | Y | Y | `operator-not-allowed` |
| `PATCH /v1/tenant` | `no-tenant` | `forbidden-role` | Y | Y | `operator-not-allowed` |
| members and invitations (operations 6 to 9) | `no-tenant` | `forbidden-role` | `forbidden-role` | Y | `operator-not-allowed` |
| subscription, payment method, usage summary, dashboard, invoices (operations 12 to 15, 17 to 21) | `no-tenant` | `forbidden-role` | Y | Y | `operator-not-allowed` |
| `POST /v1/usage` | `no-tenant` | Y | Y | Y | `operator-not-allowed` |
| operator operations 23 to 27 | `forbidden-role` | `forbidden-role` | `forbidden-role` | `forbidden-role` | Y |
| `POST /v1/webhooks/payfake` | needs a valid signature; a bearer token is ignored | | | | |

Order of checks when several fail: authentication, tenant mismatch, tenant suspended, then this matrix (section 9.1). AT-R14 generates its cases from this table.

### 10.3 OWASP API Security Top 10 (2023): your controls and evidence

Fill the "Evidence" column in your README with the test name or file for each row.

| Item | Where it bites here | Control (decided) | Evidence to show |
|------|---------------------|-------------------|------------------|
| API1 Broken Object Level Authorization | `/v1/invoices/{id}` with another tenant's id | RLS hides the row, the API answers 404 | ISO-03, ISO-04, ISO-08, ISO-09 |
| API2 Broken Authentication | Token mistakes | Section 10.1 validation; 5-minute tokens; operator MFA is an accepted risk (10.5) | AT-R03-4, ISO-12 to ISO-16 |
| API3 Broken Object Property Level Authorization | Mass assignment on `PATCH /v1/tenant` (status, id) | Explicit request models, unknown fields rejected with 422 | ISO-05, ISO-06, ISO-07 |
| API4 Unrestricted Resource Consumption | Usage flood, big bodies, huge pages | Rate limits (9.1), 16 KiB body limit, page size 100 | AT-R16-1, AT-R16-2, AT-R15-2 |
| API5 Broken Function Level Authorization | Agent calls billing; tenant calls operator routes | Matrix 10.2, deny by default | AT-R14-1 to AT-R14-3, ISO-10, ISO-11 |
| API6 Unrestricted Access to Sensitive Business Flows | Scripted sign-ups to farm the Free plan | Sign-up rate limit; one tenant per user; invitations need a verified e-mail | AT-R16-1, AT-R18-3 |
| API7 Server Side Request Forgery | The API calls only `PAYFAKE_URL` from configuration; no URL comes from a request | no user-supplied URL is ever fetched | code review note in the README |
| API8 Security Misconfiguration | The runtime role is a superuser or table owner and bypasses RLS | Roles of 7.3, `FORCE ROW LEVEL SECURITY`, CORS allow-list, `no-store` | AT-R02-1 to AT-R02-3 |
| API9 Improper Inventory Management | Old routes or the fault hook left on | Routes under `/v1`; the OpenAPI file lists all 27 operations; the fault hook only when `P05_ENV=dev`; the clock override can only be written by `p05_owner`, which no runtime process uses | `openapi-spec-validator` output; a README note showing the fault hook ignored when the API runs with `P05_ENV=prod` (set the fault, sign up, see 201) |
| API10 Unsafe Consumption of APIs | Trusting webhook content | Signature, 300-second window, schema validation, event-id de-duplication, amount check, state-machine rules (8.7) | AT-R09-1 to AT-R09-8, AT-R10-1 to AT-R10-7 |

### 10.4 Secrets

Webhook secret, PayFake key and database passwords are read from environment variables only (`.env` is ignored by git; `.env.example` holds fake local values). Tokens, secrets and webhook bodies never appear in logs or in `audit_entry.details`. Test: AT-N04-1.

### 10.5 Threats and accepted risks

| # | Threat | Mitigation | Verified by |
|---|--------|------------|-------------|
| T-1 | A query that forgets the tenant filter leaks another tenant's rows | RLS with `FORCE`; runtime roles cannot bypass | ISO-17 to ISO-19 |
| T-2 | A pooled connection keeps the previous tenant's setting | Transaction-local settings; reset test | ISO-20 |
| T-3 | A forged or replayed webhook marks an invoice paid | HMAC over the raw body, 300-second window, event-id uniqueness | AT-R09, AT-R10 |
| T-4 | Token confusion (`alg: none`, HS256 with the public key, wrong audience, ID token) | Algorithm, `aud`, `typ`, `azp` checks | ISO-13 to ISO-15, AT-R03-4 |
| T-5 | A client picks its tenant (header, body, path) | Tenant only from the token's membership | ISO-01, ISO-05 to ISO-07 |
| T-6 | Double charge on retry or parallel workers | Payment id as PayFake idempotency key; unique `(invoice_id, attempt_no)`; `SKIP LOCKED` | AT-R19-4, AT-R07-2 |
| T-7 | Audit tampering | No UPDATE or DELETE grants; the immutability trigger | AT-R12-2 |
| T-8 | Owner invites a second owner or removes the owner | Role `owner` not allowed in invitations; `cannot-remove-owner` | AT-R14-3, AT-R18-4 |
| T-9 | Rate limit bypass with a spoofed `X-Forwarded-For` | The header is ignored; the TCP peer address is used | AT-R16-1 |
| T-10 | An operator reads tenant data | OP policies cover only `tenant`, `subscription`, `audit_entry`; operator calls to tenant routes are 403 | AT-R13-1 |
| T-11 | Secrets in logs | No token or secret is ever logged | AT-N04-1 |

Accepted risks (write them in the README): operator multi-factor authentication is not configured locally; e-mail verification is off (so invitations need verified accounts, which are seeded); PayFake and the Billing API talk over plain HTTP on loopback; one API process, so the rate limiter is per process.

Postgres behaviours you must test, not assume: row security does not apply to superusers and roles with `BYPASSRLS`; it does not apply to the table owner unless `FORCE` is set; `TRUNCATE` and `REFERENCES` ignore it. Section 7.3 and attack ISO-17 to ISO-19 cover each.

## 11. Sprint plan

Eight weeks, 88 hours. Each week ends with a runnable exit check. Work in this order; no week uses something built in a later week (the one exception, the week-2 route stubs, is defined in week 2). Spend 1 hour of each week on the ADR named in its row. Commit at the end of every week with the message `week N done`.

| Week | Phase | Hours | Requirements done | ADR of the week |
|------|-------|-------|-------------------|-----------------|
| 1 | Walking skeleton: environment, schema, API skeleton, token validation, sign-up | 12 | R-01, R-15 (format), N-04, N-05 (columns) | none (write the README skeleton) |
| 2 | Isolation, roles, members and invitations | 12 | R-02, R-03, R-14, R-18, N-03 | ADR-1 isolation (draft), ADR-2 tenant context and pooling |
| 3 | Identity hardening, operator, audit, first web screens | 10 | R-03 (validator), R-12, R-13 | ADR-4 identity model |
| 4 | Plans, payment method, usage, idempotency, rate limits | 10 | R-04, R-05, R-16, R-19 (payment method), N-01 | none |
| 5 | Money: subscription change, proration, billing run, invoices | 12 | R-04 (rollover), R-05 (change), R-06, R-07, R-08, R-15 (pagination), N-02, N-05 (DST) | ADR-3 money and proration, ADR-6 billing trigger |
| 6 | PayFake, payment dispatch, webhooks | 12 | R-09, R-10, R-19 | ADR-5 webhook handling |
| 7 | Dunning, dashboard, remaining web screens, audit completeness | 10 | R-11, R-17, R-12 (completeness) | none |
| 8 | Hardening: measurements, backup and restore, OWASP table, smoke, final docs | 10 | all; N-01 to N-04 measured | finish all six ADRs |

Test totals per week (the `pytest tests -m wN` line must end with exactly this many `passed` and nothing failed, errored or skipped): week 1: 6; week 2: 33; week 3: 5; week 4: 10; week 5: 17; week 6: 19; week 7: 5; the whole suite `pytest tests` at the end of week 8: 95.

### Week 1: walking skeleton (12 hours)

Deliverables: repository, running Docker stack, 4 migrations, the API with `/healthz`, problem details, structured logs, token validation, `GET /v1/me`, `POST /v1/signup`, the test harness, `scripts/dev.py`, `scripts/migrate.py`.

Steps:

1. `mkdir p05`, `cd p05`, `git init -b main` (PowerShell, macOS and Linux). You see `Initialized empty Git repository`.
2. Create `.gitignore`, `.gitattributes`, `.env.example` (section 5.3) and copy `.env.example` to `.env`.
3. Create the folders `db/init`, `db/migrations`, `keycloak`; create `compose.yaml`, `db/init/00-roles.sh` and `keycloak/realm-p05.json` (section 5.6).
4. Run the environment check, steps 2 to 5 of section 5.8. Expected results are listed there.
5. Write the four migrations (section 7) and `scripts/migrate.py` (7.6). Run `python scripts/migrate.py`: it prints `applied 0001_functions.sql`, `applied 0002_schema.sql`, `applied 0003_grants_and_rls.sql`, `applied 0004_seed.sql`. Check: `docker compose -p p05 exec db psql -U p05_owner -d p05 -c "select count(*) from pg_tables where schemaname = 'public'"` prints 20; the same command with `select count(*) from pg_policies` prints 56; with `select count(*) from pg_class where relkind = 'r' and relrowsecurity and relforcerowsecurity` prints 15; and `docker compose -p p05 exec db psql -U p05_app -d p05 -c "select count(*) from invoice"` prints 0.
6. Scaffold the API for your stack (section 5.2). Implement, in this order: reading the environment variables (5.4); JSON logging (6.3); request id; the problem-details writer with the codes `bad-request`, `unauthenticated`, `not-found`, `method-not-allowed`, `payload-too-large`, `unsupported-media-type`, `validation-error`, `internal-error`; the body limit; `GET /healthz`; two connection pools (`p05_app`, `p05_system`); a helper that opens a transaction and runs `set_config` calls (section 7.4).
7. Implement token validation (section 10.1, every rule) and `GET /v1/me` (operation 2).
8. Implement `POST /v1/signup` (operation 3, requirement R-01) including the `dev_control.fault = 'signup_after_tenant'` hook, active only when `P05_ENV=dev`: after inserting the tenant row, raise an error (the response is 500 `internal-error`).
9. Write `scripts/dev.py` (section 5.9; the `start-api` command is first used in week 3 and `tick` needs the worker of week 5, so test them then; `start`, `stop`, `status`, `token` and `clock` work now) and create the test environment (section 5.9 steps 1 to 6).
10. Write the six tests of this week (section 12.1: AT-R01-1, AT-R01-2, AT-R01-3, AT-R15-1, AT-N04-1, AT-N05-1), each with the marker `w1`.
11. `python scripts/dev.py start`, then from the repository root with the tests environment active: `pytest tests -m w1`.

Exit criteria: the step 5 checks print 20, 56, 15 and 0; `python scripts/dev.py status` prints `api up` (the worker and PayFake are not started yet because `P05_PROCESSES=api` in `.env.example`); `pytest tests -m w1` ends with `6 passed`.

### Week 2: isolation, roles, members, invitations (12 hours)

Deliverables: membership resolution in the pipeline, role matrix enforcement, operations 4 to 10, the `X-Tenant-Id` rule with its audit entry, the attack suite, ADR-1 draft and ADR-2.

Steps:

1. Implement pipeline steps 6 to 9 of section 9.1 (membership lookup, tenant status, `X-Tenant-Id`, role matrix) for every operation of section 9.4, not only the ones built so far: register all 27 routes now. An operation that is not built yet runs steps 1 to 9 and then answers 501 with the problem code `not-implemented`. This is a scaffold: every stub is replaced by its real operation in weeks 3 to 7, `not-implemented` is not part of the final contract (it is not in section 9.2 or the OpenAPI file), and the week-7 check finds none left. The audit entry of step 7 is written in its own short transaction so it survives the 403.
2. Implement operations 4 to 10 and their audit entries (section 8.8): `GET` and `PATCH /v1/tenant`, members, invitations, accept, remove.
3. Create `tests/test_isolation.py` with the 20 attacks of section 12.2 as one parametrized test (ids `ISO-01` to `ISO-20`, markers `isolation` and `w2`) and the other week-2 tests of section 12.1.
4. Run each SQL attack by hand once in `psql` as `p05_app` to see the behaviour: `docker compose -p p05 exec db psql -U p05_app -d p05 -c "select count(*) from invoice"` prints 0.
5. Write ADR-2 (tenant context and pooling: the settings, `set_config(..., true)`, the reset test ISO-20) and draft ADR-1 (options table of section 16, the decision D1).
6. Run `pytest tests -m w2` and `pytest tests -m isolation --durations=0`.

Exit criteria: `pytest tests -m w2` ends with `33 passed`; `pytest tests -m isolation` ends with `20 passed` in under 30 seconds (N-03).

### Week 3: identity hardening, operator, audit, first web screens (10 hours)

Deliverables: the token probe test, operator operations 23 to 27, suspend and resume behaviour, the audit endpoint, web login, sign-up screen and members screen, ADR-4.

Steps:

1. Extend `scripts/dev.py` with `start-api` (section 5.9). Create `tests/jwks_server.py`: a small HTTP server on `127.0.0.1:8199` that serves `/jwks.json` containing the public part of a freshly generated RSA test key (generated with `cryptography` through PyJWT).
2. Write AT-R03-4: start a second API with `python scripts/dev.py start-api --port 8195 --env KEYCLOAK_JWKS_URL=http://127.0.0.1:8199/jwks.json`; mint tokens with the test key; call `GET http://127.0.0.1:8195/v1/me`; stop the extra API (`dev.py stop api-8195`).
3. Implement operations 23 to 27 and the suspended-tenant behaviour (pipeline step 8).
4. Write the five tests of week 3 (AT-R03-4, AT-R12-1, AT-R12-2, AT-R12-3, AT-R13-1), each with the marker `w3`.
5. Web client: scaffold it (section 5.7), add OIDC login with PKCE, the `/signup` screen (company form and invitation list), the placeholder `/dashboard` (tenant name from `GET /v1/tenant` and a link to `/members`) and the `/members` screen.
6. Write ADR-4 (identity model: options table of section 10.1, decision D7 and D8).

Exit criteria: `pytest tests -m w3` ends with `5 passed`. Browser check: `npm run dev -- --host 127.0.0.1 --port 5105` in `web` (the API is running), open `http://localhost:5105`, sign in as `nina` (password `nina-local-fake`) on the Keycloak page, you land on `/signup`; enter "Gamma Shop" and `IE`, press the submit button, you land on `/dashboard` and see the heading "Gamma Shop" and the link to `/members`.

### Week 4: plans, payment method, usage, idempotency, rate limits (10 hours)

Deliverables: operations 11, 12, 14, 15, 16, 17; the idempotency mechanism; rollups; the two token buckets; the load test; the web dashboard with a "Record ticket" button.

Steps:

1. Implement `GET /v1/plans`, `GET /v1/subscription` (operation 12, with the `ETag` header) and the payment-method operations (14, 15).
2. Implement the idempotency mechanism once (section 8.4 steps 2 and 3) as a reusable function, then `POST /v1/usage` (operation 16) and `GET /v1/usage/summary` (operation 17).
3. Implement the token buckets (section 9.1) and the 429 responses; the sign-up bucket reads `RATE_SIGNUP_PER_MINUTE` (default 20).
4. Write `tests/loadtest.py` (section 12.3) and the ten week-4 tests.
5. Run the load test, write the numbers into `docs/measurements.md` (machine, date, p50, p95, errors).
6. Web: the dashboard route with the plan, a usage bar and the "Record ticket" button.

Exit criteria: `pytest tests -m w4` ends with `10 passed` (includes the 60-second load test); `docs/measurements.md` contains the N-01 result.

### Week 5: money (12 hours)

Deliverables: the money module (8.1 to 8.3), operations 13 and 19 to 21, the worker with the `billing` and `purge` steps, `scripts/seed_load.py`, the random-invoice oracle test, ADR-3 and ADR-6.

Steps:

1. Write the money module with the unit cases of section 8.1 and 8.2 (table values) as pure functions; run them before anything else.
2. Implement `POST /v1/subscription/change` (operation 13, algorithm 8.5).
3. Implement the invoice computation (8.3) as ONE function that takes plain values and returns lines and totals (the dashboard of week 7 reuses it).
4. Implement the worker: the command line (section 5.2), the loop, and all six steps of 8.6 as stubs that print `step=<name> processed=0 elapsed_ms=0`. Fill in `billing` and `purge` now; `dispatch`, `webhooks` and `reconcile` follow in week 6, `retries` in week 7. Check the loop by hand once: `python scripts/dev.py start worker`, wait 12 seconds, `python scripts/dev.py status` prints a line `worker up`, the file `.run/worker.log` contains at least two groups of `step=... processed=0 elapsed_ms=...` lines, then `python scripts/dev.py stop worker` prints `stopped worker`. Leave `P05_PROCESSES=api` unchanged: the tests drive the worker with `dev.py tick`.
5. Implement operations 19 to 21 (invoices, detail, text export) with the pagination of section 9.1.
6. Write `scripts/seed_load.py` (12.5), the oracle (12.5) and the 17 week-5 tests (this includes AT-R13-2, which needs the billing step).
7. Run N-02 (12.3) and write the result into `docs/measurements.md`.
8. Write ADR-3 and ADR-6.

Exit criteria: `pytest tests -m w5` ends with `17 passed`; the N-02 line in `docs/measurements.md` shows a time under 60 seconds.

### Week 6: PayFake, dispatch, webhooks (12 hours)

Deliverables: PayFake, the `dispatch`, `webhooks` and `reconcile` steps, the receiver and processor, the ledger writes, the failure handler (used by dispatch), ADR-5.

Steps:

1. Write PayFake (section 8.9) in the `payfake` folder; check it by hand with `curl`: `curl.exe -s -X POST http://127.0.0.1:8106/payments -H "X-PayFake-Key: pf_key_local_only" -H "Idempotency-Key: demo-key-0001" -H "Content-Type: application/json" -d "{\"amount\":100,\"currency\":\"EUR\",\"token\":\"tok_succeed\",\"metadata\":{\"payment_id\":\"6c0e7c52-1f0b-4a3e-9d57-2b1f6a7c4e10\",\"invoice_id\":\"0a9d3f61-77c2-4e58-8d0b-5e3a9c1b2f44\",\"tenant_id\":\"b7d4e2a8-3c51-4f90-a6e1-9d2c0f8b3a17\",\"attempt\":1}}"` prints a 202 body with `"status":"pending"` (macOS and Linux: single quotes around the JSON instead of escaped double quotes); run it a second time: the same `id` comes back.
2. Implement the receiver (8.7 steps 1 to 8) and the processor, the failure handler (8.6) and the ledger entries.
3. Implement the worker steps `dispatch`, `webhooks`, `reconcile` (8.6). In `.env` change `P05_PROCESSES=api` to `P05_PROCESSES=api,payfake`, then `python scripts/dev.py stop` and `python scripts/dev.py start`; `python scripts/dev.py status` prints `api up` and `payfake up`.
4. Write the 19 week-6 tests; create the README table of the ten cases of 8.7 with the observed results.
5. Write ADR-5.

Exit criteria: `pytest tests -m w6` ends with `19 passed`; the README table has ten rows with the observed HTTP status and final state.

### Week 7: dunning, dashboard, web screens, audit completeness (10 hours)

Deliverables: the `retries` step, operation 18, the remaining web screens, every audit action of 8.8 present.

Steps:

1. Implement the `retries` step (8.6) and the payment-method side effect (operation 15).
2. Implement `GET /v1/dashboard` (operation 18), reusing the invoice function of week 5 with the usage so far.
3. Web: `/invoices`, `/invoices/:id`, `/payment`, the plan selector on `/dashboard`, `/operator/tenants`, `/operator/audit` (section 5.7).
4. Add the five week-7 tests.
5. Walk through every action of section 8.8 and confirm each is covered by a test assertion. Search the code base for `not-implemented`: no week-2 stub may remain.

Exit criteria: `pytest tests -m w7` ends with `5 passed`; in the browser, as `marta`, `/operator/tenants` lists tenants and Suspend works.

### Week 8: hardening and demo (10 hours)

Deliverables: all measurements, backup and restore proof, OWASP table with evidence, `scripts/smoke.py`, the two OpenAPI files, six final ADRs, README, demo rehearsal.

Steps:

1. Run `pytest tests` (all 95 tests). Fix every failure.
2. Repeat N-01 and N-02 on a clean database (12.3) and update `docs/measurements.md`; add the ADR-1 measurement (12.3).
3. Backup and restore (12.4, "Backup and restore" steps); record the row counts.
4. Fill the OWASP table of section 10.3 in the README with the evidence column.
5. Write `openapi/billing-api.yaml` (27 operations) and `openapi/payfake.yaml` (3 operations) and validate both (12.3).
6. Write `scripts/smoke.py` (section 12.4) and run it.
7. Finish the six ADRs (section 16), the README (section 16) and the as-built notes.
8. Rehearse the demo script (12.4) once, with a timer.

Exit criteria: `pytest tests` ends with `95 passed`; `python scripts/smoke.py` ends with `SMOKE PASS`; both `openapi-spec-validator` runs print `OK`; `docker ps -a --filter "name=p05"` prints only the header line after cleanup.

## 12. Verification

### 12.1 Acceptance tests

Conventions: "the world" is the fixture `world` of section 5.9 (tenant A "Alpha Dental" in `DE` with olivia owner, ben billing_admin, aisha agent; tenant B "Beta Clinic" in `FR` with tom owner, tina agent; both on Free; clock `2026-06-11T09:30:00Z`); `world_tenants` is the same without the invitations. "Setup SQL" means the test uses `p05_owner`. "Run billing" means `python scripts/dev.py tick --only billing` (section 5.9); "run dispatch", "run retries", "run webhooks" and "run reconcile" are the same with the other step name. "Signed in" means the user's token is used. Each row is one pytest test named after its id (`test_AT_R01_1`); ISO tests are in 12.2. Week = the week whose marker it carries. **P** in the webhook tests (AT-R09, AT-R10) is a payment prepared by setup SQL for tenant A: an invoice `INV` (June 2026, subtotal 4900, tax 931, total 5831, status `open`) with its subscription and a payment attempt 1 of 5831 in the state the row names (`pending` rows carry `provider_ref` `pay_0123456789abcdef01234567`, `created` rows have none); the test builds the event body from P (`metadata.payment_id`, `invoice_id`, `tenant_id`, `attempt` 1, `data.amount` 5831) and signs it with `PAYFAKE_WEBHOOK_SECRET` as in 8.9.

| Id | Week | Given | When | Then |
|----|------|-------|------|------|
| AT-R01-1 | 1 | Clean database, clock `2026-06-11T09:30:00Z`, nina signed in | `POST /v1/signup {"company_name":"Gamma Shop","country":"IE"}` | 201; database: 1 tenant (`active`, `EUR`, `billing_email` `nina@gamma.test`), 1 membership (`owner`, nina), 1 subscription (`free` v1, period `2026-06-01T00:00:00Z` to `2026-07-01T00:00:00Z`), 1 audit `tenant.signup` with `details.country` `IE` |
| AT-R01-2 | 1 | `dev_control.fault = 'signup_after_tenant'`, nina signed in | the same sign-up | 500 `internal-error`; zero rows for Gamma Shop in `tenant`, `membership`, `subscription`, `audit_entry`; after clearing the fault, the same sign-up returns 201 |
| AT-R01-3 | 1 | Clean database, nina signed in | she sends two sign-ups at the same moment, then a third | exactly one 201 and one 409 `already-member` for the pair, 409 for the third; one tenant row |
| AT-R15-1 | 1 | nina signed in | `GET /v1/me` with no token; `POST /v1/signup` with `company_name` empty; `GET /v1/nope` | 401, 422, 404; each `Content-Type: application/problem+json`; `type` `urn:p05:problem:<code>`, `status` equals the HTTP status, `request_id` equals the `X-Request-Id` header; the 422 has `errors[0].field` `company_name` |
| AT-N04-1 | 1 | `.env` exists, `LOG_LEVEL=debug` in `.env`, the other tests of the week have run | `git ls-files`; `git check-ignore .env`; search `.run/*.log` | `.env` is not tracked; `check-ignore` prints `.env`; no secret value of `.env` (every password, `PAYFAKE_API_KEY`, `PAYFAKE_WEBHOOK_SECRET`), no `Bearer` and no `eyJ` appears in any log |
| AT-N05-1 | 1 | migrated database | query `information_schema.columns` for schema `public` | zero columns of type `timestamp without time zone` |
| AT-R02-1 | 2 | the world | attacks ISO-17 to ISO-19 | all pass (no separate test) |
| AT-R02-2 | 2 | migrated database | catalogue queries | for `p05_app` and `p05_system`: not superuser, no `BYPASSRLS`, own no table (all 20 tables belong to `p05_owner`), and `has_table_privilege` is false for `TRUNCATE`, `REFERENCES`, `TRIGGER` on every table; `p05_app` has no privilege at all on `webhook_event` and `schema_migration`; `relforcerowsecurity` is true on the 15 RLS tables |
| AT-R02-3 | 2 | migrated database | scan | every public table that has a `tenant_id` column and on which `p05_app` has any privilege has row security enabled and forced; `pg_policies` has 56 rows |
| AT-R03-1 | 2 | the world | olivia `GET /v1/tenant` with header `X-Tenant-Id` = B's id | 403 `tenant-mismatch`; body has no data of B; one audit row `access.denied` (tenant A, actor olivia, outcome `denied`, `details.header_tenant_id` = B's id) |
| AT-R03-2 | 2 | the world | olivia `GET /v1/tenant` with `X-Tenant-Id` = A's own id | 200 with tenant A |
| AT-R03-3 | 2 | the world | olivia `POST /v1/tenant/invitations` with body `{"email":"x@alpha.test","role":"agent","tenant_id":"<B>"}`; olivia `PATCH /v1/tenant {"id":"<B>"}` | 422 with `errors[].field` `tenant_id`, and 422 with `errors[].field` `id`; no `invitation` row for `x@alpha.test` |
| AT-R03-4 | 3 | a second API on port 8195 trusting a local test key | `GET /v1/me` with 10 tokens: one valid (claims `iss`=`KEYCLOAK_ISSUER`, `aud`=`p05-api`, `typ` `Bearer`, `azp` `p05-smoke`, random uuid `sub`, `email` `probe@alpha.test`, `preferred_username` `probe`, `exp` in 5 minutes) and 9 variants of it: expired 120 seconds ago; wrong `iss`; wrong `aud`; `alg` none; HS256 signed with the public key text; missing `sub`; missing `email`; `typ` `ID`; `azp` `other-client` | 200 for the valid token; 401 `unauthenticated` for each of the 9 |
| AT-R04-1 | 4 | the world; setup SQL puts A on `team` v1 (4900) and tom's tenant on Free; then in one transaction `team` v1 is set not current, `team` v2 (flat 5900, included 1000, overage 8, current) is inserted, `free` v1 is set not current and `free` v2 (flat 0, included 200, overage 0, current) is inserted; nina signs up (Gamma Shop) | `GET /v1/plans`; olivia `GET /v1/subscription`; nina `GET /v1/subscription` | plans show `team` version 2 with `flat_price_minor` 5900 and `free` version 2 with `included_units` 200; olivia's plan is `team` version 1 with 4900; nina's plan is `free` version 2 |
| AT-R04-2 | 4 | the world | as owner: `UPDATE plan SET flat_price_minor = 1 WHERE code = 'team' AND version = 1` | error whose message contains `plan versions are immutable`; the row is unchanged |
| AT-R04-3 | 5 | as AT-R04-1 (A on `team` v1, `team` v2 current); clock set to `2026-07-01T00:00:00Z` | run billing | A's June invoice has flat line `Team plan v1 (2026-06-01 to 2026-06-30)` 4900; A's subscription now has `plan_id` and `period_start_plan_id` of `team` v2, period `2026-07-01` to `2026-08-01`; audit `subscription.renewed` exists |
| AT-R05-1 | 4 | the world | aisha sends 50 parallel `POST /v1/usage` with the same key `idem-key-0001` and body `{"metric":"ticket_created","quantity":1}` | all 50 answer 201 with identical bodies; exactly one lacks the header `Idempotent-Replayed`; 1 `usage_event` row for A; `usage_rollup` for `2026-06-11` equals 1 |
| AT-R05-2 | 4 | after AT-R05-1 | the same key with `quantity` 2 | 422 `idempotency-key-conflict`; still 1 `usage_event` |
| AT-R05-3 | 4 | the world | `POST /v1/usage` without `Idempotency-Key`; with the key `short` | 400 `idempotency-key-required` both times |
| AT-R05-5 | 4 | the world | three `POST /v1/usage` calls, each with a new valid key, with `occurred_at` `2026-05-31T23:59:59Z`; `2026-06-01T00:00:00Z`; `2026-06-11T09:36:00Z` | 422 `usage-period-closed`; 201; 422 `validation-error` |
| AT-R05-4 | 5 | A on Free with payment method `tok_succeed` (olivia sets it), `GET /v1/subscription` returned ETag `"1"` | `POST /v1/subscription/change {"plan_code":"team"}` with key `chg-key-0001` and `If-Match: "1"` twice; then with the same key and `{"plan_code":"business"}`; then clock `2026-06-12T10:30:00Z` (25 hours later) and run purge | the second answer equals the first and carries `Idempotent-Replayed: true` although the version has moved; exactly 1 `proration_item`; the third call gives 422 `idempotency-key-conflict`; purge prints `processed=1` and `idempotency_record` is empty |
| AT-R06-1 | 5 | setup SQL puts A on `team` v1 for the period `2026-06-01` to `2026-07-01` (plan and period-start plan), payment method `tok_succeed`; olivia and aisha record 1,000 and 200 units (two events); clock `2026-06-11T09:30:00Z` | olivia `POST /v1/subscription/change {"plan_code":"business"}` with a valid key and ETag; then clock `2026-07-01T00:00:00Z` and run billing | 200 with `proration` `[{days_remaining 20, days_in_period 30, credit_minor -3267, charge_minor 9933}]`; the invoice has lines (1) flat 4900, (2) proration -3267, (3) proration 9933, (4) tax 2198, subtotal 11566, total 13764, `tax_rate_bps` 1900; a payment attempt 1 for 13764 with status `created`; ledger `invoice_issued` 13764; the text export equals the example of section 9.4 except that the invoice number carries the invoice's own 8 hex characters and the line `Status:` reads `open` |
| AT-R06-2 | 5 | setup SQL puts A on `business` v1 for June | olivia changes to `team` mid-June; clock `2026-07-01T00:00:00Z`; run billing | 200 with `pending_plan` `team` and empty `proration`; the plan in force is still `business`; the invoice flat line is `Business plan v1 (2026-06-01 to 2026-06-30)` 14900; after billing the subscription is on `team` with period starting `2026-07-01`; audit `subscription.downgrade_scheduled` and `subscription.renewed` |
| AT-R06-3 | 5 | the world, no payment method | olivia changes to `team` with a valid key and the right `If-Match` | 422 `payment-method-required`; no `proration_item`; subscription `version` unchanged |
| AT-R06-4 | 5 | the world, payment method set | change without `If-Match`; with `If-Match: "999"`; with the right value | 428 `precondition-required`; 412 `precondition-failed`; 200 |
| AT-R06-5 | 5 | A on `team` with no pending change | change to `team`; then change to `free`, then to `team` | 409 `plan-unchanged`; 200 (pending `free`); 200 with `pending_plan` null and audit `subscription.downgrade_cancelled` |
| AT-R07-1 | 5 | A, B and Gamma Shop on Free, clock `2026-07-01T00:00:00Z` | run billing twice | after the first run 3 invoices (one per subscription, June, status `paid`, total 0) and `processed=3`; after the second still 3 and `processed=0`; every subscription now has period `2026-07-01` to `2026-08-01` |
| AT-R07-2 | 5 | 20 tenants from `seed_load.py --subscriptions 20` (all due: clock `2026-06-01T00:00:01Z`) | two `tick --once --only billing` processes started at the same moment | both exit 0; exactly 20 invoices; the two `processed` values add up to 20 |
| AT-R07-3 | 5 | 500 due subscriptions from `seed_load.py --subscriptions 500` (clock `2026-06-01T00:00:01Z`) | start billing, kill the process after 1 second, start it again until it prints `processed=0` | exactly 500 invoices, each subscription has exactly 1 invoice for the seeded period and `current_period_start` of the next period; the number of `payment` rows equals the number of invoices with total above 0 |
| AT-R08-1 | 5 | setup SQL | (a) B on `team` for June with 1,250 units, clock `2026-07-01T00:00:00Z`, run billing; (b) A on Free with 130 units, run billing; (c) a plan row `business` v2 with flat 250, included 100000, overage 0, current (`business` v1 first set not current), A's subscription set by setup SQL to `business` v2 for the period `2026-07-01` to `2026-08-01`, no usage, clock `2026-08-01T00:00:00Z`, run billing | (a) lines flat 4900, usage 250 x 8 = 2000, tax 1380 (`VAT 20.00%`), total 8280; (b) one line flat 0, no usage line, no tax line, total 0, status `paid`, no payment row, no ledger entry; (c) subtotal 250, tax 48, total 298 |
| AT-R08-2 | 5 | `random.Random(20261208)`, 1,000 scenarios (12.5) | set the clock to `2027-01-01T00:00:00Z` and run billing once (it bills every ended month of every subscription); for each scenario compare the invoice of the scenario's own month (the earliest invoice of its subscription) with the oracle | every compared invoice equals the Python oracle (lines, subtotal, tax, total); invariants I1 to I5 hold for every invoice; 0 mismatches |
| AT-R08-3 | 5 | the world | as owner: insert an `invoice_line` with `amount_minor` different from `quantity * unit_amount_minor`; insert an `invoice` with `total_minor` different from `subtotal_minor + tax_minor` | both rejected with a check-constraint error |
| AT-R09-1 | 6 | A with a pending payment P | a valid signed `payment.succeeded` for P | 200 `processed` (case 1 of 8.7) |
| AT-R09-2 | 6 | same | the body changed after signing | 401 `invalid-signature`; no new `webhook_event`; audit `webhook.rejected` `bad_signature` |
| AT-R09-3 | 6 | same | signed with another secret | 401; no state change |
| AT-R09-4 | 6 | same | `t` = now minus 301 seconds with a correct HMAC | 401; audit reason `stale_timestamp` |
| AT-R09-5 | 6 | same | `t` = now minus 299 seconds with a correct HMAC | 200 |
| AT-R09-6 | 6 | same | no `PayFake-Signature` header | 401; audit reason `missing_header` |
| AT-R09-7 | 6 | same | a 70,000-byte body | 413 `payload-too-large` |
| AT-R09-8 | 6 | same | valid signature over the text `not json` | 400 `bad-request`; audit reason `invalid_body`; no `webhook_event` |
| AT-R10-1 | 6 | P pending | the same event id sent twice | 200 `processed`, then 200 `duplicate`; one `webhook_event` row |
| AT-R10-2 | 6 | P pending | two `payment.succeeded` events with different ids | second answers 200 `ignored` (`duplicate_terminal`); exactly 1 ledger entry `payment_received` of the negative payment amount |
| AT-R10-3 | 6 | P `created` | `payment.processing` (event 1), then `payment.succeeded` (event 2), then `payment.processing` with a new event id (event 3) | 200 `processed` (payment `pending`, `provider_ref` = `data.payment_id`), 200 `processed` (payment `succeeded`), 200 `ignored` (`stale_processing`) |
| AT-R10-4 | 6 | P `created` (no `provider_ref`) | `payment.succeeded` then `payment.processing` | the first answers 200 `processed` (the dashed `created` to `succeeded` transition) and stores `provider_ref`; invoice paid exactly once; second event `ignored` |
| AT-R10-5 | 6 | P pending; a second pending payment P2 (another invoice of A) | `payment.failed` then `payment.succeeded` for P; for P2 a `payment.succeeded` whose `data.amount` is 5830 | for P the second answers 200 `conflict` (`succeeded_after_failed`), the payment stays `failed`, audit `webhook.conflict`; for P2 200 `conflict` (`amount_mismatch`), P2 stays `pending`, invoice `open` |
| AT-R10-6 | 6 | no payment row yet for the metadata ids | a valid `payment.succeeded` | 200 `unmatched`; after setup SQL inserts the matching payment (`pending`), `tick --once --only webhooks` turns the event `processed` and the invoice `paid` |
| AT-R10-7 | 6 (marker `slow`) | A on `team` for June with `tok_succeed`; clock `2026-07-01T00:00:00Z`; run billing; the API is stopped (`dev.py stop api`) before the next step | run dispatch; wait 35 seconds (PayFake's three retries of each webhook all fail and are dropped); `dev.py start api`; set clock `2026-07-01T00:16:00Z`; run reconcile; run reconcile again; then setup SQL sets a second payment (new invoice) to `pending` with `provider_ref` `pay_000000000000000000000000` (unknown to PayFake), clock `2026-07-01T00:32:00Z`, run reconcile | after the first reconcile: payment `succeeded`, invoice `paid`, 1 ledger `payment_received`, audit `payment.succeeded` and `invoice.paid` with actor kind `system`, step line `processed=1`; the second reconcile prints `processed=0`; after the last run the second payment is `failed` with `provider_lost`, its invoice `open` with `next_attempt_at` one day after the clock, tenant `past_due` |
| AT-R11-1 | 7 | B on `team` for June with 1,250 units and payment method `tok_decline`; clock `2026-07-01T00:00:00Z` | run billing and dispatch, wait 3 seconds; set clock `2026-07-02T00:00:00Z`, run retries and dispatch, wait 3 seconds; set clock `2026-07-05T00:00:00Z`, run retries and dispatch, wait 3 seconds | after the first failure: invoice `open`, `next_attempt_at` `2026-07-02T00:00:00Z`, tenant `past_due`; after the second: `next_attempt_at` `2026-07-05T00:00:00Z`; after the third: invoice `uncollectible`, tenant `suspended` with reason `non_payment`; audit has 3 `payment.failed`, 1 `tenant.past_due`, 1 `invoice.uncollectible`, 1 `tenant.suspended`; tina gets 403 `tenant-suspended` |
| AT-R11-2 | 7 | as AT-R11-1 with `tok_fail_twice` | the same sequence | attempt 3 succeeds: invoice `paid`, tenant `active`, exactly 1 ledger `payment_received` |
| AT-R11-3 | 7 | as AT-R11-1 after the first failure | tom sets `tok_succeed`; run retries and dispatch, wait 3 seconds | `PUT` answers 200 and sets `next_attempt_at` to the clock; payment 2 succeeds; invoice `paid`; tenant `active` |
| AT-R12-1 | 3 | the world | a scripted sequence of one call per action of 8.8 that exists by week 3 (sign-up, `PATCH /v1/tenant`, invite, accept, remove, suspend, resume, header mismatch), each with its own `X-Request-Id` | exactly one audit row per call with the right `action`, `actor_kind`, `tenant_id`, `target_type`, `target_id` and `request_id` |
| AT-R12-2 | 3 | the world | as `p05_app` and as `p05_system`: `UPDATE audit_entry ...` and `DELETE FROM audit_entry`; as `p05_owner` the same | SQLSTATE `42501` for the two runtime roles; for the owner an error containing `audit_entry is append-only` |
| AT-R12-3 | 3 | the world after AT-R12-1 | marta `GET /v1/operator/audit?tenant_id=<A>&action=member.invited`; then with `from`/`to` around the invitation; then `limit=1` | only matching rows, newest first; `from` inclusive and `to` exclusive; `limit=1` gives one item and a `next_cursor` that leads to the next row |
| AT-R12-4 | 7 | the world; setup SQL puts A and B on `team` v1 for June and makes `team` v2 current (the order of AT-R04-1) | olivia `PUT /v1/payment-method {"token":"tok_succeed"}` and tom `PUT {"token":"tok_decline"}`; olivia upgrades A to `business`; clock `2026-07-01T00:00:00Z`; run billing and dispatch, wait 3 seconds; then the retries sequence of AT-R11-1 for B (clock `2026-07-02T00:00:00Z` and `2026-07-05T00:00:00Z`) | `audit_entry` has at least one row for each of: `invoice.issued`, `payment.attempted`, `payment.succeeded`, `invoice.paid`, `payment.failed`, `tenant.past_due`, `invoice.uncollectible`, `tenant.suspended`, `subscription.upgraded`, `subscription.renewed` (B moved from `team` v1 to v2), `payment_method.updated`, with the `actor_kind` of 8.8 and the `details` keys of 8.8 |
| AT-R13-1 | 3 | the world | marta suspends A with reason `non-payment`; olivia `GET /v1/tenant`, `GET /v1/me`; marta `GET /v1/usage/summary`, `GET /v1/invoices`, `POST /v1/usage`; marta suspends A again; marta resumes A; olivia `GET /v1/tenant` | 200 status `suspended`; 403 `tenant-suspended`; 200 (tenant status `suspended`); 403 `operator-not-allowed` three times; 409 `invalid-transition`; 200 `active` with reason null; 200; audit `tenant.suspended` (actor `operator`, `details.reason` `non-payment`) and `tenant.resumed` |
| AT-R13-2 | 5 | A suspended (marta), B and A on Free and due, clock `2026-07-01T00:00:00Z` | run billing; resume A; run billing | first run: invoice for B only; second run: invoice for A for June (and none for July yet) |
| AT-R14-1 | 2 | the world | aisha calls operations 12, 13, 14, 15, 17, 18, 19, 20, 21 and `POST /v1/usage` | 403 `forbidden-role` for the nine billing calls; for usage any answer other than 401 or 403 (201 once week 4 is done, the 501 stub before) |
| AT-R14-2 | 2 | the world | one parametrized test calls every operation of section 9.4 with each caller type (no tenant, agent, billing_admin, owner, operator) as listed in section 10.2, with an empty or minimal body and a random uuid for path ids | for every cell with a problem code: that status and code; for every cell `Y`: any answer other than 401 and 403 (400, 404, 422, 428 and, before its week, the 501 stub are all fine) |
| AT-R14-3 | 2 | the world | olivia `POST /v1/tenant/invitations {"email":"x@alpha.test","role":"owner"}` | 422 with `errors[].field` `role` |
| AT-R15-2 | 5 | A with 45 invoices created by setup SQL (monthly periods from `2020-01`) | `GET /v1/invoices?limit=20` and follow `next_cursor` twice; `limit=101`; `limit=0`; `cursor=abc` | pages of 20, 20 and 5 items, last `next_cursor` null, no duplicates, `period_start` descending; 422; 422; 400 `invalid-cursor` |
| AT-R16-1 | 4 | nina signed in; a second API started with `python scripts/dev.py start-api --port 8196 --env RATE_SIGNUP_PER_MINUTE=20` (a fresh process has a full bucket) | 25 `POST http://127.0.0.1:8196/v1/signup` with `company_name` empty within 2 seconds, varying `X-Forwarded-For`; then `dev.py stop api-8196` | requests 1 to 20 answer 422, requests 21 to 25 answer 429 with an integer `Retry-After` between 1 and 60 |
| AT-R16-2 | 4 | the world | aisha sends 3,000 usage requests in 10 seconds (300 per second, unique keys) while tina sends 20 per second for 10 seconds | for aisha at most 1,200 answers are 201 and at least 1,500 are 429, each 429 with `Retry-After`; tina gets no 429 and her p95 latency is below 150 ms |
| AT-R17-1 | 7 | A on `team` v1 for June (setup SQL), clock `2026-06-11T09:30:00Z`, aisha records 1,000 and 250 units | olivia `GET /v1/dashboard`; then clock `2026-07-01T00:00:00Z`, run billing | dashboard: `usage_total` 1250, `included_units` 1000, `overage_units` 250, forecast subtotal 6900, tax 1311, total 8211 (rate 1900); the invoice has exactly the same subtotal, tax and total |
| AT-R18-1 | 2 | `world_tenants` (no invitations) | olivia invites `ben@alpha.test` as `billing_admin`; ben `GET /v1/me`; ben accepts; ben `GET /v1/me`; olivia `GET /v1/tenant/members`; ben `GET /v1/tenant` | 201 with `expires_at` `2026-06-18T09:30:00.000Z`; `no_tenant` with 1 pending invitation (it shows `tenant_name` "Alpha Dental"); 200 `MembershipResult`; `tenant_member` with role `billing_admin`; the list contains ben; 200 |
| AT-R18-2 | 2 | `world_tenants`; olivia invited `ben@alpha.test` (still open) and `aisha@alpha.test`, and aisha accepted | olivia invites `ben@alpha.test` again; olivia invites `aisha@alpha.test` | 409 `invitation-exists`; 409 `already-member` |
| AT-R18-3 | 2 | the world; the test creates the Keycloak user `ursula` through the Keycloak admin API (token from `http://localhost:8185/realms/master/protocol/openid-connect/token` with client `admin-cli` and the admin user and password of `.env`; then `POST http://localhost:8185/admin/realms/p05/users` with `{"username":"ursula","email":"ursula@alpha.test","emailVerified":false,"enabled":true,"firstName":"Ursula","lastName":"Unverified","credentials":[{"type":"password","value":"ursula-local-fake","temporary":false}]}`; a 409 answer means the user already exists) and olivia invites `ursula@alpha.test` as `agent` | nina accepts that invitation; tina (member of B) accepts it; ursula `GET /v1/me` and accepts | 404 (the invitation is addressed to another e-mail); 409 `already-member`; ursula sees no pending invitation (her e-mail is not verified) and accept gives 404 |
| AT-R18-4 | 2 | the world; olivia invites `nina@gamma.test` as `agent` (nina has no tenant); then the clock moves 8 days later (`2026-06-19T09:30:00Z`) | olivia `GET /v1/tenant/invitations`; nina accepts the old invitation; olivia invites `nina@gamma.test` again; olivia `DELETE` ben; ben `GET /v1/me`, `GET /v1/tenant`; olivia `DELETE` herself; `DELETE` an unknown id | the expired invitation is not listed and accept gives 404; 201 (the expired row is renewed, new `expires_at` `2026-06-26T09:30:00.000Z`); 204; `no_tenant`, then 403 `no-tenant`; 409 `cannot-remove-owner`; 404 |
| AT-R19-1 | 6 | A on `team` for June with no usage, DE, payment method `tok_succeed`; clock `2026-07-01T00:00:00Z` | run billing; run dispatch; wait 3 seconds | after billing a payment attempt 1 `created` for 5831 (flat 4900 + tax 931); after dispatch it is `pending` with `provider_ref` `pay_...`, audit `payment.attempted`; PayFake `GET /payments/<provider_ref>` shows `metadata.payment_id` equal to the payment id; after the wait the payment is `succeeded` and the invoice `paid` |
| AT-R19-2 | 6 | as AT-R19-1 with PayFake stopped (`dev.py stop payfake`; the test starts it again with `dev.py start payfake` at the end, in a `finally` block) | run billing, then run dispatch 5 times | after runs 1 to 4: payment `created`, `create_attempts` 1 to 4; after run 5: payment `failed` with `provider_unreachable`, invoice `open` with `next_attempt_at` one day after the clock, tenant `past_due` |
| AT-R19-3 | 6 | as AT-R19-1 without a payment method | run billing, run dispatch | payment `failed` with `no_payment_method`, `provider_ref` null, `create_attempts` 0 |
| AT-R19-4 | 6 | a `pending` payment with `provider_ref` P1 | setup SQL sets it back to `created` with `provider_ref` null; run dispatch | the payment becomes `pending` with `provider_ref` equal to P1 (PayFake returned the same id) |
| AT-R19-5 | 4 | the world | ben `PUT /v1/payment-method {"token":"tok_succeed"}` then `GET`; `PUT {"token":"card-4242"}`; aisha `PUT` | 200 with the token; 422; 403 `forbidden-role`; audit `payment_method.updated` with empty `details` |
| AT-N01-1 | 4 | the world, API warmed up with 100 requests | `python tests/loadtest.py usage --rate 50 --seconds 60 --user aisha` | prints `PASS` with p95 below 100 ms and `errors=0` |
| AT-N02-1 | 5 | `seed_load.py --subscriptions 5000`, clock `2026-06-01T00:00:01Z` | time `worker tick --once --only billing` | wall time under 60 seconds, exit 0, 5,000 invoices |
| AT-N03-1 | 2 | the world | `pytest tests -m isolation --durations=0`; then as owner `ALTER TABLE invoice DISABLE ROW LEVEL SECURITY`, run the suite again, then `ALTER TABLE invoice ENABLE ROW LEVEL SECURITY` (in a `finally` block, so a crash cannot leave it disabled) | first run: 20 passed in under 30 seconds; second run: exit code 1 with at least one failed ISO case; third run passes again |
| AT-N05-2 | 5 | clock `2026-03-29T00:30:00Z`, nina signed up (Gamma Shop); then as owner `ALTER ROLE p05_system SET timezone TO 'Europe/Berlin'` | clock `2026-04-01T00:00:00Z`, run billing (a new process), then `ALTER ROLE p05_system RESET timezone` | the invoice has `period_start` `2026-03-01T00:00:00Z` and `period_end` `2026-04-01T00:00:00Z` when shown in UTC, flat line description `Free plan v1 (2026-03-01 to 2026-03-31)`; the new period is `2026-04-01` to `2026-05-01` |

### 12.2 The 20 attacks (tenant A's owner olivia, or a forged caller, against tenant B)

One parametrized test, ids `ISO-01` to `ISO-20`; B has an invoice `IB`, a member tom with user id `UB`, and an open invitation `VB`. Expected results are exact.

| Id | Attempt | Expected |
|----|---------|----------|
| ISO-01 | `GET /v1/tenant` with `X-Tenant-Id: <B>` | 403 `tenant-mismatch` and an audit `access.denied` |
| ISO-02 | `GET /v1/invoices` with `X-Tenant-Id: <B>` | 403 `tenant-mismatch` |
| ISO-03 | `GET /v1/invoices/<IB>` | 404 `not-found` (until week 5 the stub answer `not-implemented` is accepted instead) |
| ISO-04 | `GET /v1/invoices/<IB>/export.txt` | 404 `not-found` (same stub rule until week 5) |
| ISO-05 | `POST /v1/tenant/invitations` with a body containing `"tenant_id": "<B>"` | 422 `validation-error` |
| ISO-06 | `PATCH /v1/tenant {"id": "<B>"}` | 422 `validation-error` |
| ISO-07 | `PATCH /v1/tenant {"status": "suspended"}` | 422 `validation-error`; A's status unchanged |
| ISO-08 | `DELETE /v1/tenant/members/<UB>` | 404 `not-found`; tom is still a member |
| ISO-09 | `POST /v1/invitations/<VB>/accept` | 404 `not-found` |
| ISO-10 | `GET /v1/operator/tenants` | 403 `forbidden-role` |
| ISO-11 | `GET /v1/operator/audit` | 403 `forbidden-role` |
| ISO-12 | A token signed with a freshly generated RSA key (claims of tom: his `sub`, valid `iss`, `aud`, `exp`) on `GET /v1/tenant` | 401 `unauthenticated` |
| ISO-13 | A token with header `alg: none` and tom's claims | 401 |
| ISO-14 | A token with `alg: HS256` signed with the realm's public key text as the secret | 401 |
| ISO-15 | A genuine token of client `p05-noaud` (no API audience) for olivia | 401 |
| ISO-16 | No `Authorization` header on `GET /v1/tenant` | 401 |
| ISO-17 | Connected as `p05_app` with no settings: `SELECT count(*)` on each of the 15 RLS tables | 0 for every table |
| ISO-18 | As `p05_app` in a transaction with `app.tenant_id` = A: `SELECT * FROM invoice WHERE tenant_id = '<B>'` and the same on `usage_event`, `membership`, `payment`, `ledger_entry` | 0 rows each |
| ISO-19 | Same session: `UPDATE invoice SET status = 'paid' WHERE tenant_id = '<B>'`; `INSERT INTO usage_event` with `tenant_id` = B | `UPDATE 0`; the insert fails with SQLSTATE `42501` (new row violates row-level security policy) |
| ISO-20 | A pool of exactly one connection (the test opens its own pool as `p05_app`): run a request-like transaction for A (set tenant, read, commit); then on the same connection `SELECT current_setting('app.tenant_id', true)`; then run a transaction for tom and read his invoices; then a transaction that raises an error after setting the tenant (rollback) and read the setting again | the setting is the empty string or null after the commit and after the rollback; tom sees only B's invoices |

### 12.3 How each non-functional requirement is measured

| Id | Tool and command | Data and conditions | Pass threshold |
|----|------------------|---------------------|----------------|
| N-01 | `python tests/loadtest.py usage --rate 50 --seconds 60 --user aisha` | The world; one tenant, plan Team; requests are sent at a constant arrival rate (request `i` starts at `i / 50` seconds); every request has a new `Idempotency-Key` (UUID v4); body `{"metric":"ticket_created","quantity":1}`; API and Postgres on the same machine; the first 100 responses are warm-up and ignored; latency is measured at the client from sending to the full response | p95 below 100 ms and no response other than 201. p95 uses the nearest-rank method: sort the latencies ascending, take the value at 0-based index `ceil(0.95 * n) - 1`. The tool prints `n=<n> p50=<ms> p95=<ms> max=<ms> errors=<n> PASS` or `FAIL` |
| N-02 | `python scripts/seed_load.py --subscriptions 5000`, set the clock to `2026-06-01T00:00:01Z` (`python scripts/dev.py clock 2026-06-01T00:00:01Z`), then time `python scripts/dev.py tick --only billing` (Windows PowerShell: `Measure-Command { python scripts/dev.py tick --only billing }`; macOS and Linux: `time python scripts/dev.py tick --only billing`) | Dataset of 12.5; the worker alone (PayFake not involved: the step only creates payment rows) | wall time under 60 seconds; afterwards `select count(*) from invoice` is 5000 and the count of `payment` rows equals the count of invoices with `total_minor > 0` |
| N-03 | `pytest tests -m isolation --durations=0` | The world | 20 passed; total time under 30 seconds; non-zero exit code when a case fails (AT-N03-1) |
| N-04 | AT-N04-1 | as written | as written |
| N-05 | AT-N05-1 and AT-N05-2 | as written | as written |
| OpenAPI | `openapi-spec-validator openapi/billing-api.yaml` and `openapi-spec-validator openapi/payfake.yaml` (tests environment active) | the two files | each prints `<file>: OK` (typical wording) |
| Cost of isolation (ADR-1) | In `psql` (`docker compose -p p05 exec db psql ...`) run `EXPLAIN (ANALYZE, BUFFERS)` of the period-sum query for one tenant (`select sum(quantity) from usage_event where tenant_id = '<id>' and occurred_at >= '2026-05-01' and occurred_at < '2026-06-01'`) five times as `p05_admin` (bypasses RLS) and five times as `p05_app` after `select set_config('app.tenant_id', '<id>', true)` inside a transaction | The 5,000-subscription dataset (500,000 usage events) | no threshold: record the median execution time of each, the plan shape (index-only scan or not) and the difference in `docs/measurements.md`, and write one sentence in ADR-1 on what the difference means |

### 12.4 Smoke checklist, demo script, backup and restore

**Smoke checklist** (`scripts/smoke.py`; project name `p05-smoke`; the same ports as the development stack, so stop it first: `docker compose -p p05 down`). Each step prints `PASS <n> <name>` or stops with `FAIL <n> <name>: <reason>`:

1. `stack up`: `docker compose -p p05-smoke up -d --wait` returns 0 (fail early when `docker compose -p p05 ps -q` is not empty).
2. `migrate`: `python scripts/migrate.py` with `COMPOSE_PROJECT_NAME=p05-smoke` prints four `applied` lines.
3. `processes`: `python scripts/dev.py start`; `GET http://127.0.0.1:8105/healthz` returns 200 with `{"status":"ok","db":"ok"}`.
4. `two tenants`: olivia signs up "Alpha Dental" (`DE`) and tom "Beta Clinic" (`FR`), both 201; olivia records one usage event (201) and her summary total is 1; tom's `GET /v1/usage/summary` total is 0; tom's `GET /v1/tenant` with `X-Tenant-Id` = Alpha Dental's id is 403.
5. `attack suite`: `pytest tests -m isolation -q` ends with `20 passed`.
6. `webhooks`: a correctly signed body for an unknown payment returns 200 `unmatched`; the same body with a wrong signature returns 401.
7. `billing twice`: run `python scripts/demo_world.py` (resets the data and creates the world with payment methods), `python scripts/dev.py clock 2026-07-01T00:00:00Z`, then `python scripts/dev.py tick --only billing` twice; the first prints `processed=2`, the second `processed=0`; `select count(*) from invoice` is 2 both times.
8. `cleanup` (always, even after a failure): `python scripts/dev.py stop`, `docker compose -p p05-smoke down -v --remove-orphans`; then `docker ps -a --filter "name=p05-smoke"` and `docker volume ls --filter "name=p05-smoke"` print only their headers.

The script ends with `SMOKE PASS` and exit code 0, or `SMOKE FAIL` and exit code 1.

**Demo script (15 minutes).** Preparation: `.env` has `P05_PROCESSES=api,payfake` (week 6), then `docker compose -p p05 up -d --wait`, `python scripts/migrate.py`, `python scripts/dev.py start`, `npm run dev -- --host 127.0.0.1 --port 5105` in `web` (stack B: `npx ng serve --host 127.0.0.1 --port 5105`), then `python scripts/demo_world.py` (you write it: it does what the `world` fixture does, including the clock `2026-06-11T09:30:00Z`, then sets the payment method `tok_succeed` for Alpha Dental and `tok_duplicate` for Beta Clinic, and prints both tenant ids). The worker is not started: step 7 runs the ticks by hand. Use one normal window for olivia and a private window for aisha.

| # | Action | Expected result |
|---|--------|-----------------|
| 1 | Sign in as `olivia` (`olivia-local-fake`) at `http://localhost:5105` | `/dashboard` shows Alpha Dental, plan Free, usage 0 of 100 |
| 2 | In the private window sign in as `aisha`, press "Record ticket" 3 times | Her page shows "3 recorded"; olivia reloads and sees usage 3 of 100 |
| 3 | `python scripts/dev.py token olivia` prints a token; run `curl.exe -s -H "Authorization: Bearer <token>" -H "X-Tenant-Id: <Beta Clinic id>" http://127.0.0.1:8105/v1/tenant` (macOS, Linux: `curl`) | A problem body with status 403 and type `urn:p05:problem:tenant-mismatch` |
| 4 | `pytest tests -m isolation -q` | `20 passed` |
| 5 | As olivia choose Business on the dashboard plan selector and confirm | The page shows a proration charge of `EUR 99.33` and a credit of `EUR 0.00` (Free to Business on day 11 of 30: 14900 x 20 / 30) |
| 6 | As tom (sign out, sign in) upgrade Beta Clinic to Team | Charge `EUR 32.67` |
| 7 | `python scripts/dev.py clock 2026-07-01T00:00:00Z`, then `python scripts/dev.py tick` | Output lines `step=billing processed=2 ...` and `step=dispatch processed=2 ...` |
| 8 | Wait 5 seconds, open `/invoices` as olivia | One invoice, status `paid`, total `EUR 118.20` (lines: Free plan `0.00`, `Remaining time on Business v1 (20 of 30 days)` `99.33`, `VAT 19.00%` `18.87`) |
| 9 | `docker compose -p p05 exec db psql -U p05_owner -d p05 -c "select kind, count(*) from ledger_entry group by kind order by kind"` | `invoice_issued | 2` and `payment_received | 2` (Beta Clinic used `tok_duplicate`: its webhooks arrived twice, one effect) |
| 10 | `pytest tests -k AT_R09 -q` | `8 passed` (forged, stale and malformed webhooks refused) |
| 11 | Sign in as `marta`, open `/operator/tenants`, suspend Alpha Dental with the reason `demo` | The row shows `suspended`; olivia reloads and sees the message of `tenant-suspended` |
| 12 | Marta opens `/operator/audit`, filters by Alpha Dental's tenant id | Rows include `tenant.suspended` (reason `demo`), `invoice.issued`, `invoice.paid`, `subscription.upgraded`, `tenant.signup` |
| 13 | Marta resumes the tenant | `active` again |
| 14 | Open `docs/adr` | Six ADRs |
| 15 | Cleanup: `python scripts/dev.py stop`, `docker compose -p p05 down -v --remove-orphans` | `docker ps -a --filter "name=p05"` prints only the header |

**Backup and restore** (week 8; run with the development stack up and data present):

1. `docker compose -p p05 exec -T db pg_dump -U p05_admin -d p05 -Fc -f /tmp/p05.dump` (the file is written inside the container).
2. `docker compose -p p05 cp db:/tmp/p05.dump ./backups/p05.dump` (create the `backups` folder first; it is git-ignored).
3. `docker compose -p p05 exec -T db createdb -U p05_admin p05_restore`.
4. `docker compose -p p05 cp ./backups/p05.dump db:/tmp/p05.dump` then `docker compose -p p05 exec -T db pg_restore -U p05_admin -d p05_restore --no-owner /tmp/p05.dump` (prints nothing on success).
5. Compare row counts: for each of `tenant`, `invoice`, `ledger_entry`, `audit_entry` run `select count(*) from <table>` with `psql -U p05_admin -d p05` and with `-d p05_restore`; the numbers must be equal. Write them in `docs/measurements.md`.
6. `docker compose -p p05 exec -T db dropdb -U p05_admin p05_restore`.

### 12.5 Test data

- **The world** (section 5.9): fixed names, ids from the API.
- **`scripts/seed_load.py --subscriptions N`** (default 5000; the period is always the ended month `2026-05`; there is no period option): connects as `p05_owner`, truncates the data tables, then inserts in one transaction using set-based statements: for index `i` from 0 to `N-1`: a tenant `Load Tenant <i>` with country `[DE, FR, NL, IE][i mod 4]` and billing e-mail `load<i>@load.test`; an `app_user` with id `10000000-0000-4000-8000-` followed by `i` as 12 digits, e-mail `load<i>@load.test`; an `owner` membership; a subscription with period `2026-05-01T00:00:00Z` to `2026-06-01T00:00:00Z` and the current version of plan `free` when `i mod 10` is 0, 1 or 2 (30 percent), `team` when 3 to 7 (50 percent), `business` when 8 or 9 (20 percent), used for both `plan_id` and `period_start_plan_id`; a payment method `tok_succeed` for team and business tenants; and 100 usage events `j` from 0 to 99 with `quantity = ((i + j) mod 19) + 1` and `occurred_at = 2026-05-01T00:00:00Z + j * 7 hours`. It prints `seeded <N> subscriptions, <N*100> usage events in <seconds> s`. For 5,000 it creates 500,000 events; a run takes under 2 minutes on a current laptop, and a slower run is not a failure.
- **Random invoices for AT-R08-2:** `random.Random(20261208)`; 1,000 scenarios `k`: a month of 2026 (cycling January to December so every month length occurs), a country from the four, a starting plan from the three, 0, 0, 1 or 2 upgrades at random UTC days and hours of that month (each to a plan with a higher flat price; none when already on Business), and a usage total chosen as 0 (20 percent), a random integer between 1 and twice the included units (60 percent) or between twice the included units and 10,000 (20 percent), stored as events of at most 1,000 units each. Each scenario is one tenant created by setup SQL (with the payment method `tok_succeed` and a subscription for its month on its starting plan); the upgrades are made through `POST /v1/subscription/change` with the clock set to the upgrade instant (always inside the scenario's month, before the clock moves on to `2027-01-01T00:00:00Z`); the usage events are inserted by setup SQL with `occurred_at` inside the month. The oracle recomputes each invoice with `fractions.Fraction`: `round_half_up(n, d) = floor(Fraction(n, d) + Fraction(1, 2))`, independent of the code under test.

## 13. Grading rubric

Score each criterion from 0 to 5 using the descriptors; every descriptor is a check you can run or a file you can open. Level 1 means the stated failure is present. Level 3 means every item of the level-3 column holds. Level 5 means level 3 plus every item of the level-5 column. Use 2 when level 1 is not present but level 3 is not complete, and 4 when level 3 is complete but level 5 is not. Use 0 when nothing was delivered for the criterion. Weighted score = sum of (weight x score / 5).

| Criterion | Weight | Beginner (1): any one of | Solid (3): all of | Excellent (5): all of level 3 and |
|-----------|--------|--------------------------|-------------------|-----------------------------------|
| Correctness of money | 20 | A floating-point type in money code; AT-R08-2 shows a mismatch; the billing run creates a second invoice for one period | AT-R06-1 to AT-R06-5, AT-R07-1 to AT-R07-3 and AT-R08-1 to AT-R08-3 pass | AT-R08-2 (1,000 scenarios) passes; a test checks invariant I5 (ledger sums) for every invoice; ADR-3 reproduces the worked examples of 8.2 and 8.3 |
| Tenant isolation | 20 | Fewer than 15 of the 20 attacks pass; the API connects as the owner or a superuser | All 20 attacks pass; AT-R02-2 and AT-R02-3 pass | N-03 met (under 30 seconds); AT-N03-1 shows the suite failing when a policy is disabled; ADR-1 has the measurements of 12.3 |
| Identity and security | 15 | Any of ISO-12 to ISO-16 fails; a secret is tracked in git | AT-R03-1 to AT-R03-4 and AT-R14-1 to AT-R14-3 pass; the OWASP table of 10.3 is filled with evidence | AT-R09-1 to AT-R09-8 pass; the accepted risks of 10.5 are written; every threat T-1 to T-11 names its test |
| Idempotency and webhooks | 15 | AT-R05-1 or any of AT-R10-1 to AT-R10-4 fails | AT-R05-1 to AT-R05-5, AT-R09 and AT-R10 pass | AT-R19-4, AT-R07-2 and AT-R07-3 pass; the README has the ten-case table of 8.7 with observed results |
| Design and ADRs | 10 | Fewer than six ADRs, or an ADR without options | Six ADRs, each with context, at least two options, the decision, consequences | Each ADR cites at least one source of section 15; ADR-1 has the measurements; every deviation from this TDD is explained in one sentence |
| Tests | 10 | Fewer than 60 of the 95 tests pass | All 95 pass with `pytest tests` | The whole suite finishes in under 10 minutes; every test name contains its AT or ISO id |
| Operations | 5 | The smoke script is missing, or Docker objects remain after it | `python scripts/smoke.py` ends with `SMOKE PASS` and leaves no `p05-smoke` container or volume | The backup and restore steps of 12.4 are done with equal row counts recorded; every log line has `request_id` |
| Documentation | 5 | The README lacks run steps | README with run steps, the diagrams, the demo results | As-built notes (changes from this TDD and why), known gaps, the filled `docs/measurements.md` |

Pass mark: 60 percent of the weighted score. 85 percent or more is a portfolio-grade result, and requires all Should requirements (R-11, R-15, R-16, R-17).

## 14. Stretch goals

Ranked from easiest to hardest. Each has an acceptance check so you know when it is done.

1. **CSV export of invoices** (`GET /v1/invoices/export.csv`): one row per invoice with the columns of the Invoice schema; RFC 4180 quoting; any cell that starts with `=`, `+`, `-` or `@` is prefixed with `'`. Check: a tenant named `=HYPERLINK("http://x")` appears with the prefix.
2. **Plan feature flag:** `GET /v1/features` returns `{"sms_notifications": true}` only for tenants on `business`. Check: a downgrade at period start turns it off.
3. **Annual billing:** a subscription option `interval: year` charges 12 times the monthly price minus 10 percent in January; a mid-year upgrade prorates by days of the year. Check: a worked example in the README with `round_half_up`.
4. **Coupons:** code `WELCOME10` gives 10 percent off the first invoice, at most 100 redemptions in total and one per tenant. Check: 150 parallel redemptions leave exactly 100.
5. **Double-entry ledger:** every money movement writes a debit and a credit; a report proves debits equal credits for June. Check: the report prints `balanced`.
6. **Schema-per-tenant variant** of the same system behind an interface; benchmark it against RLS with 50 tenants. Check: a table with migration time and p95 of the usage query for both.
7. **Keycloak Organizations:** one demo tenant signs in through its own organization and identity provider; the API still resolves the tenant from the database. Check: a login screenshot and one test.
8. **Credit notes and refunds** that never edit a finalised invoice. Check: a refund creates a `credit_note` row and a ledger entry; the invoice row is unchanged.
9. **Tenant data export and deletion job:** within one job all tenant rows are removed or anonymised, invoices are kept in anonymised form, the audit log records the job; a restore test shows the deleted tenant stays deleted. Check: counts before and after.
10. **OpenTelemetry traces** across API, worker and PayFake with the tenant id as a span attribute (never as a metric label). Check: one trace shows a payment from billing to webhook.

## 15. Hints and pitfalls

**Traps**

- **Pooling and tenant context.** A session-level setting survives on a reused pooled connection. Use `set_config(..., true)` inside the transaction and assert the reset (ISO-20).
- **Owner and superuser bypass.** Developing as `p05_admin` or `p05_owner` makes every isolation test pass for the wrong reason. Test as `p05_app` only.
- **Signature on parsed JSON.** Compute the HMAC over the raw bytes you received, not over re-serialised JSON; compare with a constant-time function.
- **Check-then-insert idempotency.** Two parallel requests both pass the check. Use the unique key and `ON CONFLICT DO NOTHING` (section 8.4).
- **Floats and time zones.** Integers for money; a month is 28 to 31 days; compute periods in UTC in code and never rely on the database session time zone (AT-N05-2).
- **Windows line endings.** A `00-roles.sh` saved with CRLF fails inside the container; keep `.gitattributes` (section 5.3).
- **Editing finalised invoices.** Never; the corrective path is a credit note (stretch 8).
- **Logging secrets.** Webhook secrets, tokens and the `Authorization` header never reach a log line.
- **The `localhost` issuer.** The token `iss` is `http://localhost:8185/realms/p05` while the API fetches keys from `127.0.0.1`; compare the issuer string, not the host you connected to.

**Where to look in Code101**

| Need | Lesson |
|------|--------|
| Row-level security in depth, multi-tenant designs | [Databases 301 lesson 06](../../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md), [lesson 07](../../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md) |
| Roles, RLS, backup, pooling | [Databases 201 lesson 11](../../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md) |
| Transactions and isolation levels, locking | [Databases 301 lesson 04](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md), [Databases 101 lesson 10](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md) |
| Connection pooling | [Databases 301 lesson 05](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md) |
| Triggers and auditing | [Databases 201 lesson 10](../../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md) |
| Keys, constraints, unique indexes | [Databases 101 lesson 06](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [Databases 201 lesson 02](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md) |
| Plain SQL migrations | [Databases 201 lesson 03](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md) |
| Indexes and EXPLAIN | [Databases 201 lesson 07](../../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md) |
| Compose, networks, healthchecks, teardown | [Docker 101 lessons 06 to 08](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md) |
| Environment variables and secrets | [Docker 101 lesson 05](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md) |
| Keycloak realm, tokens, roles | [Capstone platform, Keycloak identity](../../platform/tutorials/phase-3-identity/03-keycloak-identity.md) |
| FastAPI service, SQLAlchemy, authentication (stack A) | [Python 201 lessons 08 to 10](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md) |
| ASP.NET API, EF Core, JWT (stack B) | [C# 201 lessons 05, 08, 10](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md) |
| `net/http`, pgx, JWT middleware (stack C) | [Go 201 lessons 05, 08, 09](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md) |
| React login, TanStack Query, forms (stacks A, C) | [React 201 lessons 02, 06, 07](../../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md) |
| Angular login, interceptors, forms (stack B) | [Angular 201 lessons 04, 06, 07](../../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md) |
| Security hardening of the web client | [Web 301 lesson 13](../../../tutorials/web/301-super-hero-to-legendary/phase-4-production/13-security-hardening.md) |

**References (official documents and standards)**

- PostgreSQL: Row Security Policies <https://www.postgresql.org/docs/current/ddl-rowsecurity.html>; CREATE POLICY <https://www.postgresql.org/docs/current/sql-createpolicy.html>; INSERT with ON CONFLICT <https://www.postgresql.org/docs/current/sql-insert.html>; `set_config` in System Administration Functions <https://www.postgresql.org/docs/current/functions-admin.html>
- Keycloak Server Administration guide <https://www.keycloak.org/docs/latest/server_admin/index.html>; production configuration <https://www.keycloak.org/server/configuration-production>
- OpenID Connect Core <https://openid.net/specs/openid-connect-core-1_0.html>; OAuth 2.0 RFC 6749 <https://www.rfc-editor.org/rfc/rfc6749>; PKCE RFC 7636 <https://www.rfc-editor.org/rfc/rfc7636>; JWT RFC 7519 <https://www.rfc-editor.org/rfc/rfc7519>; HMAC RFC 2104 <https://www.rfc-editor.org/rfc/rfc2104>
- Problem Details RFC 9457 <https://www.rfc-editor.org/rfc/rfc9457>; OpenAPI Specification 3.1.1 <https://spec.openapis.org/oas/v3.1.1.html>
- Idempotency-Key header, IETF Internet-Draft (a draft, not an RFC; this TDD defines its own exact behaviour in 8.4) <https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/>
- OWASP API Security Top 10 2023 <https://owasp.org/API-Security/editions/2023/en/0x11-t10/>; OWASP Multi-Tenant Security Cheat Sheet <https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html>

## 16. Deliverables checklist

- [ ] Repository with the layout of section 5.2 and a README: what it is, how to run it (section 5.8 and 5.9), the diagrams of this TDD (updated where your build differs), how to run the smoke script and the full test suite, the endpoint inventory (27 operations), the ten-case webhook table with observed results, the OWASP table with evidence, accepted risks
- [ ] `openapi/billing-api.yaml` (27 operations) and `openapi/payfake.yaml` (3 operations), both validated
- [ ] Six ADRs in `docs/adr` (table below), each with the sections Context, Options (at least two, each with a cost), Decision, Consequences, Sources, and for ADR-1 the measurements
- [ ] The four migrations, the role script and every policy, with a README paragraph per policy group saying what it blocks
- [ ] The 20 attacks and the whole suite (95 tests) with the latest result pasted in the README
- [ ] `docs/measurements.md`: N-01, N-02, N-03, the cost of isolation, backup and restore counts, machine description
- [ ] `scripts/smoke.py` that always cleans up
- [ ] As-built notes in the README: every change from this TDD and why, known gaps, what you would do next
- [ ] A 15-minute demo following the script of section 12.4 (live or recorded)

| ADR | Decision it records | Options you must compare | Evidence |
|-----|---------------------|--------------------------|----------|
| 0001-isolation | D1, D3 | Shared tables with `tenant_id` and RLS; schema per tenant; database per tenant (strengths and costs: RLS is cheapest and allows operator reporting but one missed policy leaks everything; schema per tenant multiplies migrations; database per tenant has the highest operating cost) | The measurements of 12.3 and the attack suite |
| 0002-tenant-context-and-pooling | D2 | Transaction-local `set_config`; session-level setting reset by the pool; one database role per tenant | ISO-20 |
| 0003-money-and-proration | D4, D5, D6, D17 | Floats; decimal types; integer minor units; arrears versus advance billing; proration by seconds versus by whole days | The worked examples of 8.2 and 8.3 |
| 0004-identity-model | D7, D8 | The three options of section 10.1 | AT-R03-4, ISO-12 to ISO-16 |
| 0005-webhook-handling | D10 | Process inline; store the raw event first and process in a second transaction; queue | AT-R09, AT-R10 |
| 0006-billing-trigger | D9 | A worker loop with idempotent steps; an internal HTTP endpoint called by a scheduler; a database job scheduler | AT-R07-1 to AT-R07-3 |