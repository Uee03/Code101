---
track: supabase
level: 201
phase: 3
phase_name: functions-realtime-and-ship
lesson: 07
title: "Edge Functions"
time: 85 min
prerequisites: [supabase.201.2.04, supabase.201.2.06]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", supabase_server: "1.x (npm:@supabase/server@1)", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/07-edge-functions/
assets: []
---

# 07. Edge Functions

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Write, serve locally and (in outline) deploy an Edge Function in TypeScript on Deno.
- Explain what `verify_jwt` checks, what `withSupabase({ auth: 'user' })` adds, and why both exist.
- Run database queries as the caller (RLS applies) and know when `supabaseAdmin` would skip it.
- Keep secrets out of code and protect a webhook endpoint with an HMAC signature.

## Recap
1. Which claim lets your hook-added role reach a policy, and what makes it stale? <details><summary>Answer</summary>`user_role`, read with `auth.jwt()`; it is only recomputed when a new token is issued.</details>
2. Why not authorize on `user_metadata`? <details><summary>Answer</summary>Users can edit it.</details>
3. What does a `security definer` function bypass? <details><summary>Answer</summary>RLS, because it runs with the owner's privileges.</details>

## Why it matters
Sometimes the work does not belong in the database or in the browser: calling a payment provider, receiving a webhook, sending an e-mail, any code that needs a secret. A **serverless function** is a small piece of server code that runs on demand and costs nothing while idle. Supabase **Edge Functions** run TypeScript on **Deno** (a secure JavaScript and TypeScript runtime that denies file, network and environment access unless allowed) close to your users, next to the same Auth and database. Think of it as a vending machine in your shop's lobby: small, standing ready, and locked unless a customer has the right coin.

## What you will build
Two functions. `team-summary` takes a team id and returns task counts per status, queried **as the signed-in caller**, so RLS decides what they can count. `signed-webhook` accepts calls from other servers and only believes those that carry a valid HMAC signature of the body.

## Before you start
- Time: about 85 minutes. Lessons 01 to 06 finished (stack running, migrations applied, `scripts/lib.mjs`, both keys in `.env`). Delete leftover exercise migrations first.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/07-edge-functions/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: lessons 01 to 06. The pack repeats `scripts/lib.mjs` so the folder runs alone.
- You do **not** need to install Deno: the local stack runs functions in a container (`supabase functions serve`). Install Deno only if you want editor support.

## Steps

### Step 1. Add a webhook secret
Make a random value (Node is enough):
```powershell
node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"
```
Expected result: 64 hexadecimal characters. Use it as `WEBHOOK_SECRET` in **two** files: the project `.env` (read by the script, which plays the third-party caller) and `supabase/functions/.env` (read by the function). The function file is not the same file: Edge Functions read secrets from `supabase/functions/.env`.

**File: `.env.example`**
```text
# Local development only. Copy this file to .env and fill in the values printed by: npx supabase status
SUPABASE_URL=http://127.0.0.1:54321
SUPABASE_PUBLISHABLE_KEY=paste-the-publishable-key-here
# The secret key skips every policy. Use it only in scripts on your own machine, never in a browser app, never in Git.
SUPABASE_SECRET_KEY=paste-the-secret-key-here
# Lesson 07: the shared secret that signs webhook calls. Use the same value in supabase/functions/.env.
WEBHOOK_SECRET=change-me-local-only
```

**File: `supabase/functions/.env.example`**
```text
# Copy to supabase/functions/.env (Git ignores it). The local stack loads it when it starts.
WEBHOOK_SECRET=change-me-local-only
```
Copy `supabase/functions/.env.example` to `supabase/functions/.env` and put your random value in both `.env` files. `.gitignore` already lists `supabase/functions/.env` (lesson 01). Never commit either `.env`.

### Step 2. Create the team-summary function
Each function has its own folder with `index.ts` and its own `deno.json`. (`npx supabase functions new team-summary --auth user` generates a folder with starter code; we write the files by hand.) `deno.json` maps the short name `@supabase/server` to the npm package, so imports stay readable and each function pins its own dependency.

