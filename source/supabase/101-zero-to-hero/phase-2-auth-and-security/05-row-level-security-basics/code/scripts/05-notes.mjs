import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };
const makeClient = () => createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);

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
const visitor = makeClient();

const added = await ada.client.from('notes').insert({ body: 'Ada private note' }).select('id, body').single();
console.log('Ada added a note:', added.data.body);

const adaReads = await ada.client.from('notes').select('body');
console.log('Ada sees:', adaReads.data.length, 'note(s)');

const benReads = await ben.client.from('notes').select('body');
console.log('Ben sees:', benReads.data.length, 'note(s)');

const benChange = await ben.client.from('notes').update({ body: 'Ben was here' }).eq('id', added.data.id).select();
console.log("Ben changed Ada's note:", benChange.data.length, 'row(s) changed');

const forged = await ben.client.from('notes').insert({ body: 'Forged', user_id: ada.id });
console.log('Ben forged a note for Ada:', forged.error ? `${forged.error.code} ${forged.error.message}` : 'worked');

const visitorReads = await visitor.from('notes').select('body');
console.log('A visitor reads notes:', visitorReads.error ? `${visitorReads.error.code} ${visitorReads.error.message}` : 'worked');

const removed = await ada.client.from('notes').delete().eq('id', added.data.id).select();
console.log('Ada deleted her note:', removed.data.length === 1);
