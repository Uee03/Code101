---
track: supabase
level: 101
phase: 2
phase_name: auth-and-security
lesson: 04
title: "Auth: sign up and sign in"
time: 45 min
prerequisites: [supabase.101.1.03]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-2-auth-and-security/04-auth-sign-up-and-sign-in/
assets: []
---

# 04. Auth: sign up and sign in

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Create a user with an e-mail and password, sign in and sign out with `supabase-js`.
- Explain what a session, an access token and a JWT are, in everyday words.
- Say where users are stored and why you never write to that table yourself.
- Predict what the API says when the password is wrong.

## Recap
1. What does the `{ data, error }` result of a call contain when the call failed? <details><summary>Answer</summary>`data` is `null` and `error` has a `code` and a `message`.</details>
2. Which database role does a request without a signed-in user get? <details><summary>Answer</summary>`anon`.</details>

## Why it matters
Picture a concert. At the entrance you show your ticket and get a wristband. For the rest of the night nobody asks for the ticket again; they look at the wristband, and it has a printed expiry time. **Supabase Auth** is that entrance. You prove who you are once (e-mail and password), you get a **session**, and the session contains a wristband called the **access token**. Every later request carries the wristband, and the database can read from it *which user is asking*. That is what makes per-user rules (lesson 05) possible.

## What you will build
A script that signs a new user up, signs out, tries a wrong password, signs in correctly and asks the server who it is.

## Before you start
- Time: about 45 minutes. Lessons 01 to 03 finished and the stack running (`npx supabase status`).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-2-auth-and-security/04-auth-sign-up-and-sign-in/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example`, `.env`.

## Steps

### Step 1. Look at the Auth settings (read only)
Open Studio, then **Authentication** in the sidebar. You will find the list of **Users** (empty at first) and a section for sign-in methods (**Providers** or similar), where **Email** is on. These settings come from `supabase/config.toml`. Open that file and find these keys. This is a tour, you change nothing:

```toml
[auth]
enable_signup = true

[auth.email]
enable_confirmations = false
```
`enable_signup = true` lets new users register. `enable_confirmations = false` means a new user does not have to click a link in an e-mail first; that keeps local development quick. On a real project you switch confirmations **on** so that nobody can register with someone else's address. (With confirmations on, the local stack puts the mail in Mailpit at `http://127.0.0.1:54324`.)

### Step 2. Write the script
Create `scripts/04-auth.mjs`.

**File: `scripts/04-auth.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const email = `reader-${Date.now()}@example.com`;
const password = 'correct-horse-battery';

const signUp = await supabase.auth.signUp({ email, password });
if (signUp.error) {
  console.error('Sign up failed:', signUp.error.message);
  process.exit(1);
}
console.log('Signed up:', signUp.data.user.email === email);
console.log('Session after sign up:', signUp.data.session !== null);

await supabase.auth.signOut();
const afterSignOut = await supabase.auth.getSession();
console.log('Session after sign out:', afterSignOut.data.session !== null);

const wrong = await supabase.auth.signInWithPassword({ email, password: 'not-the-password' });
console.log('Wrong password:', wrong.error ? wrong.error.message : 'accepted');

const signIn = await supabase.auth.signInWithPassword({ email, password });
console.log('Signed in:', signIn.error === null);
console.log('Token has three parts:', signIn.data.session.access_token.split('.').length === 3);

const me = await supabase.auth.getUser();
console.log('The server says I am:', me.data.user.email === email);

await supabase.auth.signOut();
```