**File: `supabase/functions/team-summary/deno.json`**
```json
{
  "imports": {
    "@supabase/server": "npm:@supabase/server@1"
  }
}
```

**File: `supabase/functions/team-summary/index.ts`**
```typescript
import { withSupabase } from '@supabase/server';

export default {
  fetch: withSupabase({ auth: 'user' }, async (req, ctx) => {
    if (req.method !== 'POST') {
      return Response.json({ error: 'Use POST' }, { status: 405 });
    }

    const body = await req.json().catch(() => null);
    const teamId = typeof body?.team_id === 'string' ? body.team_id : null;
    if (!teamId) {
      return Response.json({ error: 'team_id is required' }, { status: 400 });
    }

    // ctx.supabase runs as the signed-in caller, so the policies of lesson 04 apply.
    const { data, error } = await ctx.supabase.from('tasks').select('status').eq('team_id', teamId);
    if (error) {
      return Response.json({ error: error.message }, { status: 400 });
    }

    const counts: Record<string, number> = { todo: 0, doing: 0, done: 0 };
    for (const row of data ?? []) {
      counts[row.status] += 1;
    }

    return Response.json({ team_id: teamId, counts, caller: ctx.userClaims?.id ?? null });
  }),
};
```

### Step 3. Create the signed-webhook function
**File: `supabase/functions/signed-webhook/deno.json`**
```json
{
  "imports": {
    "@supabase/server": "npm:@supabase/server@1"
  }
}
```

**File: `supabase/functions/signed-webhook/index.ts`**
```typescript
import { withSupabase } from '@supabase/server';

const encoder = new TextEncoder();

function hexToBytes(hex: string): Uint8Array | null {
  if (hex.length % 2 !== 0 || !/^[0-9a-f]*$/i.test(hex)) {
    return null;
  }
  const bytes = new Uint8Array(hex.length / 2);
  for (let i = 0; i < bytes.length; i += 1) {
    bytes[i] = parseInt(hex.slice(i * 2, i * 2 + 2), 16);
  }
  return bytes;
}

async function isValidSignature(secret: string, body: string, signatureHex: string): Promise<boolean> {
  const signature = hexToBytes(signatureHex);
  if (!signature) {
    return false;
  }
  const key = await crypto.subtle.importKey(
    'raw',
    encoder.encode(secret),
    { name: 'HMAC', hash: 'SHA-256' },
    false,
    ['verify'],
  );
  // verify() compares in constant time, so the answer does not leak how many bytes matched.
  return crypto.subtle.verify('HMAC', key, signature, encoder.encode(body));
}

export default {
  // Callers are other servers, not signed-in users, so the caller proves itself with a signature.
  fetch: withSupabase({ auth: 'none' }, async (req) => {
    const secret = Deno.env.get('WEBHOOK_SECRET');
    if (!secret) {
      return Response.json({ error: 'Webhook secret is not configured' }, { status: 500 });
    }

    const body = await req.text();
    const signature = req.headers.get('x-signature') ?? '';
    if (!(await isValidSignature(secret, body, signature))) {
      return Response.json({ error: 'Bad signature' }, { status: 401 });
    }

    return Response.json({ received: true, bytes: body.length });
  }),
};
```

### Step 4. Configure the two functions
Merge these keys into `supabase/config.toml`.

**File: `supabase/config.toml` (excerpt: the keys this lesson adds)**
```toml
# Excerpt: the keys this lesson adds to your generated file.
[functions.team-summary]
verify_jwt = true

[functions.signed-webhook]
verify_jwt = false
```
`verify_jwt = true` is the default; we write it to make the choice visible. The webhook cannot send a Supabase user token, so for it `verify_jwt` is off, and the signature check inside the function takes over. **Turning `verify_jwt` off on a function that reads or writes data without checking the caller yourself is a vulnerability.**

