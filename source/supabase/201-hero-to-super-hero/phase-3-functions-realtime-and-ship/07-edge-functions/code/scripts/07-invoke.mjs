import { createHmac } from 'node:crypto';
import { adminClient, newUser } from './lib.mjs';

const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;
const secret = process.env.WEBHOOK_SECRET;

if (!secret) {
  console.error('Missing WEBHOOK_SECRET. Add it to .env and to supabase/functions/.env.');
  process.exit(1);
}

const admin = adminClient();
const alice = await newUser(admin, 'alice');

const created = await alice.client.rpc('create_team', { team_name: 'Docs team' });
const teamId = created.data;
await alice.client.from('tasks').insert({ team_id: teamId, title: 'Write docs' });

const summary = await alice.client.functions.invoke('team-summary', { body: { team_id: teamId } });
if (summary.error) {
  console.error('team-summary failed:', summary.error.message);
  process.exit(1);
}
const counts = summary.data.counts;
console.log(`Team summary: todo=${counts.todo} doing=${counts.doing} done=${counts.done}`);

const noUser = await fetch(`${url}/functions/v1/team-summary`, {
  method: 'POST',
  headers: { apikey: key, 'Content-Type': 'application/json' },
  body: JSON.stringify({ team_id: teamId }),
});
console.log('Summary without a user session:', noUser.status);

async function callWebhook(sign) {
  const body = JSON.stringify({ event: 'task.created' });
  const response = await fetch(`${url}/functions/v1/signed-webhook`, {
    method: 'POST',
    headers: { apikey: key, 'Content-Type': 'application/json', 'x-signature': sign(body) },
    body,
  });
  return { status: response.status, json: await response.json() };
}

const good = await callWebhook((body) => createHmac('sha256', secret).update(body).digest('hex'));
console.log('Webhook with a good signature:', good.status, JSON.stringify(good.json));

const bad = await callWebhook(() => '00'.repeat(32));
console.log('Webhook with a bad signature:', bad.status);
