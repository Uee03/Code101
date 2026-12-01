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
