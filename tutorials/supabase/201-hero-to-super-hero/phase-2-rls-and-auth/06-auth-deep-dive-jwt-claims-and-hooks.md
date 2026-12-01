---
track: supabase
level: 201
phase: 2
phase_name: rls-and-auth
lesson: 06
title: "Auth deep dive: JWT claims and hooks"
time: 80 min
prerequisites: [supabase.201.2.04, supabase.201.2.05]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks/
assets: []
---

# 06. Auth deep dive: JWT claims and hooks

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Read the claims of an access token and say which ones you can trust for authorization.
- Explain the difference between `app_metadata` and `user_metadata`, and why policies must not trust the second.
- Write a Custom Access Token Hook that adds a claim, with the exact input and output of the hook.
- Use the claim in a policy, and explain why the claim changes only when a new token is issued.

## Recap
1. Which assertion do you use when a `using` clause hides rows from an update? <details><summary>Answer</summary>`is_empty` over the statement with `returning`.</details>
2. Why does `set local role authenticated` matter in a pgTAP test? <details><summary>Answer</summary>Without it the test runs with RLS bypassed.</details>
3. Where are users stored? <details><summary>Answer</summary>In `auth.users`, managed by the Auth service.</details>

## Why it matters
A festival wristband tells the staff three things at a glance: who you are, which area you may enter and when it expires. Staff do not phone the office for every door. The **access token** (a JWT) is that wristband. Everything in Supabase (the Data API, Storage, Realtime, Edge Functions) reads the same token, so what you put into it, and what you refuse to trust in it, decides your security. A **hook** lets you add your own printed line to the wristband, such as "support staff".

## What you will build
Migration 5: a `user_roles` table, a `custom_access_token_hook` function that adds a `user_role` claim to every token, the `config.toml` switch that turns the hook on, and a policy that lets support staff read all teams. A script shows the claim appear after the role is assigned, and shows a user failing to give themselves the role through `user_metadata`.

## Before you start
- Time: about 80 minutes. Lessons 01 to 05 finished (migrations 1 to 4, `lib.mjs`, the stack running, `.env` with both keys). Delete leftover exercise migrations first.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: lessons 01 to 05, including `scripts/lib.mjs` (the pack repeats it so the folder runs alone).

## Steps

### Step 1. Read a token
An access token has three parts, `header.payload.signature`. The payload of a Supabase access token holds claims like these (illustrative values, not from a real run):

```json
{
  "iss": "http://127.0.0.1:54321/auth/v1",
  "aud": "authenticated",
  "exp": 1765000000,
  "iat": 1764996400,
  "sub": "8ccaa7af-909f-44e7-84cb-67cdccb56be6",
  "role": "authenticated",
  "aal": "aal1",
  "session_id": "4b938a09-5372-4177-a314-cfa292099ea2",
  "email": "sam@example.com",
  "phone": "",
  "is_anonymous": false,
  "app_metadata": { "provider": "email" },
  "user_metadata": {},
  "amr": [ { "method": "password", "timestamp": 1764996400 } ]
}
```
| Claim | Meaning |
|---|---|
| `iss`, `aud` | Who issued the token, and for whom (`authenticated`) |
| `exp`, `iat` | Expiry and issue time (seconds since 1970); `exp - iat` is the lifetime |
| `sub` | The user id: what `auth.uid()` returns |
| `role` | The **database role** PostgREST switches to: `anon` or `authenticated` (never put your own role names here) |
| `aal`, `amr` | Authentication assurance level and the methods used (`password`, `otp`, `totp` ...) |
| `session_id` | The session this token belongs to |
| `app_metadata` | Data **only the server** can change (service role or Auth admin API): safe for authorization |
| `user_metadata` | Data the **user can edit** with `auth.updateUser`: never use it in policies |

