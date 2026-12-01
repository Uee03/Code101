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
