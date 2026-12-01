import { adminClient } from './lib.mjs';

const admin = adminClient();
const demoTeamId = '00000000-0000-0000-0000-0000000000a1';
const password = 'correct-horse-battery';
const people = [
  { email: 'alice@example.com', role: 'owner' },
  { email: 'bob@example.com', role: 'admin' },
  { email: 'carol@example.com', role: 'member' },
];

async function ensureUser(email) {
  const created = await admin.auth.admin.createUser({ email, password, email_confirm: true });
  if (!created.error) {
    return created.data.user.id;
  }
  const list = await admin.auth.admin.listUsers({ page: 1, perPage: 200 });
  const existing = list.data?.users.find((user) => user.email === email);
  if (!existing) {
    throw new Error(`Could not create or find ${email}: ${created.error.message}`);
  }
  return existing.id;
}

for (const person of people) {
  const id = await ensureUser(person.email);
  const { error } = await admin
    .from('team_members')
    .upsert({ team_id: demoTeamId, user_id: id, role: person.role }, { onConflict: 'team_id,user_id' });
  if (error) {
    throw new Error(`Could not add ${person.email}: ${error.message}`);
  }
  console.log(`${person.email} is ${person.role} of the Demo team`);
}

await admin.from('tasks').delete().eq('team_id', demoTeamId);
const { error } = await admin.from('tasks').insert([
  { team_id: demoTeamId, title: 'Plan the launch', status: 'todo', priority: 1 },
  { team_id: demoTeamId, title: 'Design the logo', status: 'doing', priority: 2 },
  { team_id: demoTeamId, title: 'Write the announcement', status: 'done', priority: 3 },
]);
if (error) {
  throw new Error(`Could not create demo tasks: ${error.message}`);
}
console.log('Demo tasks created: 3');
console.log('Sign in to the app with any of these e-mails and the local demo password:', password);
