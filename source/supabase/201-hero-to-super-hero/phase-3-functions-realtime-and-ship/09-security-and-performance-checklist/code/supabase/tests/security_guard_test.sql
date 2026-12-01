begin;
select plan(4);

select is_empty(
  $$select c.relname
    from pg_class c
    join pg_namespace n on n.oid = c.relnamespace
    where n.nspname = 'public' and c.relkind = 'r' and not c.relrowsecurity$$,
  'every table in public has row level security'
);

select is_empty(
  $$select table_name
    from information_schema.role_table_grants
    where table_schema = 'public' and grantee = 'anon'$$,
  'anon holds no table grants in public'
);

select is_empty(
  $$select p.proname
    from pg_proc p
    join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'public'
      and p.prosecdef
      and has_function_privilege('anon', p.oid, 'execute')$$,
  'anon cannot execute any security definer function in public'
);

select is_empty(
  $$select p.proname
    from pg_proc p
    join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'private'
      and has_function_privilege('anon', p.oid, 'execute')$$,
  'anon cannot execute anything in the private schema'
);

select * from finish();
rollback;
