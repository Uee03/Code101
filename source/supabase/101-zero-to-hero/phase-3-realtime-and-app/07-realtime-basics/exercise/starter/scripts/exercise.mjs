import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const { data: auth, error: signUpError } = await supabase.auth.signUp({
  email: `exercise-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUpError) {
  console.error('Sign up failed:', signUpError.message);
  process.exit(1);
}
await supabase.realtime.setAuth(auth.session.access_token);

let count = 0;
const channel = supabase
  .channel('exercise')
  // TODO 1: change '*' to 'INSERT' so only new rows arrive.
  // TODO 2: add the option filter: 'body=eq.ping' next to table, so only rows whose body is ping arrive.
  .on('postgres_changes', { event: '*', schema: 'public', table: 'notes' }, (payload) => {
    count += 1;
    console.log(`Event: ${payload.eventType} ${payload.new.body ?? ''}`.trim());
  });

await new Promise((resolve, reject) => {
  channel.subscribe((status, err) => {
    if (status === 'SUBSCRIBED') {
      resolve();
    } else if (status === 'CHANNEL_ERROR' || status === 'TIMED_OUT') {
      reject(err ?? new Error(status));
    }
  });
});

await supabase.from('notes').insert({ body: 'ping' });
await supabase.from('notes').insert({ body: 'pong' });
await supabase.from('notes').update({ body: 'ping again' }).eq('body', 'ping');

await new Promise((resolve) => setTimeout(resolve, 2000));
console.log('Events received:', count);

await supabase.from('notes').delete().in('body', ['ping again', 'pong']);
await supabase.removeAllChannels();
