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

-- TODO 1: as anon, reading team_members must fail with errcode 42501 (use throws_ok).
-- Hint: set local role anon; and select throws_ok($$select * from public.team_members$$, '42501', null, '...');

set local role authenticated;
set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

-- Given: Bob, a member, sees both members of his team.
select results_eq(
  $$select count(*)::int from public.team_members where team_id = '11111111-1111-1111-1111-111111111111'$$,
  array[2],
  'a member sees the whole roster of his team'
);

-- TODO 2: as Carol (outsider to the Rocket crew), the roster of team 1111... must be empty (use is_empty).

-- TODO 3: as Bob, deleting his own membership row must delete exactly one row
--         (use results_eq on a delete ... returning user_id, expecting array of Bob's id as text).

select * from finish();
rollback;
