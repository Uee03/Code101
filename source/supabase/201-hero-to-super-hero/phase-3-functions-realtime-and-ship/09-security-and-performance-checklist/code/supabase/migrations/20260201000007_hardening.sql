-- Lesson 09: harden the defaults, and close the gap that the audit finds.
-- New tables, sequences and functions that postgres creates in public no longer reach the API roles by default.
-- (service_role is left alone: it is for trusted server-side code only.)
alter default privileges for role postgres in schema public
  revoke all on tables from anon, authenticated;
alter default privileges for role postgres in schema public
  revoke all on sequences from anon, authenticated;
alter default privileges for role postgres in schema public
  revoke all on functions from anon, authenticated;

-- Postgres gives execute on every new function to everybody (public). Take that away for functions postgres creates.
-- From now on every new function needs an explicit grant to the roles that may call it.
alter default privileges for role postgres
  revoke execute on functions from public;

-- The audit found helper functions in private that anon could execute. Only signed-in users need them.
revoke execute on all functions in schema private from public, anon;
grant execute on all functions in schema private to authenticated;
