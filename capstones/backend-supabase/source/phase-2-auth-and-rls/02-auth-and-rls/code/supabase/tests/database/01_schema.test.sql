begin;
create extension if not exists pgtap with schema extensions;
select plan(23);

select has_table('public', t) from unnest(array['users', 'teams', 'team_members', 'projects', 'tasks', 'comments', 'audit_log', 'idempotency_keys', 'rate_limits']) as t;
select has_function('public', f) from unnest(array['create_team', 'complete_task', 'reassign_task', 'ensure_user', 'rate_limit_hit']) as f;

select is((select count(*)::int from public.users), 3, 'the seed has three fixture users');
select is((select count(*)::int from public.teams), 2, 'the seed has two teams');
select is((select count(*)::int from public.tasks), 8, 'the seed has eight tasks');

select throws_ok(
    $$select public.complete_task('00000000-0000-4000-8000-0000000000ff', 'a11ce000-0000-4000-8000-000000000001')$$,
    'TS404',
    'task 00000000-0000-4000-8000-0000000000ff not found',
    'completing an unknown task raises TS404'
);
select is(
    (select version from public.complete_task('7a500000-0000-4000-8000-000000000004', 'a11ce000-0000-4000-8000-000000000001')),
    2,
    'completing a todo task bumps its version to 2'
);

select is((select allowed from public.rate_limit_hit('test', 2, 60)), true, 'the first hit is allowed');
select is((select allowed from public.rate_limit_hit('test', 2, 60)), true, 'the second hit is allowed');
select is((select allowed from public.rate_limit_hit('test', 2, 60)), false, 'the third hit is refused');

select is(
    (select username from public.ensure_user('11111111-1111-4111-8111-111111111111', null, 'Dana.Test@example.com', 'Dana')),
    'dana.test',
    'ensure_user derives the username from the e-mail address'
);

select * from finish();
rollback;
