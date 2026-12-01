---
track: supabase
level: 101
phase: 2
phase_name: auth-and-security
lesson: 06
title: "Storage buckets and policies"
time: 50 min
prerequisites: [supabase.101.2.05]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-2-auth-and-security/06-storage-buckets-and-policies/
assets: []
---

# 06. Storage buckets and policies

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Create a private bucket with a size limit and allowed file types.
- Write storage policies that let each user use only their own folder.
- Upload, list, download through a signed link, and delete files with `supabase-js`.
- Explain the difference between a public and a private bucket.

## Recap
1. What does `with check` test? <details><summary>Answer</summary>The new version of a row that is being inserted or updated.</details>
2. Why does a visitor get `permission denied` but Ben gets "0 rows changed"? <details><summary>Answer</summary>A visitor has no grant; Ben has the grant but the policy hides the row.</details>

## Why it matters
A hotel has a luggage room. You hand in a bag and get a ticket; later the clerk only gives a bag to the person with the right ticket. If the clerk handed bags to anybody, you would not leave anything there. **Supabase Storage** is the luggage room for files such as avatars, invoices and photos. A **bucket** is one room; the **objects** are the files. And the access rules use the very same tool you just learned: Row Level Security policies, this time on the table `storage.objects`.

## What you will build
A private bucket named `avatars` that accepts only PNG and JPEG images up to 1 MiB, where every user can use only the folder named after their own user id.

## Before you start
- Time: about 50 minutes. Lessons 01 to 05 finished; the stack runs and Storage is on (`npx supabase status` shows the Storage address).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-2-auth-and-security/06-storage-buckets-and-policies/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example`, `.env`.

## Steps

### Step 1. Write the bucket and the policies
Buckets are rows in the table `storage.buckets`, so you can create one with SQL. (Studio's **Storage** page, or the `[storage.buckets.<name>]` section of `config.toml`, can do the same.) Create `sql/06-avatars.sql`.

**File: `sql/06-avatars.sql`**
```sql
-- Lesson 06: a private bucket for avatar images. Safe to run again.
insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('avatars', 'avatars', false, 1048576, array['image/png', 'image/jpeg'])
on conflict (id) do update
  set public = excluded.public,
      file_size_limit = excluded.file_size_limit,
      allowed_mime_types = excluded.allowed_mime_types;

drop policy if exists "Users read their own avatar files" on storage.objects;
drop policy if exists "Users upload their own avatar files" on storage.objects;
drop policy if exists "Users replace their own avatar files" on storage.objects;
drop policy if exists "Users delete their own avatar files" on storage.objects;

-- The first folder of every file path must be the user's own id: avatars/<user id>/<file name>.
create policy "Users read their own avatar files"
  on storage.objects
  for select
  to authenticated
  using (bucket_id = 'avatars' and (storage.foldername(name))[1] = (select auth.uid())::text);

create policy "Users upload their own avatar files"
  on storage.objects
  for insert
  to authenticated
  with check (bucket_id = 'avatars' and (storage.foldername(name))[1] = (select auth.uid())::text);

create policy "Users replace their own avatar files"
  on storage.objects
  for update
  to authenticated
  using (bucket_id = 'avatars' and (storage.foldername(name))[1] = (select auth.uid())::text)
  with check (bucket_id = 'avatars' and (storage.foldername(name))[1] = (select auth.uid())::text);

create policy "Users delete their own avatar files"
  on storage.objects
  for delete
  to authenticated
  using (bucket_id = 'avatars' and (storage.foldername(name))[1] = (select auth.uid())::text);
```
Run it in the SQL Editor or with `npx supabase db query -f sql/06-avatars.sql` (folder `supabase-101`). Expected result: no error. In Studio, **Storage** now lists a private bucket `avatars`.

### Step 2. Write the script
**File: `scripts/06-avatar.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };
const makeClient = () => createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);

// A 1x1 pixel PNG image, written as text so the script needs no extra file.
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
  'base64',
);

