begin;
select plan(14);

-- Fixtures: three users, two teams, a few tasks. They live only inside this transaction.
insert into auth.users (id, email) values
  ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'alice@example.com'),
  ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'bob@example.com'),
  ('cccccccc-cccc-cccc-cccc-cccccccccccc', 'carol@example.com');

insert into public.teams (id, name, created_by) values
  ('11111111-1111-1111-1111-111111111111', 'Rocket crew', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
  ('22222222-2222-2222-2222-222222222222', 'Garden club', 'cccccccc-cccc-cccc-cccc-cccccccccccc');

insert into public.team_members (team_id, user_id, role) values
  ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'owner'),
  ('11111111-1111-1111-1111-111111111111', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'member'),
  ('22222222-2222-2222-2222-222222222222', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'owner');

insert into public.tasks (team_id, title, created_by) values
  ('11111111-1111-1111-1111-111111111111', 'Alice task', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
  ('11111111-1111-1111-1111-111111111111', 'Bob task', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
  ('22222222-2222-2222-2222-222222222222', 'Carol task', 'cccccccc-cccc-cccc-cccc-cccccccccccc');

-- Structure: RLS is on for every table.
select ok((select relrowsecurity from pg_class where oid = 'public.teams'::regclass), 'RLS is on for teams');
select ok((select relrowsecurity from pg_class where oid = 'public.team_members'::regclass), 'RLS is on for team_members');
select ok((select relrowsecurity from pg_class where oid = 'public.tasks'::regclass), 'RLS is on for tasks');

-- A visitor holds no grant, so the request stops before any policy runs.
set local role anon;
select throws_ok($$select * from public.tasks$$, '42501', null, 'anon cannot read tasks');

-- Alice: owner of the Rocket crew.
set local role authenticated;
set local request.jwt.claim.sub = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';

select results_eq(
  $$select title from public.tasks order by title$$,
  array['Alice task', 'Bob task'],
  'a member sees the tasks of her own team only'
);
select is_empty(
  $$select * from public.teams where id = '22222222-2222-2222-2222-222222222222'$$,
  'a member cannot see another team'
);
select results_eq(
  $$insert into public.tasks (team_id, title)
    values ('11111111-1111-1111-1111-111111111111', 'New task')
    returning title$$,
  array['New task'],
  'a member can add a task to her team'
);
select throws_ok(
  $$insert into public.tasks (team_id, title)
    values ('22222222-2222-2222-2222-222222222222', 'Sneaky task')$$,
  '42501',
  null,
  'a member cannot add a task to another team'
);

-- Bob: plain member of the Rocket crew.
set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select is_empty(
  $$update public.team_members set role = 'owner'
    where user_id = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
    returning role$$,
  'a member cannot promote himself'
);
select is_empty(
  $$delete from public.tasks where title = 'Alice task' returning title$$,
  'a member cannot delete a task that someone else created'
);
select results_eq(
  $$delete from public.tasks where title = 'Bob task' returning title$$,
  array['Bob task'],
  'a member can delete the task he created'
);

-- Carol: owner of the Garden club, outsider to the Rocket crew.
set local request.jwt.claim.sub = 'cccccccc-cccc-cccc-cccc-cccccccccccc';

select results_eq(
  $$select title from public.tasks$$,
  array['Carol task'],
  'a user sees only the tasks of her own team'
);
select throws_ok(
  $$insert into public.team_members (team_id, user_id, role)
    values ('11111111-1111-1111-1111-111111111111', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'member')$$,
  '42501',
  null,
  'an outsider cannot add herself to a team'
);

-- Alice again: the owner may add an admin.
set local request.jwt.claim.sub = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';

select results_eq(
  $$insert into public.team_members (team_id, user_id, role)
    values ('11111111-1111-1111-1111-111111111111', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'admin')
    returning role$$,
  array['admin'],
  'an owner can add an admin'
);

select * from finish();
rollback;
