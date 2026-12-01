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
