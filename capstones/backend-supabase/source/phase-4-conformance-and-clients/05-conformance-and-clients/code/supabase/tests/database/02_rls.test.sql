begin;
create extension if not exists pgtap with schema extensions;
select plan(16);

-- A team that nobody belongs to, created as the table owner before we switch roles.
insert into public.teams (id, name, created_by) values ('7ea00000-0000-4000-8000-0000000000aa', 'Secret Team', 'a11ce000-0000-4000-8000-000000000001');

select ok(
    (select bool_and(c.relrowsecurity) from pg_class c join pg_namespace n on n.oid = c.relnamespace where n.nspname = 'public' and c.relkind = 'r'),
    'row level security is on for every table in public'
);
select ok(not has_function_privilege('authenticated', 'public.complete_task(uuid,uuid,integer)', 'EXECUTE'), 'signed-in users cannot call complete_task');
select ok(not has_function_privilege('anon', 'public.create_team(text,text,uuid,uuid)', 'EXECUTE'), 'anonymous callers cannot call create_team');
select ok(not has_function_privilege('authenticated', 'public.custom_access_token_hook(jsonb)', 'EXECUTE'), 'signed-in users cannot call the token hook');
select ok(has_function_privilege('supabase_auth_admin', 'public.custom_access_token_hook(jsonb)', 'EXECUTE'), 'Auth can call the token hook');

select is((public.custom_access_token_hook(jsonb_build_object('user_id', 'a11ce000-0000-4000-8000-000000000001', 'claims', '{}'::jsonb)) -> 'claims' ->> 'scope'), 'tasks:read tasks:write tasks:admin', 'alice gets all three scopes');
select is((public.custom_access_token_hook(jsonb_build_object('user_id', 'b0b00000-0000-4000-8000-000000000002', 'claims', '{}'::jsonb)) -> 'claims' ->> 'scope'), 'tasks:read tasks:write', 'bob gets two scopes');
select is((public.custom_access_token_hook(jsonb_build_object('user_id', '22222222-2222-4222-8222-222222222222', 'claims', '{}'::jsonb)) -> 'claims' -> 'roles' ->> 0), 'member', 'an unknown user defaults to member');

-- Bob, signed in through the Data API.
select set_config('request.jwt.claims', '{"sub":"b0b00000-0000-4000-8000-000000000002","role":"authenticated","roles":["member"]}', true);
set local role authenticated;

select is((select count(*)::int from public.teams), 2, 'bob sees the two teams he belongs to, not the secret one');
select is((select count(*)::int from public.tasks), 8, 'bob sees the tasks of his teams');
select throws_ok('select * from public.audit_log', '42501', 'permission denied for table audit_log', 'bob cannot read the audit log');
select throws_ok($$update public.tasks set title = 'x'$$, '42501', 'permission denied for table tasks', 'bob cannot write through the Data API');
select throws_ok('select email from public.users', '42501', 'permission denied for table users', 'bob cannot read e-mail addresses');

-- Alice is an admin: the same query sees the secret team too.
select set_config('request.jwt.claims', '{"sub":"a11ce000-0000-4000-8000-000000000001","role":"authenticated","roles":["admin"]}', true);
select is((select count(*)::int from public.teams), 3, 'alice (admin) sees every team');

-- Anonymous callers get nothing.
set local role anon;
select throws_ok('select * from public.teams', '42501', 'permission denied for table teams', 'anonymous callers cannot read teams');

reset role;
select is((select count(*)::int from public.app_roles), 3, 'three global roles are seeded');

select * from finish();
rollback;