### Step 2. Know how a token is checked
Every service verifies the token's **signature** before it trusts any claim. Supabase supports two kinds of signing key: a legacy shared secret (HS256, the verifier needs the same secret) and newer **asymmetric signing keys** (for example ES256), where the Auth server signs with a private key and everybody else verifies with a public key published at `<project url>/auth/v1/.well-known/jwks.json` (a **JWKS**, a JSON Web Key Set). Asymmetric keys let your own backend verify tokens without holding a secret. In code:
- On a **server**, verify the token before you use it: in `supabase-js`, `supabase.auth.getClaims()` verifies the signature (using the JWKS for asymmetric keys) and returns the claims; `supabase.auth.getUser()` asks the Auth server. Never merely *decode* a token and trust it.
- In a **browser**, `getSession()` only reads what is in storage. It is fine for showing "signed in as ...", never for deciding access.
- The database trusts the token because PostgREST verified it. Your policies can then read it with `auth.uid()` and `auth.jwt()`.

### Step 3. Write the migration
A **Custom Access Token Hook** is a Postgres function that Auth calls just before it issues a token. It receives the planned claims in a JSON `event` and returns them, changed. Required claims (`iss`, `aud`, `exp`, `iat`, `sub`, `role`, `aal`, `session_id`, `email`, `phone`, `is_anonymous`) must stay, or Auth returns an error.

Input shape (from the official docs, abridged): `{ "user_id": "<uuid>", "claims": { ... }, "authentication_method": "password" }`. Output shape: the same object with a changed `claims` (or `{ "error": { "http_code": 403, "message": "..." } }` to refuse the sign-in).

**Folder: `supabase-201`**
```powershell
npx supabase migration new custom_access_token_hook
```
**File: `supabase/migrations/<timestamp>_custom_access_token_hook.sql`** (the pack calls it `20260201000005_custom_access_token_hook.sql`)
```sql
-- Lesson 06: a global role claim, added to every access token by a Custom Access Token Hook.
create type public.app_role as enum ('support', 'auditor');

create table public.user_roles (
  user_id uuid primary key references auth.users (id) on delete cascade,
  role public.app_role not null
);

alter table public.user_roles enable row level security;
revoke all on table public.user_roles from anon, authenticated;

-- The Auth service (database role supabase_auth_admin) reads this table when it builds a token.
grant select on table public.user_roles to supabase_auth_admin;

create policy "Auth service reads roles"
  on public.user_roles
  for select
  to supabase_auth_admin
  using (true);

-- Trusted server-side code (the service role) manages roles. Clients cannot.
grant select, insert, update, delete on table public.user_roles to service_role;

create function public.custom_access_token_hook(event jsonb)
returns jsonb
language plpgsql
stable
set search_path = ''
as $$
declare
  claims jsonb := event -> 'claims';
  assigned public.app_role;
begin
  select role into assigned
  from public.user_roles
  where user_id = (event ->> 'user_id')::uuid;

  if assigned is null then
    claims := jsonb_set(claims, '{user_role}', 'null'::jsonb);
  else
    claims := jsonb_set(claims, '{user_role}', to_jsonb(assigned));
  end if;

  return jsonb_set(event, '{claims}', claims);
end;
$$;

grant usage on schema public to supabase_auth_admin;
grant execute on function public.custom_access_token_hook(jsonb) to supabase_auth_admin;
revoke execute on function public.custom_access_token_hook(jsonb) from authenticated, anon, public;

-- Support staff may read every team. Policies are combined with OR, so this only adds access.
create policy "Support staff read all teams"
  on public.teams
  for select
  to authenticated
  using ((select auth.jwt() ->> 'user_role') = 'support');
```

### Step 4. Turn the hook on
Open `supabase/config.toml` and add these keys (merge them into your generated file; `[auth]` already exists there, so put `jwt_expiry` into it and do not create a second `[auth]` section).

**File: `supabase/config.toml` (excerpt: the keys this lesson adds)**
```toml
# Excerpt: the keys this lesson adds to your generated file.
[auth]
jwt_expiry = 3600

[auth.hook.custom_access_token]
enabled = true
uri = "pg-functions://postgres/public/custom_access_token_hook"
```
`uri` has the form `pg-functions://<database>/<schema>/<function>`. Configuration is read at start-up, so restart the stack and rebuild the database:

```powershell
npx supabase stop
npx supabase start
npx supabase db reset
```
Expected result (typical): no errors. (Hosted projects set the same hook in the Dashboard under Authentication, Hooks.)

The tests of lesson 05 must still pass with the hook switched on:
```powershell
npx supabase test db
```
Expected output (typical; not yet run):
```text
supabase/tests/rls_teams_tasks_test.sql .. ok
All tests successful.
Result: PASS
```

