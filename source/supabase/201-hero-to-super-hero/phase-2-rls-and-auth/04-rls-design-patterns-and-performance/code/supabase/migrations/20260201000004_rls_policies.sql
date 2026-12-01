-- Lesson 04: open the tables with grants and policies. Helpers live in a schema the API does not expose.
create schema if not exists private;
grant usage on schema private to authenticated;

-- Is the caller a member of the team? It is security definer so it can read team_members
-- without triggering team_members' own policy again (which would loop).
create function private.is_team_member(target_team uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
  );
$$;

-- Does the caller hold one of the given roles in the team?
create function private.has_team_role(target_team uuid, allowed_roles text[])
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
      and role = any (allowed_roles)
  );
$$;

revoke execute on function private.is_team_member(uuid) from public, anon;
revoke execute on function private.has_team_role(uuid, text[]) from public, anon;
grant execute on function private.is_team_member(uuid) to authenticated;
grant execute on function private.has_team_role(uuid, text[]) to authenticated;

-- Grants: the operations the API may attempt. Policies then decide which rows.
grant select, delete on table public.teams to authenticated;
grant update (name) on table public.teams to authenticated;
grant select, insert, delete on table public.team_members to authenticated;
grant update (role) on table public.team_members to authenticated;
grant select, insert, delete on table public.tasks to authenticated;
grant update (title, status, assignee_id, priority) on table public.tasks to authenticated;

-- Indexes on the columns the policies filter by.
create index team_members_user_id_idx on public.team_members (user_id);
create index tasks_team_id_idx on public.tasks (team_id);

-- teams: members read; owners and admins rename; owners delete. Creation goes through create_team().
create policy "Members read their teams"
  on public.teams
  for select
  to authenticated
  using (private.is_team_member(id));

create policy "Owners and admins rename teams"
  on public.teams
  for update
  to authenticated
  using (private.has_team_role(id, array['owner', 'admin']))
  with check (private.has_team_role(id, array['owner', 'admin']));

create policy "Owners delete teams"
  on public.teams
  for delete
  to authenticated
  using (private.has_team_role(id, array['owner']));

-- team_members: members see the roster; owners and admins add people; owners change roles.
create policy "Members read the roster"
  on public.team_members
  for select
  to authenticated
  using (private.is_team_member(team_id));

create policy "Owners and admins add members"
  on public.team_members
  for insert
  to authenticated
  with check (
    private.has_team_role(team_id, array['owner', 'admin'])
    and role in ('admin', 'member')
  );

create policy "Owners change roles"
  on public.team_members
  for update
  to authenticated
  using (private.has_team_role(team_id, array['owner']))
  with check (private.has_team_role(team_id, array['owner']));

create policy "Admins remove members and members leave"
  on public.team_members
  for delete
  to authenticated
  using (
    private.has_team_role(team_id, array['owner', 'admin'])
    or user_id = (select auth.uid())
  );

-- tasks: members read, add and update; owners, admins and the creator delete.
create policy "Members read team tasks"
  on public.tasks
  for select
  to authenticated
  using (private.is_team_member(team_id));

create policy "Members add team tasks"
  on public.tasks
  for insert
  to authenticated
  with check (
    private.is_team_member(team_id)
    and created_by = (select auth.uid())
  );

create policy "Members update team tasks"
  on public.tasks
  for update
  to authenticated
  using (private.is_team_member(team_id))
  with check (private.is_team_member(team_id));

create policy "Admins and creators delete tasks"
  on public.tasks
  for delete
  to authenticated
  using (
    private.has_team_role(team_id, array['owner', 'admin'])
    or created_by = (select auth.uid())
  );
