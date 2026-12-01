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