### Step 5. Write the script
**File: `scripts/06-claims.mjs`**
```javascript
import { adminClient, newUser } from './lib.mjs';

function claimsOf(token) {
  return JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString('utf8'));
}

const admin = adminClient();
const sam = await newUser(admin, 'sam');
const owner = await newUser(admin, 'owner');

await owner.client.rpc('create_team', { team_name: 'Private team' });

console.log('user_role before:', claimsOf(sam.token).user_role);

const before = await sam.client.from('teams').select('name');
console.log('Sam sees the private team before:', before.data.some((team) => team.name === 'Private team'));

const assign = await admin.from('user_roles').insert({ user_id: sam.id, role: 'support' });
console.log('Admin assigns support:', assign.error ? assign.error.message : 'ok');

const refreshed = await sam.client.auth.refreshSession();
console.log('user_role after refresh:', claimsOf(refreshed.data.session.access_token).user_role);

const after = await sam.client.from('teams').select('name');
console.log('Sam sees the private team after:', after.data.some((team) => team.name === 'Private team'));

await owner.client.auth.updateUser({ data: { user_role: 'support' } });
const forged = await owner.client.auth.refreshSession();
const forgedClaims = claimsOf(forged.data.session.access_token);
console.log('Owner user_metadata says:', forgedClaims.user_metadata.user_role);
console.log('Owner user_role claim says:', forgedClaims.user_role);
```
The script decodes the token only to **print** it; no decision depends on that.

## Run it
**Predict first:** right after the admin inserts Sam's role, does Sam's *current* token already contain `support`? When will it?

```powershell
node --env-file=.env scripts/06-claims.mjs
```
Expected output:
```text
user_role before: null
Sam sees the private team before: false
Admin assigns support: ok
user_role after refresh: support
Sam sees the private team after: true
Owner user_metadata says: support
Owner user_role claim says: null
```

## How it works
- The hook runs **every time a token is issued**: sign-in and token refresh. Sam's old token was a snapshot; only after `refreshSession()` did Auth run the hook again and print `user_role: support`. So **claims go stale**: a revoked role stays valid until the token expires (`jwt_expiry`, 3600 seconds by default; refresh happens about once per lifetime). Keep lifetimes short for powerful claims, and never use claims for facts that change every minute.
- The policy `(select auth.jwt() ->> 'user_role') = 'support'` reads the claim from the verified token. `auth.jwt()` returns the whole payload as `jsonb`; `->>` extracts one field as text; the `select` wrapper makes it an initPlan, as in lesson 04.
- The owner wrote `support` into **`user_metadata`** (users may edit it) and it appears there, but the claim `user_role` that our hook controls is still `null`. A policy that read `user_metadata` would have let anybody promote themselves. **Rule: authorize only on `app_metadata` or on claims your hook sets from your own tables.**
- Security of the hook itself: `supabase_auth_admin` gets `usage` on the schema, `execute` on the function and `select` on `user_roles` (with its own policy, because RLS is on). Everyone else is revoked. The function is **not** `security definer`: the docs recommend explicit grants over a definer function that would run with the owner's wide privileges. A buggy hook can block all sign-ins, so keep it small, deterministic and test it.
- Postgres functions as hooks run inside the database (no network hop). The alternative is an **HTTP hook**, an endpoint (for example an Edge Function) that receives the event signed with the Standard Webhooks headers and must verify them (lesson 07 shows signature verification); use it when the logic needs outside services.
- Only a global role lives in the token. **Team roles do not**: a user can belong to many teams, memberships change often and a token would be both large and stale. They stay in `team_members` and the helper functions of lesson 04.

> **Why this, not that.**
> *Claims vs a table lookup in the policy.* A claim costs nothing per query but is stale and size-limited; a lookup is always current but costs an indexed read. Use claims for coarse, rarely changing facts (platform staff) and lookups for membership.
> *`app_metadata` vs a roles table + hook.* `app_metadata` is built in (set with the Auth admin API) and ends up in the token; a roles table gives you SQL, constraints, foreign keys and audit, and the hook copies the value into the token. This lesson uses the table.
> *Hook vs policy only.* Without a hook every policy does its own lookup of the role table; with a hook it is read once per token.
> *`getClaims()` vs `getUser()`.* `getClaims()` verifies locally against the published keys and is fast; `getUser()` asks the Auth server and reflects revoked sessions immediately.

