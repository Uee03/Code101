-- Lesson 06: a global role claim, added to every access token by a Custom Access Token Hook.
create type public.app_role as enum ('support', 'auditor');

create table public.user_roles (
  user_id uuid primary key references auth.users (id) on delete cascade,
  role public.app_role not null
);

alter table public.user_roles enable row level security;
revoke all on table public.user_roles from anon, authenticated;

-- The Auth service (database role supabase_auth_admin) reads this table when it builds a token.
grant select on table public.user_roles to supabase_auth_admin;

create policy "Auth service reads roles"
  on public.user_roles
  for select
  to supabase_auth_admin
  using (true);

-- Trusted server-side code (the service role) manages roles. Clients cannot.
grant select, insert, update, delete on table public.user_roles to service_role;

create function public.custom_access_token_hook(event jsonb)
returns jsonb
language plpgsql
stable
set search_path = ''
as $$
declare
  claims jsonb := event -> 'claims';
  assigned public.app_role;
begin
  select role into assigned
  from public.user_roles
  where user_id = (event ->> 'user_id')::uuid;

  if assigned is null then
    claims := jsonb_set(claims, '{user_role}', 'null'::jsonb);
  else
    claims := jsonb_set(claims, '{user_role}', to_jsonb(assigned));
  end if;

  return jsonb_set(event, '{claims}', claims);
end;
$$;

grant usage on schema public to supabase_auth_admin;
grant execute on function public.custom_access_token_hook(jsonb) to supabase_auth_admin;
revoke execute on function public.custom_access_token_hook(jsonb) from authenticated, anon, public;

-- Support staff may read every team. Policies are combined with OR, so this only adds access.
create policy "Support staff read all teams"
  on public.teams
  for select
  to authenticated
  using ((select auth.jwt() ->> 'user_role') = 'support');
