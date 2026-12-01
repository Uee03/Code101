import { adminClient, newUser } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');

const teamId = (await alice.client.rpc('create_team', { team_name: 'Typing crew' })).data;
await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });

for (const user of [alice, bob]) {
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

const topic = `team:${teamId}`;
let aliceTyping = false;

const bobChannel = bob.client.channel(topic, { config: { private: true, presence: { key: 'bob' } } });
bobChannel.on('presence', { event: 'sync' }, () => {
  const state = bobChannel.presenceState();
  aliceTyping = state.alice?.[0]?.typing === true;
});
await subscribe(bobChannel);

const aliceChannel = alice.client.channel(topic, { config: { private: true, presence: { key: 'alice' } } });
await subscribe(aliceChannel);
await aliceChannel.track({ typing: false });

// TODO 1: update Alice's presence so that typing is true: await aliceChannel.track({ typing: true });

await new Promise((resolve) => setTimeout(resolve, 1500));

// TODO 2: print "Alice typing: " followed by the value of aliceTyping.

for (const user of [alice, bob]) {
  await user.client.removeAllChannels();
}
