# Security and performance checklist

Review it before every release. Tick an item only when you checked it, not when you assume it.

## Exposure
- [ ] `[api] schemas` lists only schemas you mean to expose (here: `public`, `storage`).
- [ ] Helper functions live in a schema that is not exposed (`private`).
- [ ] New tables, sequences and functions need explicit grants (default privileges revoked).
- [ ] `[api] max_rows` is set to a sensible limit.

## Data access
- [ ] Every table in `public` has Row Level Security on (the guard test proves it).
- [ ] Each role has only the grants it needs; column-level `update` grants where possible.
- [ ] Policies name their role (`to authenticated`) and wrap helpers as `(select auth.uid())`.
- [ ] Columns used by policies are indexed.
- [ ] Every `security definer` function sets `search_path`, is schema-qualified, and has explicit `execute` grants.
- [ ] Policies never trust `user_metadata`.

## Keys and secrets
- [ ] The secret key is used only in scripts and functions on trusted machines, never in a browser app.
- [ ] No `.env` is committed; `.env.example` holds fake values only.
- [ ] Function secrets live in `supabase/functions/.env` locally and in the platform secret store when hosted.

## Services
- [ ] Storage buckets are private unless the files are meant to be public; size and type limits are set; policies cover each action.
- [ ] Broadcast and Presence use private channels with `realtime.messages` policies.
- [ ] Webhook endpoints verify a signature (and a timestamp) before they act.
- [ ] Edge Functions keep `verify_jwt` on unless they authenticate callers another way.
- [ ] Auth: e-mail confirmation on, rate limits reviewed, strong passwords required, MFA offered for staff.

## Verification
- [ ] `npx supabase test db` passes in CI on every pull request.
- [ ] `npx supabase db advisors` shows no unexpected security warnings.
- [ ] Slow queries were measured with `explain (analyze, buffers)` before and after each change.
