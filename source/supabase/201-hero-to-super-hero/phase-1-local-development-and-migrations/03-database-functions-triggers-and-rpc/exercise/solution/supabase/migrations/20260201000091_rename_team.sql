-- Exercise solution: a function that lets an owner or admin rename a team.
create function public.rename_team(target_team uuid, new_name text)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
      and role in ('owner', 'admin')
  ) then
    raise exception 'Only an owner or admin can rename a team' using errcode = '42501';
  end if;

  update public.teams set name = new_name where id = target_team;
end;
$$;

revoke execute on function public.rename_team(uuid, text) from public, anon;
grant execute on function public.rename_team(uuid, text) to authenticated;