async function newUser(name) {
  const client = makeClient();
  const email = `${name}-${Date.now()}@example.com`;
  const { data, error } = await client.auth.signUp({ email, password: 'correct-horse-battery' });
  if (error) {
    throw new Error(`Sign up failed for ${name}: ${error.message}`);
  }
  return { client, id: data.user.id };
}

const ada = await newUser('ada');
const ben = await newUser('ben');
const path = `${ada.id}/avatar.png`;

const upload = await ada.client.storage.from('avatars').upload(path, png, { contentType: 'image/png', upsert: true });
console.log('Ada uploaded her avatar:', upload.error === null);

const listing = await ada.client.storage.from('avatars').list(ada.id);
console.log("Files in Ada's folder:", listing.data.map((file) => file.name).join(', '));

const signed = await ada.client.storage.from('avatars').createSignedUrl(path, 60);
const download = await fetch(signed.data.signedUrl);
const bytes = new Uint8Array(await download.arrayBuffer());
console.log('Signed link works:', download.status, download.headers.get('content-type'), bytes.length === png.length);

const intruder = await ben.client.storage.from('avatars').upload(`${ada.id}/hack.png`, png, { contentType: 'image/png' });
console.log("Ben uploads into Ada's folder:", intruder.error ? intruder.error.message : 'worked');

const peek = await ben.client.storage.from('avatars').download(path);
console.log("Ben downloads Ada's avatar:", peek.error ? peek.error.message : 'worked');

const text = await ada.client.storage.from('avatars').upload(`${ada.id}/notes.txt`, Buffer.from('hello'), { contentType: 'text/plain' });
console.log('Ada uploads a text file:', text.error ? text.error.message : 'worked');

const removed = await ada.client.storage.from('avatars').remove([path]);
console.log('Ada removed her avatar:', removed.data.length === 1);
```

## Run it
**Predict first:** which of Ben's two actions (upload into Ada's folder, download Ada's file) fails because of a *policy*? What do you expect the text upload to do?

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/06-avatar.mjs
```
Expected output (the three error texts are the typical Storage messages; yours may be worded slightly differently):
```text
Ada uploaded her avatar: true
Files in Ada's folder: avatar.png
Signed link works: 200 image/png true
Ben uploads into Ada's folder: new row violates row-level security policy
Ben downloads Ada's avatar: Object not found
Ada uploads a text file: mime type text/plain is not supported
Ada removed her avatar: true
```

## How it works
- **Bucket** settings are guard rails *before* policies: `file_size_limit` (1048576 bytes = 1 MiB) and `allowed_mime_types` (a **MIME type** is the official name of a file kind, such as `image/png`). The text upload is refused here, not by a policy.
- `public = false` makes the bucket **private**: nobody can download a file through its plain address. A **public** bucket serves files to anyone who knows the link (fine for a company logo, wrong for invoices).
- Storage keeps a row per file in `storage.objects`. Its column `name` is the file path inside the bucket, for example `3f2a.../avatar.png`. `storage.foldername(name)` splits that path into folders; `[1]` is the first one. Our rule: the first folder must equal the signed-in user's id. So Ada can use `ada-id/...` and nothing else.
- The four policies map to actions: `select` (list, download, create signed links), `insert` (upload), `update` (replace with `upsert: true`, move) and `delete` (remove).
- A **signed URL** is a link with a short-lived permission built in: Storage checks the policies *when it creates the link*, then the link works for 60 seconds without any sign-in. Treat it like a key too: share it only with the person who should get the file.
- Ben's download says "Object not found": the select policy hides Ada's file from him, so to him it does not exist.
- `upsert: true` means "replace the file if it exists". It needs the update policy as well; that is why we wrote four policies.