### Step 5. Write the script
**File: `scripts/07-invoke.mjs`**
```javascript
import { createHmac } from 'node:crypto';
import { adminClient, newUser } from './lib.mjs';

const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;
const secret = process.env.WEBHOOK_SECRET;

if (!secret) {
  console.error('Missing WEBHOOK_SECRET. Add it to .env and to supabase/functions/.env.');
  process.exit(1);
}

const admin = adminClient();
const alice = await newUser(admin, 'alice');

const created = await alice.client.rpc('create_team', { team_name: 'Docs team' });
const teamId = created.data;
await alice.client.from('tasks').insert({ team_id: teamId, title: 'Write docs' });

const summary = await alice.client.functions.invoke('team-summary', { body: { team_id: teamId } });
if (summary.error) {
  console.error('team-summary failed:', summary.error.message);
  process.exit(1);
}
const counts = summary.data.counts;
console.log(`Team summary: todo=${counts.todo} doing=${counts.doing} done=${counts.done}`);

const noUser = await fetch(`${url}/functions/v1/team-summary`, {
  method: 'POST',
  headers: { apikey: key, 'Content-Type': 'application/json' },
  body: JSON.stringify({ team_id: teamId }),
});
console.log('Summary without a user session:', noUser.status);

async function callWebhook(sign) {
  const body = JSON.stringify({ event: 'task.created' });
  const response = await fetch(`${url}/functions/v1/signed-webhook`, {
    method: 'POST',
    headers: { apikey: key, 'Content-Type': 'application/json', 'x-signature': sign(body) },
    body,
  });
  return { status: response.status, json: await response.json() };
}

const good = await callWebhook((body) => createHmac('sha256', secret).update(body).digest('hex'));
console.log('Webhook with a good signature:', good.status, JSON.stringify(good.json));

const bad = await callWebhook(() => '00'.repeat(32));
console.log('Webhook with a bad signature:', bad.status);
```
The `apikey` header is sent to the webhook only because the **local** gateway may ask for one; a hosted project does not need it for a function with `verify_jwt = false`, and a real provider would not send it.

## Run it
You need two terminals in `supabase-201`. **Terminal 1** serves the functions and keeps running:
```powershell
npx supabase functions serve --env-file supabase/functions/.env
```
Expected output (typical): a line saying the functions are being served at `http://127.0.0.1:54321/functions/v1/<function-name>`, then it waits and reloads when you save a file. **Terminal 2** runs the script.

**Predict first:** the second call goes to `team-summary` with the publishable key but no user session. Will it return 200? What do you expect for the bad webhook signature?

```powershell
node --env-file=.env scripts/07-invoke.mjs
```
Expected output:
```text
Team summary: todo=1 doing=0 done=0
Summary without a user session: 401
Webhook with a good signature: 200 {"received":true,"bytes":24}
Webhook with a bad signature: 401
```
Stop the server in terminal 1 with Ctrl+C.

