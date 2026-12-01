begin;
create extension if not exists pgtap with schema extensions;
select plan(2);

select is(
    (select n.nspname::text from pg_extension e join pg_namespace n on n.oid = e.extnamespace where e.extname = 'pg_trgm'),
    'extensions',
    'pg_trgm lives in the extensions schema'
);
select is(
    (select count(*)::int from information_schema.role_table_grants where table_schema = 'public' and grantee = 'anon'),
    0,
    'anon has no table privileges in public'
);

select * from finish();
rollback;