**Common misconception:** "a private bucket is safe by itself." A private bucket only turns off the public link. Without policies nobody (not even the owner) can upload, and with a careless policy such as `using (true)` everybody can read everything. The policies are the real lock.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs`. It needs the `avatars` bucket from this lesson.
1. **Guided.** Do the three TODOs: a signed link valid for five seconds, fetch it right away, wait six seconds, fetch it again. Expected output: `Right away: 200` and `After 6 seconds ok: false`.
2. **Change.** In `sql/06-avatars.sql` add `'image/webp'` to the allowed types and run the file again. Which line of the script would now succeed with a WebP file, and which setting made the difference?
3. **Stretch (optional).** Your app shows avatars to everybody, even visitors who are not signed in. Would you switch the bucket to public, keep it private and create signed links, or something else? Write down the trade-off in two sentences.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
  'base64',
);

const { data, error } = await supabase.auth.signUp({
  email: `exercise-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (error) {
  console.error('Sign up failed:', error.message);
  process.exit(1);
}

const path = `${data.user.id}/avatar.png`;
await supabase.storage.from('avatars').upload(path, png, { contentType: 'image/png', upsert: true });

const signed = await supabase.storage.from('avatars').createSignedUrl(path, 5);

const first = await fetch(signed.data.signedUrl);
console.log('Right away:', first.status);

await new Promise((resolve) => setTimeout(resolve, 6000));
const second = await fetch(signed.data.signedUrl);
console.log('After 6 seconds ok:', second.ok);

await supabase.storage.from('avatars').remove([path]);
```
Expected output:
```text
Right away: 200
After 6 seconds ok: false
```
The link carries a time limit; after five seconds Storage refuses it (typically with HTTP 400). Rung 2: the `allowed_mime_types` list in the bucket row decides; the script itself does not change. Rung 3: a public bucket is simplest and cacheable but exposes every file to anyone with the link; a private bucket plus signed links keeps control but needs a signed link per image and one extra request.

</details>

## Check yourself
1. What does `(storage.foldername(name))[1] = (select auth.uid())::text` enforce? <details><summary>Answer</summary>The first folder in the file path must be the signed-in user's id, so users can only use their own folder.</details>
2. Which setting rejects a `text/plain` upload: a policy or a bucket setting? <details><summary>Answer</summary>The bucket setting `allowed_mime_types`.</details>
3. Ada's signed link works for Ben too, if he has the link. Is that a bug? <details><summary>Answer</summary>No: a signed link is a bearer permission. Anyone who holds it can use it until it expires, so keep links short-lived and private.</details>
4. Why do we need an `update` policy for `upsert: true`? <details><summary>Answer</summary>Replacing an existing file is an update of the object row.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `new row violates row-level security policy` when Ada uploads her own file | The path does not start with her user id, or you are not signed in | Use `${user.id}/file.png` as the path; sign in first |
| `Bucket not found` (typical message) | The bucket was never created in this local database (for example after `db reset` or `stop --no-backup`) | Run `sql/06-avatars.sql` again |
| `mime type ... is not supported` (typical message) | The file type is not in `allowed_mime_types`, or the `contentType` option is wrong | Send `contentType: 'image/png'` or allow the type |
| `The object exceeded the maximum allowed size` (typical message) | The file is bigger than `file_size_limit` | Use a smaller file or raise the limit deliberately |
| `Object not found` for your own file | Wrong path or the file was deleted | List the folder first and copy the exact name |
| The script prints `Cannot read properties of null` (typical message) | `signed.data` is `null` because the file does not exist or no select policy applies | Print `signed.error` |

## Best practice
Keep user files in private buckets, give each user a folder named after their id, and write a storage policy for every action you allow. Source: Supabase, "Storage Access Control" https://supabase.com/docs/guides/storage/security/access-control

## Going further
- Bucket fundamentals (public and private, limits): https://supabase.com/docs/guides/storage/buckets/fundamentals
- Lesson 201.09 puts storage policies on the security checklist.

## Summary
- You created a private bucket with a size limit and allowed file types.
- You wrote policies that confine each user to their own folder.
- You uploaded, listed, downloaded through a signed link and deleted files, and saw outsiders refused.

## Next lesson
07. Realtime basics: get a message the moment a row changes, without asking again.