## How it works
- **Runtime.** An Edge Function is a TypeScript module that exports an object with a `fetch(request)` handler returning a `Response`, the same Web APIs you know from browsers (`Request`, `Response`, `fetch`, `crypto.subtle`, `TextEncoder`). Deno runs it in a sandbox. Imports use `npm:` or `jsr:` specifiers, or short names mapped in `deno.json`.
- **Two layers of authentication** (from the docs). The platform **`verify_jwt` check** runs *before* your code: with it on, a request must carry a valid JWT (or, for migration compatibility, an API key) or it is rejected with 401. Then **your handler** decides what to do with the credentials. `withSupabase({ auth: 'user' })` requires a valid *user* JWT on `Authorization`, verified against the project's signing keys, and gives the handler `ctx.userClaims` (identity from the verified token) and `ctx.supabase`, a client that sends the caller's token, so **RLS applies**. That is why the unauthenticated call is refused (401) even though the publishable key is valid: a key says "which project", not "which user". Never trust a token you only decoded.
- **`ctx.supabase` vs `ctx.supabaseAdmin`.** `ctx.supabase` acts as the caller. `ctx.supabaseAdmin` uses the secret key and **bypasses RLS**: use it only for work the caller may not do themselves, and then filter by the caller's id yourself. A handler that queries a shared table through `supabaseAdmin` without such a filter returns everybody's rows.
- **`auth: 'none'` + signature.** External providers cannot send a Supabase token. They sign the body with a shared secret. The function recomputes the **HMAC** (hash-based message authentication code, a keyed fingerprint) and compares it with the header using `crypto.subtle.verify`, which compares in constant time. A signature proves the body came from someone who knows the secret and has not been changed. For production add a timestamp inside the signed payload and reject old ones, otherwise a recorded request can be **replayed**; Supabase's own HTTP hooks follow the Standard Webhooks specification (`webhook-id`, `webhook-timestamp`, `webhook-signature`) for that reason.
- **CORS.** A browser only lets a page call another origin if the server answers the **preflight** `OPTIONS` request with the right `Access-Control-*` headers. The `withSupabase` wrapper answers preflight and adds the headers for you, which is why `team-summary` contains no CORS code. Without the wrapper, import the header list from the SDK (`import { corsHeaders } from 'npm:@supabase/supabase-js@^2/cors'`) and return it for `OPTIONS` and with every response.
- **Secrets.** Locally they come from `supabase/functions/.env`; in a hosted project you set them with `npx supabase secrets set --env-file <file>` (or `NAME=value`) after `supabase login` and `supabase link`, and list them with `supabase secrets list`. Names cannot start with `SUPABASE_` (reserved: Supabase injects `SUPABASE_URL`, `SUPABASE_PUBLISHABLE_KEYS`, `SUPABASE_SECRET_KEYS` and `SUPABASE_JWKS` for you). Return whether a secret is configured, never its value, and never log it.
- **Deploy** (outline, needs a hosted project): `npx supabase functions deploy team-summary` bundles and publishes one function; with no name it deploys all. It uses Docker, or `--use-api` to bundle on the server side. `--no-verify-jwt` overrides the config key, so avoid it in scripts you share. The address becomes `https://<project-ref>.supabase.co/functions/v1/team-summary`.

