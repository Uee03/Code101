import { adminClient, newUser, outcome } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');
const carol = await newUser(admin, 'carol');

const created = await alice.client.rpc('create_team', { team_name: 'Rocket crew' });
const teamId = created.data;
console.log('Alice created a team:', typeof teamId === 'string');

const invite = await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });
console.log('Alice adds Bob as a member:', outcome(invite.error));

const bobTeams = await bob.client.from('teams').select('name');
console.log('Bob sees teams:', bobTeams.data.map((team) => team.name).join(', '));

const carolTeams = await carol.client.from('teams').select('name');
console.log('Carol sees teams:', carolTeams.data.length);

const bobTask = await bob.client.from('tasks').insert({ team_id: teamId, title: 'Paint the rocket' });
console.log('Bob adds a task:', outcome(bobTask.error));

const carolTask = await carol.client.from('tasks').insert({ team_id: teamId, title: 'Sneak in' });
console.log('Carol adds a task:', outcome(carolTask.error));

const carolReads = await carol.client.from('tasks').select('title');
console.log('Carol reads tasks:', carolReads.data.length);

const promote = await bob.client.from('team_members').update({ role: 'owner' }).eq('user_id', bob.id).select();
console.log('Bob promotes himself:', promote.data.length, 'row(s) changed');
