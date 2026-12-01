import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };
const makeClient = () => createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);
const show = (error) => (error ? `${error.code} ${error.message}` : 'worked');

const client = makeClient();
const signUp = await client.auth.signUp({
  email: `rpc-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUp.error) {
  console.error('Sign up failed:', signUp.error.message);
  process.exit(1);
}

const created = await client.rpc('create_team', { team_name: 'Rocket crew' });
console.log('Created a team:', typeof created.data === 'string' && created.data.length === 36);

const direct = await client.from('teams').insert({ name: 'Sneaky team' });
console.log('Direct insert into teams:', show(direct.error));

const visitor = makeClient();
const refused = await visitor.rpc('create_team', { team_name: 'Visitor team' });
console.log('A visitor calls create_team:', show(refused.error));