> **Why this, not that.**
> *Edge Function vs database function (RPC).* Use a database function for work on your own tables that must be transactional; use an Edge Function for secrets, third-party APIs, webhooks, anything that is not SQL. An Edge Function cannot share a transaction with your tables.
> *Edge Function vs your own server.* Edge Functions need no servers to run and scale to zero, but have time and memory limits and cold starts, and run in a restricted sandbox. Long jobs, large uploads or special binaries belong elsewhere.
> *`withSupabase` vs hand-written checks.* The wrapper verifies the token, builds the clients, and handles CORS in one tested place. Hand-written code (`createClient` with the request's `Authorization` header, then `getClaims()`) works too and shows what happens underneath; you take over responsibility for each check.
> *Signature vs shared bearer token for webhooks.* A bearer token in a header is simple, but anyone who sees one request can reuse it. A signature binds the secret to each body.

**Common misconception:** "`verify_jwt` is enough to secure my function." It only checks that *a* token or key is present and valid. It does not know which rows this caller may see. Authorize inside the function, or use a client that carries the caller's token.

## Try it
Starter: `exercise/starter/supabase/functions/whoami/` (copy the whole folder into `supabase/functions`).
1. **Guided.** Finish `whoami/index.ts` so it returns the caller's `id`, `email` and `role` from `ctx.userClaims`. Test it by adding two lines to `scripts/07-invoke.mjs`: `const who = await alice.client.functions.invoke('whoami');` and `console.log('Who am I:', who.data.email === alice.email, who.data.role);`. Expected output: `Who am I: true authenticated`.
2. **Change.** Call `whoami` with `fetch` and only the publishable key (no user token). What status do you get, and which layer refused it?
3. **Stretch (optional).** Add replay protection to `signed-webhook`: the caller also sends `x-timestamp`, signs `timestamp + "." + body`, and the function refuses timestamps older than five minutes. Sketch the checks in order.

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/functions/whoami/index.ts`**
```typescript
import { withSupabase } from '@supabase/server';

export default {
  fetch: withSupabase({ auth: 'user' }, async (_req, ctx) => {
    return Response.json({
      id: ctx.userClaims?.id ?? null,
      email: ctx.userClaims?.email ?? null,
      role: ctx.userClaims?.role ?? null,
    });
  }),
};
```
and the same `deno.json` as the other functions. Rung 2: status `401`, refused by the `withSupabase` check (the platform `verify_jwt` check may accept an API key, but the handler requires a user token). Rung 3: parse `x-timestamp` as a number; refuse (401) when it is missing or differs from `Date.now() / 1000` by more than 300 seconds; compute the HMAC over `` `${timestamp}.${body}` ``; verify; only then handle the body. Reject before parsing the body as JSON.

</details>

## Check yourself
1. What does `verify_jwt = false` change, and what must you add in return? <details><summary>Answer</summary>The platform no longer requires a JWT before your code runs, so your code must authenticate the caller itself (here: a signature).</details>
2. Why does `ctx.supabase` respect RLS but `ctx.supabaseAdmin` not? <details><summary>Answer</summary>`ctx.supabase` sends the caller's token; `supabaseAdmin` uses the secret key, which bypasses RLS.</details>
3. Where do local and hosted Edge Function secrets live? <details><summary>Answer</summary>Locally in `supabase/functions/.env`; hosted with `supabase secrets set` or the Dashboard.</details>
4. Why compare signatures with `crypto.subtle.verify` rather than `===`? <details><summary>Answer</summary>It compares in constant time; a plain comparison can leak how much matched through timing.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Webhook secret is not configured` (HTTP 500) | `WEBHOOK_SECRET` is missing in `supabase/functions/.env` or the function was not restarted | Create the file; restart `functions serve` |
| Webhook returns `Bad signature` for the good call | The two `.env` files hold different secrets, or the body was changed after signing | Use one value; sign the exact string you send |
| `team-summary` returns 401 for a signed-in user | The user token was not sent (for example a plain `fetch` without `Authorization`) | Use `supabase.functions.invoke`, which adds it |
| A browser call fails with a CORS error (typical) | Preflight failed: no `withSupabase`, no manual CORS headers | Use the wrapper, or return `corsHeaders` for `OPTIONS` and every response |
| `Failed to resolve @supabase/server` or similar at start-up (typical) | `deno.json` is missing or has a typo | Put `deno.json` in the function's folder as shown |
| The function does not appear or does not reload | `functions serve` is not running, or Docker is down | Start it in its own terminal |
| `Missing WEBHOOK_SECRET.` (our script) | Not in the project `.env` | Add it there too |

## Best practice
Keep `verify_jwt` on unless the function authenticates callers another way, query as the caller with RLS by default, reserve the admin client for work that must cross policies, and keep secrets in the platform's secret store. Source: Supabase, "Securing Edge Functions" https://supabase.com/docs/guides/functions/auth

## Going further
- Edge Functions quickstart: https://supabase.com/docs/guides/functions/quickstart
- Environment variables and secrets: https://supabase.com/docs/guides/functions/secrets
- CORS for browser calls: https://supabase.com/docs/guides/functions/cors
- Deno documentation: https://docs.deno.com
- The Tasks and Teams platform has the same "who is calling" question in its API: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You wrote and served two Edge Functions with their own `deno.json`.
- You separated the platform `verify_jwt` check from authorization inside the handler.
- You queried as the caller so RLS applied, and kept the admin client out of reach.
- You protected a webhook with an HMAC signature and kept secrets in env files.

## Next lesson
08. Realtime: Presence and Broadcast: show who is online and send live messages, with authorization on private channels.
