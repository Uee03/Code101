import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const { data: auth, error: signUpError } = await supabase.auth.signUp({
  email: `live-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUpError) {
  console.error('Sign up failed:', signUpError.message);
  process.exit(1);
}
await supabase.realtime.setAuth(auth.session.access_token);

const events = [];
const channel = supabase.channel('my-notes').on(
  'postgres_changes',
  { event: '*', schema: 'public', table: 'notes' },
  (payload) => {
    events.push(payload);
    console.log(`Event: ${payload.eventType} ${payload.new.body ?? ''}`.trim());
  },
);

await new Promise((resolve, reject) => {
  channel.subscribe((status, err) => {
    if (status === 'SUBSCRIBED') {
      resolve();
    } else if (status === 'CHANNEL_ERROR' || status === 'TIMED_OUT') {
      reject(err ?? new Error(status));
    }
  });
});
console.log('Subscribed.');

const added = await supabase.from('notes').insert({ body: 'hello realtime' }).select('id').single();
await supabase.from('notes').update({ body: 'hello again' }).eq('id', added.data.id);
await supabase.from('notes').delete().eq('id', added.data.id);

const deadline = Date.now() + 5000;
while (events.length < 3 && Date.now() < deadline) {
  await new Promise((resolve) => setTimeout(resolve, 100));
}
console.log('Events received:', events.length);

await supabase.removeAllChannels();
