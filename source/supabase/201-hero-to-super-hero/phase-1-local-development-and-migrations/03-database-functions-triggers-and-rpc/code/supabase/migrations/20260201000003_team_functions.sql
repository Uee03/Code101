-- Lesson 03: a trigger that keeps updated_at current, and a function that creates a team.
alter table public.tasks
  add column updated_at timestamptz not null default now();

create function public.set_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

-- Nobody calls a trigger function directly; only the trigger runs it.
revoke execute on function public.set_updated_at() from public, anon, authenticated;

create trigger tasks_set_updated_at
  before update on public.tasks
  for each row
  execute function public.set_updated_at();

-- Creating a team and its first owner must happen together or not at all.
create function public.create_team(team_name text)
returns uuid
language plpgsql
security definer
set search_path = ''
as $$
declare
  new_team_id uuid;
  caller uuid := (select auth.uid());
begin
  if caller is null then
    raise exception 'You must be signed in to create a team' using errcode = '28000';
  end if;

  insert into public.teams (name, created_by)
  values (team_name, caller)
  returning id into new_team_id;

  insert into public.team_members (team_id, user_id, role)
  values (new_team_id, caller, 'owner');

  return new_team_id;
end;
$$;

-- Functions are executable by everybody by default. Allow only signed-in users.
revoke execute on function public.create_team(text) from public, anon;
grant execute on function public.create_team(text) to authenticated;
