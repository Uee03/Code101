import { adminClient, newUser } from './lib.mjs';

function claimsOf(token) {
  return JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString('utf8'));
}

const admin = adminClient();
const sam = await newUser(admin, 'sam');
const owner = await newUser(admin, 'owner');

await owner.client.rpc('create_team', { team_name: 'Private team' });

console.log('user_role before:', claimsOf(sam.token).user_role);

const before = await sam.client.from('teams').select('name');
console.log('Sam sees the private team before:', before.data.some((team) => team.name === 'Private team'));

const assign = await admin.from('user_roles').insert({ user_id: sam.id, role: 'support' });
console.log('Admin assigns support:', assign.error ? assign.error.message : 'ok');

const refreshed = await sam.client.auth.refreshSession();
console.log('user_role after refresh:', claimsOf(refreshed.data.session.access_token).user_role);

const after = await sam.client.from('teams').select('name');
console.log('Sam sees the private team after:', after.data.some((team) => team.name === 'Private team'));

await owner.client.auth.updateUser({ data: { user_role: 'support' } });
const forged = await owner.client.auth.refreshSession();
const forgedClaims = claimsOf(forged.data.session.access_token);
console.log('Owner user_metadata says:', forgedClaims.user_metadata.user_role);
console.log('Owner user_role claim says:', forgedClaims.user_role);