**Common misconception:** "if I change a user's role in the table, their next request is authorized differently." Their next request carries the **old** token until it expires or refreshes.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy it into `scripts`).
1. **Guided.** Finish the three TODOs to print the token lifetime and the sign-in method. Expected output: `Token lifetime in seconds: 3600` and `Signed in with: password`.
2. **Change.** Set `jwt_expiry = 900` in `config.toml`, restart the stack and run the script again. What changed, and what is the trade-off of a short lifetime?
3. **Stretch (optional).** You must be able to remove support access *immediately* when someone leaves. List two mechanisms (for example revoking sessions, or a policy that also checks a table) and what each costs.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { adminClient, newUser } from './lib.mjs';

function claimsOf(token) {
  return JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString('utf8'));
}

const user = await newUser(adminClient(), 'lifetime');
const claims = claimsOf(user.token);

console.log('Token lifetime in seconds:', claims.exp - claims.iat);
console.log('Signed in with:', claims.amr[0].method);
```
Expected output:
```text
Token lifetime in seconds: 3600
Signed in with: password
```
Rung 2: the lifetime prints `900`. Shorter tokens make stale claims expire sooner and limit the damage of a leaked token, but clients refresh more often (more Auth traffic, more chances of refresh failures). Rung 3: sign the user out everywhere (revoke their sessions with the Auth admin API) so refresh stops, which still leaves the current token valid until `exp`; or make the policy also check a table (`exists (select 1 from user_roles ...)`), which is always current but costs a lookup per query.

</details>

## Check yourself
1. Which claim does PostgREST use to pick the database role? <details><summary>Answer</summary>`role` (`anon` or `authenticated`).</details>
2. Why must a policy not read `user_metadata`? <details><summary>Answer</summary>Users can edit it themselves, so they could grant themselves any value.</details>
3. A role is revoked in the table. When does the user lose access that depended on the claim? <details><summary>Answer</summary>When their token expires or is refreshed (the hook runs again), unless you also revoke their sessions.</details>
4. Why is the hook function not `security definer`? <details><summary>Answer</summary>Explicit grants to `supabase_auth_admin` are safer than running with the owner's wide privileges.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `user_role before: undefined` | The hook is not enabled: the config keys are missing or the stack was not restarted | Add the `[auth.hook.custom_access_token]` keys, restart with `stop` and `start` |
| Sign-in fails with a database error after the hook was added (typical) | The function raised an error, or `supabase_auth_admin` lacks a grant | Check `grant usage on schema public`, `grant execute`, the table grant and policy |
| `Admin assigns support: permission denied for table user_roles` | `service_role` has no grant, or the script uses the publishable key | Check the grant lines; the admin client needs `SUPABASE_SECRET_KEY` |
| Sam still does not see the team after assignment | The old token is still in use | Call `refreshSession()` or sign in again |
| `permission denied for function custom_access_token_hook` in Auth logs (typical) | Execute was revoked from `supabase_auth_admin` | Grant it back |
| `Could not create sam: ...` | The secret key in `.env` is missing or wrong | Copy it again from `npx supabase status` |

## Best practice
Add authorization data to tokens only through a hook or `app_metadata`, never through `user_metadata`, keep hooks small and covered by tests, and verify tokens before trusting them on servers. Source: Supabase, "Custom Access Token Hook" https://supabase.com/docs/guides/auth/auth-hooks/custom-access-token-hook

## Going further
- Custom claims and role-based access control: https://supabase.com/docs/guides/api/custom-claims-and-role-based-access-control-rbac
- JWTs and signing keys: https://supabase.com/docs/guides/auth/jwts and https://supabase.com/docs/guides/auth/signing-keys
- Tasks and Teams roles in the platform capstone: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You read the claims of an access token and sorted them into trustworthy and untrustworthy.
- You wrote and enabled a Custom Access Token Hook with the right grants.
- You used the claim in a policy and saw it change only after a refresh.
- You showed that a user cannot promote themselves through `user_metadata`.

## Next lesson
07. Edge Functions: run TypeScript on Deno close to your database, verify the caller and protect a webhook with a signature.
