-- Lesson 08: realtime for the task board. Postgres Changes for tasks, authorization for private channels.
alter publication supabase_realtime add table public.tasks;

-- Channel topics look like team:<team id>. This turns a topic into the team id, or null when it does not fit.
create function private.topic_team_id(topic text)
returns uuid
language sql
immutable
set search_path = ''
as $$
  select case
    when topic ~ '^team:[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
    then substr(topic, 6)::uuid
  end;
$$;

grant execute on function private.topic_team_id(text) to authenticated;

-- Row Level Security is already on for realtime.messages: only add policies.
create policy "Team members can receive broadcast and presence"
  on realtime.messages
  for select
  to authenticated
  using (
    realtime.messages.extension in ('broadcast', 'presence')
    and private.is_team_member(private.topic_team_id((select realtime.topic())))
  );

create policy "Team members can send broadcast and presence"
  on realtime.messages
  for insert
  to authenticated
  with check (
    realtime.messages.extension in ('broadcast', 'presence')
    and private.is_team_member(private.topic_team_id((select realtime.topic())))
  );