## Run it
**Predict first:** which of the seven lines will print `false`? (There is exactly one.)

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/04-auth.mjs
```
Expected output:
```text
Signed up: true
Session after sign up: true
Session after sign out: false
Wrong password: Invalid login credentials
Signed in: true
Token has three parts: true
The server says I am: true
```
Now open Studio, **Authentication, Users**: a user like `reader-1764...@example.com` is listed. Each run adds one more, because the e-mail contains the current time. You can also look at them with SQL: open the SQL Editor and run `select id, email, created_at from auth.users order by created_at;`.

## How it works
- `createClient(..., { auth: { persistSession: false, autoRefreshToken: false } })`: in a browser, `supabase-js` stores the session in local storage and refreshes it by a timer. A script that runs once should not keep a timer alive, or Node would never exit. These two options switch both off. (Lesson 08's browser app uses the defaults.)
- `signUp({ email, password })` asks Auth to create the user. Auth stores only a **hash** of the password (a one-way scrambled form), never the password itself. Because confirmations are off locally, the answer already contains a **session**.
- A **session** is "this user is signed in on this device". It holds an **access token** (the wristband, valid for one hour by default: `jwt_expiry = 3600` seconds in `config.toml`) and a **refresh token** (a longer-lived voucher that gets a new access token without asking for the password again).
- The access token is a **JWT** (JSON Web Token): three parts separated by dots, `header.payload.signature`. The payload is readable data such as the user id (`sub`) and the role (`authenticated`). The signature proves that Supabase issued it and nobody changed it. You can read a JWT but you cannot forge one without the project's signing key.
- `signOut()` removes the session on the client (and tells the server). `getSession()` then returns no session.
- `getUser()` is the safe question "who am I?": it asks the Auth server. The `Wrong password` message, `Invalid login credentials`, is deliberately vague: it does not reveal whether the e-mail exists.
- Users live in the table `auth.users`, in the separate `auth` schema that belongs to the Auth service. Never insert, update or delete there yourself; use the Auth functions. Your own tables refer to users by their `id`.

**Common misconception:** "the JWT is encrypted, so nobody can read it." It is signed, not encrypted: anyone who holds it can read the payload. Treat a token like a house key: do not paste it into logs, chats or screenshots. This script prints only `true` or `false` for that reason.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy it into `scripts`).
1. **Guided.** Do TODO 1 and 2: decode the payload of the access token and print the `role` and `aud` claims. Expected output: `role: authenticated`, `aud: authenticated`, and `sub is the user id: true`.
2. **Change.** Do TODO 3: sign up a second time with the same e-mail. Predict first what Auth answers.
3. **Stretch (optional).** Your real app should ask for stronger passwords and block too many attempts. Where in Studio or `config.toml` would you look for such settings, and what would a user notice? Write two sentences. (Hint: search `config.toml` for `rate_limit`.)

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const email = `jwt-${Date.now()}@example.com`;
const password = 'correct-horse-battery';

const { data, error } = await supabase.auth.signUp({ email, password });
if (error) {
  console.error('Sign up failed:', error.message);
  process.exit(1);
}

const payloadPart = data.session.access_token.split('.')[1];
const claims = JSON.parse(Buffer.from(payloadPart, 'base64url').toString('utf8'));

console.log('role:', claims.role);
console.log('aud:', claims.aud);
console.log('sub is the user id:', claims.sub === data.user.id);

const again = await supabase.auth.signUp({ email, password });
console.log('second sign up:', again.error ? again.error.message : 'accepted');
```
Expected output (the last line is a typical message):
```text
role: authenticated
aud: authenticated
sub is the user id: true
second sign up: User already registered
```
`base64url` is the text format JWT parts use. `sub` ("subject") is the user's id: the same id you see in the Users list. A second sign-up with the same address is refused because e-mails are unique. With e-mail confirmations switched on, Auth hides this fact to protect privacy, so do not rely on the message text in your app.

</details>

## Check yourself
1. What are the three dot-separated parts of a JWT? <details><summary>Answer</summary>Header, payload and signature.</details>
2. Why does the wrong-password message not say "no such user"? <details><summary>Answer</summary>So attackers cannot learn which e-mail addresses are registered.</details>
3. The script passes `persistSession: false`. What would happen in a plain Node script if you left both options at their defaults after signing in? <details><summary>Answer</summary>The refresh timer would probably keep the process running, so it would not exit by itself.</details>
4. Where are users stored, and may you edit that table? <details><summary>Answer</summary>In `auth.users`; no, use the Auth API.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Sign up failed: ...` followed by a message about the password, such as `Password should be at least 6 characters` (typical message) | The password is too short for the project's rules | Use a longer password; the script's `correct-horse-battery` is fine |
| `Sign up failed: Signups not allowed for this instance` (typical message) | `enable_signup` is `false` in `config.toml` | Set it to `true` and run `npx supabase stop`, then `npx supabase start` |
| The script never ends | `persistSession: false, autoRefreshToken: false` was left out | Put the options back as in Step 2 |
| `Session after sign up: false` | E-mail confirmations are on, so the user must confirm first | Open Mailpit (`http://127.0.0.1:54324`), click the link, then sign in; or set `enable_confirmations = false` locally |
| `TypeError: Cannot read properties of null (reading 'access_token')` (typical message) | `signIn.data.session` is `null` because sign-in failed | Print `signIn.error` and fix the cause (wrong password or unconfirmed e-mail) |
| `node: .env: not found` (typical message) | Wrong folder | `cd` to `supabase-101` |

## Best practice
Authenticate on the server of record: ask `getUser()` (or verify the JWT) when a decision matters, and never put the secret key or service role key into client code. Source: Supabase, "Auth" https://supabase.com/docs/guides/auth

## Going further
- JWTs explained: https://supabase.com/docs/guides/auth/jwts
- In [201.06](../../201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks.md) you add your own claims to the token.

## Summary
- You signed a user up, signed out, signed in and asked the server who you are.
- You described the session, access token and JWT as a wristband with a printed expiry.
- You learned that users live in `auth.users` and that passwords are stored hashed.

## Next lesson
05. Row Level Security basics: give each user their own notes, and prove that nobody else can read them.
