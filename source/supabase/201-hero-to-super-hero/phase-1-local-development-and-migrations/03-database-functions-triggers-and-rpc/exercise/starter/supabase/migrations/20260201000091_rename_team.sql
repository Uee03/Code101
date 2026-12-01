-- Exercise: a function that lets an owner or admin rename a team.
create function public.rename_team(target_team uuid, new_name text)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  -- TODO 1: raise an exception with errcode '42501' unless the caller is an owner or admin of target_team.
  --         Check public.team_members: team_id = target_team, user_id = (select auth.uid()),
  --         and role in ('owner', 'admin'). Use: if not exists (select 1 from ...) then raise exception ... end if;

  update public.teams set name = new_name where id = target_team;
end;
$$;

-- TODO 2: revoke execute on public.rename_team(uuid, text) from public and anon,
--         then grant execute to authenticated.
