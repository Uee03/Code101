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

// TODO 1: decode payloadPart into an object named `claims`:
//         JSON.parse(Buffer.from(payloadPart, 'base64url').toString('utf8'))
const claims = {};

// TODO 2: print "role: " and claims.role, then "aud: " and claims.aud
console.log('sub is the user id:', claims.sub === data.user.id);

// TODO 3: sign up a second time with the same email and password, then print
//         "second sign up: " followed by the error message, or "accepted" when there is no error
