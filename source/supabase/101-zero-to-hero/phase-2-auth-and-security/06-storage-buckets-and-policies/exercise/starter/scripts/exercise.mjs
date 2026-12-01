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

// TODO 1: create a signed link that is valid for 5 seconds:
//         const signed = await supabase.storage.from('avatars').createSignedUrl(path, 5);
const signed = undefined;

// TODO 2: fetch signed.data.signedUrl right away and print "Right away: " followed by the HTTP status.

// TODO 3: wait 6 seconds (await new Promise((resolve) => setTimeout(resolve, 6000))),
//         fetch the same link again and print "After 6 seconds ok: " followed by response.ok.

await supabase.storage.from('avatars').remove([path]);
