begin;
select plan(4);

-- Fixtures: two users in one team, one outsider with her own team.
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

set local role anon;
select throws_ok(
  $$select * from public.team_members$$,
  '42501',
  null,
  'anon cannot read the roster'
);

set local role authenticated;
set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select results_eq(
  $$select count(*)::int from public.team_members where team_id = '11111111-1111-1111-1111-111111111111'$$,
  array[2],
  'a member sees the whole roster of his team'
);

set local request.jwt.claim.sub = 'cccccccc-cccc-cccc-cccc-cccccccccccc';

select is_empty(
  $$select * from public.team_members where team_id = '11111111-1111-1111-1111-111111111111'$$,
  'an outsider sees nothing of another team roster'
);

set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select results_eq(
  $$delete from public.team_members
    where user_id = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
    returning user_id::text$$,
  array['bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'],
  'a member can leave a team'
);

select * from finish();
rollback;
