import { adminClient, newUser } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');
const carol = await newUser(admin, 'carol');

const created = await alice.client.rpc('create_team', { team_name: 'Live crew' });
const teamId = created.data;
await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });

// Private channels check the caller's token, so give each client's realtime connection its token.
for (const user of [alice, bob, carol]) {
  await user.client.realtime.setAuth(user.token);
}

function subscribe(channel) {
  return new Promise((resolve) => {
    channel.subscribe((status) => {
      if (['SUBSCRIBED', 'CHANNEL_ERROR', 'TIMED_OUT', 'CLOSED'].includes(status)) {
        resolve(status);
      }
    });
  });
}

async function waitFor(check, ms = 5000) {
  const deadline = Date.now() + ms;
  while (!check() && Date.now() < deadline) {
    await new Promise((resolve) => setTimeout(resolve, 100));
  }
  return check();
}

const topic = `team:${teamId}`;
const received = { online: [], broadcasts: [], changes: [] };

const bobChannel = bob.client.channel(topic, { config: { private: true, presence: { key: 'bob' } } });
bobChannel
  .on('presence', { event: 'sync' }, () => {
    received.online = Object.keys(bobChannel.presenceState()).sort();
  })
  .on('broadcast', { event: 'typing' }, ({ payload }) => {
    received.broadcasts.push(`typing from ${payload.who}`);
  });
const bobStatus = await subscribe(bobChannel);
await bobChannel.track({ status: 'online' });

const bobChanges = bob.client
  .channel('tasks-changes')
  .on(
    'postgres_changes',
    { event: 'INSERT', schema: 'public', table: 'tasks', filter: `team_id=eq.${teamId}` },
    (payload) => {
      received.changes.push(`${payload.eventType} ${payload.new.title}`);
    },
  );
await subscribe(bobChanges);

const aliceChannel = alice.client.channel(topic, { config: { private: true, presence: { key: 'alice' } } });
const aliceStatus = await subscribe(aliceChannel);
await aliceChannel.track({ status: 'online' });
console.log('Bob and Alice joined:', bobStatus, aliceStatus);

await waitFor(() => received.online.length === 2);
console.log('Bob sees online:', received.online.join(', '));

await aliceChannel.send({ type: 'broadcast', event: 'typing', payload: { who: 'alice' } });
await waitFor(() => received.broadcasts.length === 1);
console.log('Bob received broadcast:', received.broadcasts[0]);

await alice.client.from('tasks').insert({ team_id: teamId, title: 'Write the docs' });
await waitFor(() => received.changes.length === 1);
console.log('Bob received change:', received.changes[0]);

const carolChannel = carol.client.channel(topic, { config: { private: true } });
console.log('Carol joins the private channel:', await subscribe(carolChannel));

for (const user of [alice, bob, carol]) {
  await user.client.removeAllChannels();
}
