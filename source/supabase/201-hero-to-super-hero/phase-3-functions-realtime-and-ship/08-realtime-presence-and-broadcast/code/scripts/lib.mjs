import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };

export function publicClient() {
  return createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);
}

// The secret key skips every policy. Use it only in scripts on your own machine, never in a browser.
export function adminClient() {
  return createClient(process.env.SUPABASE_URL, process.env.SUPABASE_SECRET_KEY, options);
}

export async function newUser(admin, name) {
  const email = `${name}-${Date.now()}@example.com`;
  const password = 'correct-horse-battery';
  const created = await admin.auth.admin.createUser({ email, password, email_confirm: true });
  if (created.error) {
    throw new Error(`Could not create ${name}: ${created.error.message}`);
  }
  const client = publicClient();
  const signedIn = await client.auth.signInWithPassword({ email, password });
  if (signedIn.error) {
    throw new Error(`Could not sign in ${name}: ${signedIn.error.message}`);
  }
  return { id: created.data.user.id, email, client, token: signedIn.data.session.access_token };
}

export function outcome(error) {
  return error ? `${error.code} ${error.message}` : 'ok';
}
